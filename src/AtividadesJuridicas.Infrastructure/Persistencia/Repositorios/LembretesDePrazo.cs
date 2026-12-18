using AtividadesJuridicas.Application.Lembretes;
using AtividadesJuridicas.Domain.Atividades;
using AtividadesJuridicas.Domain.Identidade;
using Microsoft.EntityFrameworkCore;

namespace AtividadesJuridicas.Infrastructure.Persistencia.Repositorios;

/// <summary>
/// Os lembretes de prazo calculados na hora sobre as atividades, e o "visto" gravado à parte. A lista e a contagem
/// partem da mesma consulta: os dois números nunca divergem. Os filtros de exclusão lógica do contexto deixam de fora
/// atividades, responsáveis e usuários excluídos (usuário excluído conta como inativo).
/// </summary>
public sealed class LembretesDePrazo(AppDbContext db) : ILembretesDePrazo
{
    public async Task<IReadOnlyList<LembreteDoDia>> ListarAsync(
        Guid usuarioId, DateOnly hoje, DateOnly limite, CancellationToken ct)
    {
        var linhas = await (await ConsultaAsync(usuarioId, hoje, limite, ct)).ToListAsync(ct);

        // O nome do cliente vem mesmo com o cliente excluído, como na lista de atividades.
        var idsDeClientes = linhas.Where(l => l.ClienteId != null).Select(l => l.ClienteId!.Value).Distinct().ToList();
        var clientes = idsDeClientes.Count == 0
            ? []
            : await db.Clientes.IgnoreQueryFilters().AsNoTracking()
                .Where(c => idsDeClientes.Contains(c.Id)).ToDictionaryAsync(c => c.Id, c => c.Nome, ct);

        return
        [
            .. linhas.Select(l => new LembreteDoDia(
                l.AtividadeId, l.Titulo, l.ClienteId is { } clienteId ? clientes.GetValueOrDefault(clienteId) : null,
                l.DataEntrega, l.Ordem,
                // A consulta já cortou pelo limite: toda linha tem tipo.
                LembreteDePrazo.Tipo(l.DataEntrega, hoje, limite)!.Value,
                Math.Max(0, hoje.DayNumber - l.DataEntrega.DayNumber),
                Razao(l), l.Novo)),
        ];
    }

    public async Task<int> ContarNovosAsync(Guid usuarioId, DateOnly hoje, DateOnly limite, CancellationToken ct) =>
        await (await ConsultaAsync(usuarioId, hoje, limite, ct)).CountAsync(l => l.Novo, ct);

    /// <summary>
    /// Gravação por fora dos interceptores, de propósito: o visto é estado de leitura, não alteração de negócio, e não
    /// vai à auditoria. Duas abas marcando ao mesmo tempo não dão erro (ON CONFLICT). Na mesma ida, os vistos da
    /// própria pessoa de dias anteriores são apagados: a tabela guarda só o dia corrente de cada um.
    /// </summary>
    public async Task MarcarVistosAsync(
        Guid usuarioId, DateOnly hoje, IReadOnlyList<LembreteDoDia> lembretes, DateTime agoraUtc, CancellationToken ct)
    {
        var atividades = lembretes.Select(l => l.AtividadeId).ToArray();
        var entregas = lembretes.Select(l => l.DataEntrega).ToArray();
        var ordens = lembretes.Select(l => l.OrdemDaSituacao).ToArray();

        // Os valores entram como parâmetros; os CAST dão tipo a eles, como em AcessoInicialDePerfil.
        await db.Database.ExecuteSqlAsync($"""
            INSERT INTO lembretes_vistos (usuario_id, dia, atividade_id, data_entrega, ordem_situacao, visto_em)
            SELECT CAST({usuarioId} AS uuid), CAST({hoje} AS date), v.atividade_id, v.data_entrega, v.ordem_situacao,
                   CAST({agoraUtc} AS timestamptz)
            FROM unnest(CAST({atividades} AS uuid[]), CAST({entregas} AS date[]), CAST({ordens} AS integer[]))
                 AS v(atividade_id, data_entrega, ordem_situacao)
            ON CONFLICT DO NOTHING
            """, ct);
        await db.Database.ExecuteSqlAsync($"""
            DELETE FROM lembretes_vistos WHERE usuario_id = CAST({usuarioId} AS uuid) AND dia < CAST({hoje} AS date)
            """, ct);
    }

    /// <summary>O papel direto vem antes do repasse: quem tem a parte pendente ou a revisão recebe por ela.</summary>
    private static RazaoDoLembrete Razao(Linha l) =>
        l.Parte ? RazaoDoLembrete.PartePendente
        : l.Revisao ? RazaoDoLembrete.AguardaRevisao
        : l.Status == StatusAtividade.Criada ? RazaoDoLembrete.NaoDistribuida
        : RazaoDoLembrete.SemNinguemAtivo;

    /// <summary>
    /// As atividades vivas, em aberto, com data de entrega até o limite, em que a pessoa tem algo a fazer: a parte
    /// pendente (aguarda partes), a revisão (aguarda revisão, se ela é Diretoria ativa) ou, para a Diretoria ativa, as
    /// Criadas e as que ninguém ativo pode fazer andar. Uma linha por atividade, já filtrada pela pessoa.
    /// </summary>
    private async Task<IQueryable<Linha>> ConsultaAsync(Guid usuarioId, DateOnly hoje, DateOnly limite, CancellationToken ct)
    {
        var diretoresAtivos = db.Usuarios
            .Where(u => u.Ativo && db.Perfis.Any(p => p.Id == u.PerfilId && p.Tipo == TipoPerfil.Diretoria))
            .Select(u => u.Id);
        var ativos = db.Usuarios.Where(u => u.Ativo).Select(u => u.Id);
        var diretoria = await diretoresAtivos.AnyAsync(id => id == usuarioId, ct);

        return db.Atividades.AsNoTracking()
            .Where(a => a.DataEntrega != null && a.DataEntrega <= limite && SituacoesDaAtividade.EmAberto.Contains(a.Status))
            .Select(a => new Linha
            {
                AtividadeId = a.Id,
                Titulo = a.Titulo,
                ClienteId = a.ClienteId,
                DataEntrega = a.DataEntrega!.Value,
                Status = a.Status,
                Ordem = a.Historico.Max(h => (int?)h.Ordem) ?? 0,
                Parte = SituacoesDaAtividade.AguardamPartes.Contains(a.Status)
                    && a.Responsaveis.Any(r => r.UsuarioId == usuarioId && r.ConcluidoEm == null),
                Revisao = diretoria && SituacoesDaAtividade.AguardamRevisao.Contains(a.Status) && a.RevisorId == usuarioId,
                PelaDiretoria = diretoria
                    && (a.Status == StatusAtividade.Criada
                        || (SituacoesDaAtividade.AguardamPartes.Contains(a.Status)
                            && !a.Responsaveis.Any(r => r.ConcluidoEm == null && ativos.Contains(r.UsuarioId)))
                        || (SituacoesDaAtividade.AguardamRevisao.Contains(a.Status)
                            && (a.RevisorId == null || !diretoresAtivos.Contains(a.RevisorId.Value)))),
                Novo = !db.Set<LembreteVisto>().Any(v =>
                    v.UsuarioId == usuarioId && v.Dia == hoje && v.AtividadeId == a.Id
                    && v.DataEntrega == a.DataEntrega && v.OrdemSituacao == (a.Historico.Max(h => (int?)h.Ordem) ?? 0)),
            })
            .Where(l => l.Parte || l.Revisao || l.PelaDiretoria);
    }

    /// <summary>Uma atividade com lembrete para a pessoa. Classe com inicializador para o EF traduzir os filtros sobre ela.</summary>
    private sealed class Linha
    {
        public Guid AtividadeId { get; init; }
        public string Titulo { get; init; } = null!;
        public Guid? ClienteId { get; init; }
        public DateOnly DataEntrega { get; init; }
        public StatusAtividade Status { get; init; }
        public int Ordem { get; init; }
        public bool Parte { get; init; }
        public bool Revisao { get; init; }
        public bool PelaDiretoria { get; init; }
        public bool Novo { get; init; }
    }
}
