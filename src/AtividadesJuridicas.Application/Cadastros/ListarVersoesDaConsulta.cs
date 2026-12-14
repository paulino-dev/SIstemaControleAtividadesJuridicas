using AtividadesJuridicas.Application.Auditoria;
using AtividadesJuridicas.Application.Comum;
using AtividadesJuridicas.Application.Identidade;
using AtividadesJuridicas.Domain.Auditoria;

namespace AtividadesJuridicas.Application.Cadastros;

/// <summary>As versões anteriores de uma consulta processual, da mais nova para a mais antiga.</summary>
public sealed record ListarVersoesDaConsulta(Guid ConsultaId)
    : IRequisicao<Resultado<IReadOnlyList<VersaoDaConsultaDetalhe>>>, IConsultaAuditavel
{
    public string TipoRecurso => "ProcessoConsultaVersao";
    public AcaoDeAcesso Acao => AcaoDeAcesso.Listou;
    public string? Detalhe => DetalheDeConsulta.Serializar(new { ConsultaId });
}

public sealed class ListarVersoesDaConsultaManipulador(IContextoDeAcesso contexto, IProcessoConsultaRepositorio consultas)
    : IManipulador<ListarVersoesDaConsulta, Resultado<IReadOnlyList<VersaoDaConsultaDetalhe>>>
{
    public async Task<Resultado<IReadOnlyList<VersaoDaConsultaDetalhe>>> ManipularAsync(
        ListarVersoesDaConsulta requisicao, CancellationToken ct)
    {
        if (await contexto.ObterAsync(ct) is not { EhInterno: true })
            return Resultado<IReadOnlyList<VersaoDaConsultaDetalhe>>.Falha(TipoErro.AcessoNegado, "Acesso negado.");

        if (await consultas.ObterPorIdAsync(requisicao.ConsultaId, ct) is null)
            return Resultado<IReadOnlyList<VersaoDaConsultaDetalhe>>.Falha(
                TipoErro.NaoEncontrado, ConsultasDoProcessoOpcoes.NaoEncontrada);

        return Resultado<IReadOnlyList<VersaoDaConsultaDetalhe>>.Ok(
            await consultas.ListarVersoesAsync(requisicao.ConsultaId, ct));
    }
}
