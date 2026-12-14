using AtividadesJuridicas.Application.Cadastros;
using AtividadesJuridicas.Domain.Cadastros;
using Microsoft.EntityFrameworkCore;

namespace AtividadesJuridicas.Infrastructure.Persistencia.Repositorios;

public sealed class ProcessoConsultaRepositorio(AppDbContext db) : IProcessoConsultaRepositorio
{
    public void Adicionar(ProcessoConsulta consulta) => db.Set<ProcessoConsulta>().Add(consulta);

    public Task<ProcessoConsulta?> ObterPorIdAsync(Guid id, CancellationToken ct) =>
        db.Set<ProcessoConsulta>().FirstOrDefaultAsync(c => c.Id == id, ct);

    public async Task<ListaDeConsultasDoProcesso> ListarDoProcessoAsync(Guid processoId, int? limite, CancellationToken ct)
    {
        var doProcesso = db.Set<ProcessoConsulta>().AsNoTracking().Where(c => c.ProcessoId == processoId);
        var total = await doProcesso.CountAsync(ct);

        var ordenadas = doProcesso
            .OrderByDescending(c => c.ConsultadaEm).ThenByDescending(c => c.RegistradaEm).ThenByDescending(c => c.Id);
        var consultas = await (limite is { } quantas ? ordenadas.Take(quantas) : ordenadas).ToListAsync(ct);

        var nomes = await NomesAsync(consultas.SelectMany(c => new[] { c.AutorId, c.VersaoEscritaPor }), ct);

        return new ListaDeConsultasDoProcesso(
            [.. consultas.Select(c => new ConsultaDoProcessoDetalhe(
                c.Id, c.ConsultadaEm, c.UltimaMovimentacaoEm, c.Texto, c.AutorId, nomes.GetValueOrDefault(c.AutorId),
                c.RegistradaEm, c.NumeroDaVersao, nomes.GetValueOrDefault(c.VersaoEscritaPor), c.VersaoEscritaEm,
                PodeCorrigir: false))],
            total);
    }

    public async Task<IReadOnlyList<VersaoDaConsultaDetalhe>> ListarVersoesAsync(Guid consultaId, CancellationToken ct)
    {
        var versoes = await db.Set<ProcessoConsultaVersao>().AsNoTracking()
            .Where(v => v.ConsultaId == consultaId)
            .OrderByDescending(v => v.Numero)
            .ToListAsync(ct);

        var nomes = await NomesAsync(versoes.Select(v => v.EscritaPor), ct);

        return [.. versoes.Select(v => new VersaoDaConsultaDetalhe(
            v.Numero, v.ConsultadaEm, v.UltimaMovimentacaoEm, v.Texto, nomes.GetValueOrDefault(v.EscritaPor), v.EscritaEm))];
    }

    // O usuário excluído logicamente continua identificado pelo nome.
    private async Task<Dictionary<Guid, string>> NomesAsync(IEnumerable<Guid> usuarios, CancellationToken ct)
    {
        var ids = usuarios.Distinct().ToList();
        return await db.Usuarios.IgnoreQueryFilters().AsNoTracking()
            .Where(u => ids.Contains(u.Id)).ToDictionaryAsync(u => u.Id, u => u.Nome, ct);
    }
}
