using AtividadesJuridicas.Application.Cadastros;
using AtividadesJuridicas.Domain.Cadastros;

namespace AtividadesJuridicas.Web.Infra;

/// <summary>Os nomes das situações e dos polos do processo, como as telas os escrevem. Os textos são os da Application.</summary>
public static class RotulosDeProcesso
{
    public static string Situacao(StatusProcesso status) => TextosDeProcesso.Situacao(status);

    /// <summary>O nome do chip de filtro: "Ativos", "Suspensos".</summary>
    public static string SituacaoNoPlural(StatusProcesso status) => TextosDeProcesso.SituacaoNoPlural(status);

    public static string Polo(PoloProcessual polo) => TextosDeProcesso.Polo(polo);

    public static string Numero(string? numeroCnj) => TextosDeProcesso.Numero(numeroCnj);
}
