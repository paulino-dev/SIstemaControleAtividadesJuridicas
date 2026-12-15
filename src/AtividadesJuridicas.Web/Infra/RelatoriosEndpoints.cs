using AtividadesJuridicas.Application.Atividades;
using AtividadesJuridicas.Application.Comum;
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
            async (Guid produtorId, [FromQuery] string? mes, [FromQuery] string? formato, HttpContext contexto,
                ExecutorDeRequisicoes executor) =>
            {
                IdentidadeHttp.Definir(contexto);

                var resultado = await executor.ExecutarAsync(
                    new ExportarProdutividadeDoProdutor(produtorId, mes, formato), contexto.RequestAborted);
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
            });

        return rotas;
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
