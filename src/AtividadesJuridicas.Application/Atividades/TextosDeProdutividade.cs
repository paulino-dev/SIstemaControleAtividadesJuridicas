using System.Globalization;

namespace AtividadesJuridicas.Application.Atividades;

/// <summary>
/// Os textos da produtividade iguais no painel e no relatório (a convenção está em <see cref="TextosDeSituacao"/>).
/// </summary>
public static class TextosDeProdutividade
{
    private static readonly CultureInfo Cultura = CultureInfo.GetCultureInfo("pt-BR");

    /// <summary>"Complexidade 2".</summary>
    public static string Coluna(int complexidade) =>
        "Complexidade " + complexidade.ToString(CultureInfo.InvariantCulture);

    /// <summary>"outubro/2026", com algarismos e calendário fixos, qualquer que seja a cultura da thread.</summary>
    public static string Mes(DateOnly mes) => mes.ToString("MMMM'/'yyyy", Cultura);
}
