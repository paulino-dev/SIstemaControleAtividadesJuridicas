using AtividadesJuridicas.Application.Auditoria;
using AtividadesJuridicas.Application.Comum;
using AtividadesJuridicas.Application.Identidade;
using AtividadesJuridicas.Domain.Auditoria;

namespace AtividadesJuridicas.Application.Cadastros;

/// <summary>As consultas do processo, da mais recente para a mais antiga; sem <paramref name="Todas"/>, as primeiras.</summary>
public sealed record ListarConsultasDoProcesso(Guid ProcessoId, bool Todas = false)
    : IRequisicao<Resultado<ListaDeConsultasDoProcesso>>, IConsultaAuditavel
{
    public string TipoRecurso => "ProcessoConsulta";
    public AcaoDeAcesso Acao => AcaoDeAcesso.Listou;
    public string? Detalhe => DetalheDeConsulta.Serializar(new { ProcessoId, Todas });
}

public sealed class ListarConsultasDoProcessoManipulador(
    IContextoDeAcesso contexto,
    IProcessoRepositorio processos,
    IProcessoConsultaRepositorio consultas) : IManipulador<ListarConsultasDoProcesso, Resultado<ListaDeConsultasDoProcesso>>
{
    public async Task<Resultado<ListaDeConsultasDoProcesso>> ManipularAsync(ListarConsultasDoProcesso requisicao, CancellationToken ct)
    {
        if (await contexto.ObterAsync(ct) is not { EhInterno: true } ator)
            return Resultado<ListaDeConsultasDoProcesso>.Falha(TipoErro.AcessoNegado, "Acesso negado.");

        if (!await processos.ExisteAsync(requisicao.ProcessoId, ct))
            return Resultado<ListaDeConsultasDoProcesso>.Falha(TipoErro.NaoEncontrado, "Processo não encontrado.");

        var lista = await consultas.ListarDoProcessoAsync(
            requisicao.ProcessoId, requisicao.Todas ? null : ConsultasDoProcessoOpcoes.Primeiras, ct);

        // Corrigem o autor e a Diretoria.
        return Resultado<ListaDeConsultasDoProcesso>.Ok(lista with
        {
            Itens = [.. lista.Itens.Select(c => c with { PodeCorrigir = ator.EhDiretoria || c.AutorId == ator.Id })],
        });
    }
}
