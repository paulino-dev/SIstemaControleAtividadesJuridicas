using AtividadesJuridicas.Application.Atividades;
using AtividadesJuridicas.Application.Comum;
using AtividadesJuridicas.Application.Relatorios;
using AtividadesJuridicas.Application.Relatorios.Cliente;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace AtividadesJuridicas.Web.Infra;

/// <summary>
/// Download dos relatórios gerados (PDF e Excel). Quem decide o acesso e valida o pedido é o caso de uso; aqui só se
/// traduz o resultado em HTTP. Os erros respondem sem corpo e sem a página de status: quem chama é um link de download,
/// não uma navegação.
/// </summary>
public static class RelatoriosEndpoints
{
    public const string Prefixo = "/relatorios";

    public static IEndpointRouteBuilder MapRelatorios(this IEndpointRouteBuilder rotas)
    {
        rotas.MapGet(Prefixo + "/produtividade/{produtorId:guid}",
            (Guid produtorId, [FromQuery] string? mes, [FromQuery] string? formato, HttpContext contexto,
                ExecutorDeRequisicoes executor) =>
                BaixarAsync(contexto, executor, new ExportarProdutividadeDoProdutor(produtorId, mes, formato)));

        rotas.MapGet(Prefixo + "/clientes/{clienteId:guid}",
            (Guid clienteId, [FromQuery] string? de, [FromQuery] string? ate, [FromQuery] string? versao,
                [FromQuery] string? formato, HttpContext contexto, ExecutorDeRequisicoes executor) =>
                BaixarAsync(contexto, executor, new BaixarRelatorioDoCliente(clienteId, de, ate, versao, formato)));

        return rotas;
    }

    /// <summary>O endereço do download do relatório do cliente, com o período, a versão e o formato.</summary>
    public static string DoCliente(
        Guid clienteId, DateOnly de, DateOnly ate, VersaoDoRelatorioDoCliente versao, FormatoDeRelatorio formato) =>
        $"{Prefixo}/clientes/{clienteId}?de={de:yyyy-MM-dd}&ate={ate:yyyy-MM-dd}" +
        $"&versao={RelatorioDoClienteOpcoes.Chave(versao)}&formato={formato.Chave()}";

    private static async Task<IResult> BaixarAsync(
        HttpContext contexto, ExecutorDeRequisicoes executor, IRequisicao<Resultado<ArquivoParaBaixar>> requisicao)
    {
        IdentidadeHttp.Definir(contexto);

        var resultado = await executor.ExecutarAsync(requisicao, contexto.RequestAborted);
        if (resultado.Valor is not { } arquivo)
        {
            ResponderSemPaginaDeStatus(contexto, resultado.Erro switch
            {
                TipoErro.AcessoNegado => StatusCodes.Status403Forbidden,
                TipoErro.NaoEncontrado => StatusCodes.Status404NotFound,
                _ => StatusCodes.Status400BadRequest,
            });
            return Results.Empty;
        }

        contexto.Response.Headers.XContentTypeOptions = "nosniff";
        contexto.Response.Headers.CacheControl = "no-store";
        return Results.File(arquivo.Conteudo, arquivo.TipoDeConteudo, arquivo.NomeArquivo);
    }

    /// <summary>O caminho é de um relatório (o cookie responde 401 em vez de redirecionar ao login).</summary>
    public static bool EhRelatorio(HttpRequest requisicao) => requisicao.Path.StartsWithSegments(Prefixo);

    /// <summary>Grava o status sem corpo, com a página de status desligada para esta resposta.</summary>
    public static void ResponderSemPaginaDeStatus(HttpContext contexto, int status)
    {
        DesligarPaginaDeStatus(contexto);
        contexto.Response.StatusCode = status;
    }

    /// <summary>Desliga a página de status (<c>UseStatusCodePagesWithReExecute</c>) para esta resposta.</summary>
    public static void DesligarPaginaDeStatus(HttpContext contexto)
    {
        if (contexto.Features.Get<IStatusCodePagesFeature>() is { } paginaDeStatus) paginaDeStatus.Enabled = false;
    }
}
