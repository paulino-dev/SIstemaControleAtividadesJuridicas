using AtividadesJuridicas.Application.Relatorios.Cliente;
using AtividadesJuridicas.Application.Solicitacoes;
using AtividadesJuridicas.Domain.Agenda;
using AtividadesJuridicas.Domain.Atividades;
using AtividadesJuridicas.Domain.Cadastros;
using Microsoft.EntityFrameworkCore;

namespace AtividadesJuridicas.Infrastructure.Persistencia.Repositorios;

/// <summary>
/// A leitura do relatório do cliente (spec do relatório do cliente, seção 6). Sem rastreamento e por projeção: a
/// descrição da atividade, o direcionamento e o motivo das transições nem saem do banco. O filtro daqui é um
/// superconjunto do que entra; as regras finas são do montador.
/// </summary>
public sealed class LeituraDoRelatorioDoCliente(AppDbContext db) : IDadosDoRelatorioDoCliente
{
    public const string AutorNaoIdentificado = "Autor não identificado";

    public async Task<ClienteLido?> ObterClienteAsync(Guid clienteId, CancellationToken ct)
    {
        var cliente = await db.Clientes.AsNoTracking().FirstOrDefaultAsync(c => c.Id == clienteId, ct);
        return cliente switch
        {
            null => null,
            ClientePessoaFisica pf => new ClienteLido(pf.Id, pf.Nome, TipoCliente.PessoaFisica, pf.Cpf?.Valor),
            ClientePessoaJuridica pj => new ClienteLido(pj.Id, pj.Nome, TipoCliente.PessoaJuridica, pj.Cnpj?.Valor),
            _ => new ClienteLido(cliente.Id, cliente.Nome, cliente.Tipo, null),
        };
    }

    public async Task<DadosDoRelatorioDoCliente> LerAsync(
        ClienteLido cliente, DateTime inicioUtc, DateTime fimUtc, CancellationToken ct)
    {
        var clienteId = cliente.Id;

        // ---- Atividades: as que existiam antes do fim e não estavam encerradas no início (ou mudaram no período) ----
        var atividades = await db.Atividades.AsNoTracking()
            .Where(a => a.ClienteId == clienteId
                        && a.Historico.Any(h => h.DataHora < fimUtc)
                        && (!(a.Status == StatusAtividade.Concluida || a.Status == StatusAtividade.Cancelada)
                            || a.Historico.Any(h => h.DataHora >= inicioUtc)))
            .Select(a => new
            {
                a.Id, a.Titulo, a.AreaAtuacaoId, a.ProcessoId, a.DataEntrega, a.RevisorId, a.SolicitacaoId,
            })
            .ToListAsync(ct);

        var idsDasAtividades = atividades.Select(a => a.Id).ToList();
        var transicoes = await TransicoesAsync(idsDasAtividades, ct);
        var responsaveis = (await db.Set<AtividadeResponsavel>().AsNoTracking()
                .Where(r => idsDasAtividades.Contains(r.AtividadeId))
                .Select(r => new { r.AtividadeId, r.UsuarioId })
                .ToListAsync(ct))
            .ToLookup(r => r.AtividadeId, r => r.UsuarioId);

        var idsDasSolicitacoesDeOrigem = atividades.Where(a => a.SolicitacaoId != null).Select(a => a.SolicitacaoId!.Value).ToList();
        var origens = await db.SolicitacoesDoCliente.AsNoTracking()
            .Where(s => idsDasSolicitacoesDeOrigem.Contains(s.Id))
            .Select(s => new { s.Id, s.CriadoEm })
            .ToDictionaryAsync(s => s.Id, s => s.CriadoEm, ct);

        // ---- Processos: os vivos com que o cliente tem ou teve vínculo ----
        var vinculos = (await db.Set<ProcessoCliente>().IgnoreQueryFilters().AsNoTracking()
                .Where(v => v.ClienteId == clienteId)
                .Select(v => new { v.ProcessoId, v.CriadoEm, v.Polo, Vivo = v.ExcluidoEm == null })
                .ToListAsync(ct))
            .GroupBy(v => v.ProcessoId)
            .ToDictionary(g => g.Key, g => new VinculoLido(
                g.Min(v => v.CriadoEm), g.Where(v => v.Vivo).Select(v => (PoloProcessual?)v.Polo).FirstOrDefault()));

        var idsDosVinculados = vinculos.Keys.ToList();
        var processos = await db.Processos.AsNoTracking()
            .Where(p => idsDosVinculados.Contains(p.Id))
            .Select(p => new { p.Id, p.Titulo, p.NumeroCnj, p.AreaAtuacaoId, p.Status, p.ParteContraria })
            .ToListAsync(ct);

        // As atividades citam o processo pelo nome mesmo excluído, como na lista de atividades.
        var idsDosProcessosDasAtividades = atividades.Where(a => a.ProcessoId != null).Select(a => a.ProcessoId!.Value).Distinct().ToList();
        var nomesDosProcessos = await db.Processos.IgnoreQueryFilters().AsNoTracking()
            .Where(p => idsDosProcessosDasAtividades.Contains(p.Id))
            .Select(p => new { p.Id, p.Titulo, p.NumeroCnj })
            .ToDictionaryAsync(p => p.Id, p => (Numero: p.NumeroCnj == null ? null : p.NumeroCnj.Formatado, p.Titulo), ct);

        // ---- Consultas: a vigente no fim de cada processo vinculado ----
        var chaves = await db.Set<ProcessoConsulta>().AsNoTracking()
            .Where(c => idsDosVinculados.Contains(c.ProcessoId) && c.ConsultadaEm < fimUtc)
            .Select(c => new { c.Id, c.ProcessoId, c.ConsultadaEm, c.RegistradaEm })
            .ToListAsync(ct);
        var idsDasConsultas = chaves
            .GroupBy(c => c.ProcessoId)
            .Select(g => g.OrderByDescending(c => c.ConsultadaEm).ThenByDescending(c => c.RegistradaEm).ThenByDescending(c => c.Id).First().Id)
            .ToList();
        var consultas = await db.Set<ProcessoConsulta>().AsNoTracking()
            .Where(c => idsDasConsultas.Contains(c.Id))
            .Select(c => new
            {
                c.Id, c.ProcessoId, c.ConsultadaEm, c.RegistradaEm, c.UltimaMovimentacaoEm, c.Texto, c.VersaoEscritaPor,
                c.VersaoEscritaEm,
            })
            .ToListAsync(ct);

        // ---- Eventos: audiências e reuniões do cliente, a partir do início (o período e os próximos) ----
        var atividadesDoCliente = db.Atividades.Where(a => a.ClienteId == clienteId).Select(a => a.Id);
        var eventos = await db.Eventos.AsNoTracking()
            .Where(e => (e.Tipo == TipoEvento.Audiencia || e.Tipo == TipoEvento.Reuniao) && e.InicioEm >= inicioUtc
                        && (e.ClienteId == clienteId
                            || (e.ClienteId == null && e.ProcessoId != null && idsDosVinculados.Contains(e.ProcessoId.Value))
                            || (e.ClienteId == null && e.ProcessoId == null && e.AtividadeId != null
                                && atividadesDoCliente.Contains(e.AtividadeId.Value))))
            .Select(e => new
            {
                e.Id, e.Tipo, e.InicioEm, e.Titulo, e.Local, e.ClienteId, e.ProcessoId, e.AtividadeId,
                Participantes = e.Participantes.Select(p => p.UsuarioId).ToList(),
            })
            .ToListAsync(ct);

        var idsDasAtividadesDosEventos = eventos.Where(e => e.AtividadeId != null).Select(e => e.AtividadeId!.Value).Distinct().ToList();
        var atividadesDosEventos = await db.Atividades.AsNoTracking()
            .Where(a => idsDasAtividadesDosEventos.Contains(a.Id))
            .Select(a => new { a.Id, a.Titulo, a.ClienteId })
            .ToDictionaryAsync(a => a.Id, ct);
        var idsDosProcessosDosEventos = eventos.Where(e => e.ProcessoId != null).Select(e => e.ProcessoId!.Value).Distinct().ToList();
        var processosDosEventos = await db.Processos.IgnoreQueryFilters().AsNoTracking()
            .Where(p => idsDosProcessosDosEventos.Contains(p.Id))
            .Select(p => new { p.Id, p.Titulo, p.NumeroCnj })
            .ToDictionaryAsync(p => p.Id, p => (Numero: p.NumeroCnj == null ? null : p.NumeroCnj.Formatado, p.Titulo), ct);

        // ---- Solicitações abertas no período ----
        var solicitacoes = await db.SolicitacoesDoCliente.AsNoTracking()
            .Where(s => s.ClienteId == clienteId && s.CriadoEm >= inicioUtc && s.CriadoEm < fimUtc)
            .Select(s => new { s.Id, s.CriadoEm, s.SolicitanteId, s.Descricao, s.Urgencia, s.CanceladaEm, s.AtividadeId })
            .ToListAsync(ct);
        var idsDasAtividadesDasSolicitacoes = solicitacoes.Where(s => s.AtividadeId != null).Select(s => s.AtividadeId!.Value).ToList();
        var atividadesDasSolicitacoes = await db.Atividades.AsNoTracking()
            .Where(a => idsDasAtividadesDasSolicitacoes.Contains(a.Id))
            .Select(a => new { a.Id, a.Titulo })
            .ToDictionaryAsync(a => a.Id, a => a.Titulo, ct);
        var transicoesDasSolicitacoes = await TransicoesAsync([.. atividadesDasSolicitacoes.Keys], ct);

        // ---- Nomes (o registro excluído continua identificado pelo nome) ----
        var idsDeUsuarios = responsaveis.SelectMany(g => g)
            .Concat(atividades.Where(a => a.RevisorId != null).Select(a => a.RevisorId!.Value))
            .Concat(consultas.Select(c => c.VersaoEscritaPor))
            .Concat(eventos.SelectMany(e => e.Participantes))
            .Concat(solicitacoes.Select(s => s.SolicitanteId))
            .Distinct().ToList();
        var usuarios = await db.Usuarios.IgnoreQueryFilters().AsNoTracking()
            .Where(u => idsDeUsuarios.Contains(u.Id)).ToDictionaryAsync(u => u.Id, u => u.Nome, ct);
        string NomeDe(Guid id) => usuarios.TryGetValue(id, out var nome) ? nome : AutorNaoIdentificado;

        var idsDeAreas = atividades.Where(a => a.AreaAtuacaoId != null).Select(a => a.AreaAtuacaoId!.Value)
            .Concat(processos.Select(p => p.AreaAtuacaoId)).Distinct().ToList();
        var areas = await db.AreasAtuacao.IgnoreQueryFilters().AsNoTracking()
            .Where(x => idsDeAreas.Contains(x.Id)).ToDictionaryAsync(x => x.Id, x => x.Nome, ct);

        return new DadosDoRelatorioDoCliente(
            cliente,
            [.. atividades.Select(a =>
            {
                var processo = a.ProcessoId is { } p && nomesDosProcessos.TryGetValue(p, out var n) ? n : default;
                return new AtividadeLida(
                    a.Id, a.Titulo, a.AreaAtuacaoId is { } area ? areas.GetValueOrDefault(area) : null, a.ProcessoId,
                    processo.Numero, processo.Titulo, a.DataEntrega, [.. responsaveis[a.Id].Select(NomeDe)],
                    a.RevisorId is { } revisor ? NomeDe(revisor) : null,
                    a.SolicitacaoId is { } s && origens.TryGetValue(s, out var aberta) ? aberta : null,
                    transicoes.GetValueOrDefault(a.Id) ?? []);
            })],
            [.. processos.Select(p => new ProcessoLido(
                p.Id, p.Titulo, p.NumeroCnj?.Formatado, areas.GetValueOrDefault(p.AreaAtuacaoId), p.Status, p.ParteContraria,
                vinculos[p.Id]))],
            [.. consultas.Select(c => new ConsultaLida(
                c.Id, c.ProcessoId, c.ConsultadaEm, c.RegistradaEm, c.UltimaMovimentacaoEm, c.Texto, NomeDe(c.VersaoEscritaPor),
                c.VersaoEscritaEm))],
            [.. eventos.Select(e =>
            {
                var processo = e.ProcessoId is { } p && processosDosEventos.TryGetValue(p, out var n) ? n : default;
                var atividade = e.AtividadeId is { } a ? atividadesDosEventos.GetValueOrDefault(a) : null;
                return new EventoLido(
                    e.Id, e.Tipo, e.InicioEm, e.Titulo, e.Local, e.ClienteId, e.ProcessoId, processo.Numero, processo.Titulo,
                    atividade?.Titulo, atividade?.ClienteId == clienteId, [.. e.Participantes.Select(NomeDe)]);
            })],
            [.. solicitacoes.Select(s =>
            {
                var titulo = s.AtividadeId is { } a ? atividadesDasSolicitacoes.GetValueOrDefault(a) : null;
                return new SolicitacaoLida(
                    s.Id, s.CriadoEm, NomeDe(s.SolicitanteId), SolicitacoesOpcoes.Trecho(s.Descricao), s.Urgencia,
                    s.CanceladaEm, titulo, titulo is null ? null : transicoesDasSolicitacoes.GetValueOrDefault(s.AtividadeId!.Value));
            })]);
    }

    private async Task<Dictionary<Guid, IReadOnlyList<TransicaoLida>>> TransicoesAsync(List<Guid> atividades, CancellationToken ct) =>
        (await db.Set<AtividadeHistoricoStatus>().AsNoTracking()
            .Where(h => atividades.Contains(h.AtividadeId))
            .Select(h => new { h.AtividadeId, h.DataHora, h.Ordem, h.StatusNovo })
            .ToListAsync(ct))
        .GroupBy(h => h.AtividadeId)
        .ToDictionary(g => g.Key, g => (IReadOnlyList<TransicaoLida>)[.. g.Select(h => new TransicaoLida(h.DataHora, h.Ordem, h.StatusNovo))]);
}
