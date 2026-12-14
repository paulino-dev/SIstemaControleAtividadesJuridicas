using AtividadesJuridicas.Application.Auditoria;
using AtividadesJuridicas.Application.Comum;
using AtividadesJuridicas.Application.Identidade;
using AtividadesJuridicas.Domain.Auditoria;
using AtividadesJuridicas.Domain.Cadastros;

namespace AtividadesJuridicas.Application.Cadastros;

/// <param name="SemConsultaRecente">
/// Só os processos ativos sem consulta processual hoje nem nos seis dias anteriores (fuso do escritório), dos nunca
/// consultados para os consultados há mais tempo. Ligado, a situação pedida é ignorada.
/// </param>
public sealed record ListarProcessos(
    string? Busca = null, Guid? ClienteId = null, StatusProcesso? Status = null, int Pagina = 1,
    bool SemConsultaRecente = false)
    : IRequisicao<Resultado<PaginaDeProcessos>>, IConsultaAuditavel
{
    public string TipoRecurso => "Processo";
    public AcaoDeAcesso Acao => AcaoDeAcesso.Listou;
    public string? Detalhe => DetalheDeConsulta.Serializar(new { Busca, ClienteId, Status, Pagina, SemConsultaRecente });
}

public sealed class ListarProcessosManipulador(
    IContextoDeAcesso contexto, IProcessoRepositorio processos, ICalendarioDoEscritorio calendario)
    : IManipulador<ListarProcessos, Resultado<PaginaDeProcessos>>
{
    /// <summary>A janela dos "últimos 7 dias": hoje e os seis dias anteriores.</summary>
    public const int DiasDaJanela = 7;

    public async Task<Resultado<PaginaDeProcessos>> ManipularAsync(ListarProcessos requisicao, CancellationToken ct)
    {
        // Diretoria e Produção consultam processos; só a Diretoria altera.
        if (await contexto.ObterAsync(ct) is null)
            return Resultado<PaginaDeProcessos>.Falha(TipoErro.AcessoNegado, "Acesso negado.");

        var filtro = requisicao.SemConsultaRecente
            ? new FiltroDeProcessos(requisicao.Busca, requisicao.ClienteId, StatusProcesso.Ativo,
                calendario.InicioDoDiaEmUtc(calendario.Hoje.AddDays(1 - DiasDaJanela)))
            : new FiltroDeProcessos(requisicao.Busca, requisicao.ClienteId, requisicao.Status);
        var pagina = await processos.ListarAsync(
            filtro, Paginacao.Normalizar(requisicao.Pagina, ProcessosOpcoes.TamanhoDaPagina), ProcessosOpcoes.TamanhoDaPagina, ct);

        // Com o filtro dos sem consulta só entram ativos: "todas as situações" é o próprio total.
        var todas = requisicao.SemConsultaRecente
            ? pagina.Total
            : await processos.ContarAsync(filtro with { Status = null }, ct);

        return Resultado<PaginaDeProcessos>.Ok(new PaginaDeProcessos(
            pagina.Itens, pagina.Total, pagina.Numero, pagina.Tamanho, todas));
    }
}
