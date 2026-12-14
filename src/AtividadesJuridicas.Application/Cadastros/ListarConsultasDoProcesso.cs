using AtividadesJuridicas.Application.Auditoria;
using AtividadesJuridicas.Application.Comum;
using AtividadesJuridicas.Application.Identidade;
using AtividadesJuridicas.Domain.Auditoria;

namespace AtividadesJuridicas.Application.Cadastros;

/// <summary>As consultas do processo, da mais recente para a mais antiga; sem <paramref name="Todas"/>, as primeiras.</summary>
public sealed record ListarConsultasDoProcesso(Guid ProcessoId, bool Todas = false)
    : IRequisicao<Resultado<ConsultasDoProcesso>>, IConsultaAuditavel
{
    public string TipoRecurso => "ProcessoConsulta";
    public AcaoDeAcesso Acao => AcaoDeAcesso.Listou;
    public string? Detalhe => DetalheDeConsulta.Serializar(new { ProcessoId, Todas });
}

public sealed class ListarConsultasDoProcessoManipulador(
    IContextoDeAcesso contexto,
    IProcessoRepositorio processos,
    IProcessoConsultaRepositorio consultas) : IManipulador<ListarConsultasDoProcesso, Resultado<ConsultasDoProcesso>>
{
    public async Task<Resultado<ConsultasDoProcesso>> ManipularAsync(ListarConsultasDoProcesso requisicao, CancellationToken ct)
    {
        if (await contexto.ObterAsync(ct) is not { EhInterno: true } ator)
            return Resultado<ConsultasDoProcesso>.Falha(TipoErro.AcessoNegado, "Acesso negado.");

        if (await processos.ObterPorIdAsync(requisicao.ProcessoId, ct) is null)
            return Resultado<ConsultasDoProcesso>.Falha(TipoErro.NaoEncontrado, "Processo não encontrado.");

        var lista = await consultas.ListarDoProcessoAsync(
            requisicao.ProcessoId, requisicao.Todas ? null : ConsultasDoProcessoOpcoes.Primeiras, ct);

        // Corrigem o autor e a Diretoria.
        return Resultado<ConsultasDoProcesso>.Ok(lista with
        {
            Itens = [.. lista.Itens.Select(c => c with { PodeCorrigir = ator.EhDiretoria || c.AutorId == ator.Id })],
        });
    }
}
