using AtividadesJuridicas.Application.Atividades;

namespace AtividadesJuridicas.Web.Infra;

/// <summary>Como o cliente lê a situação de uma atividade sua.</summary>
public static class RotulosDoAndamento
{
    public static string Da(SituacaoDoAndamento situacao) => TextosDoAndamento.Da(situacao);
}
