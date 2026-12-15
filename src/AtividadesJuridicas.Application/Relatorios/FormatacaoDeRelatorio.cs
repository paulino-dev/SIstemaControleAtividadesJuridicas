using System.Globalization;

namespace AtividadesJuridicas.Application.Relatorios;

/// <summary>
/// A única regra de texto de uma célula: o gerador de PDF e a prévia na tela escrevem as células por aqui. O Excel
/// grava os valores com tipo (data, número) e usa esta regra só para o texto.
/// </summary>
public static class FormatacaoDeRelatorio
{
    /// <summary>pt-BR com calendário gregoriano e algarismos fixos, qualquer que seja a cultura da thread.</summary>
    private static readonly CultureInfo Cultura = CultureInfo.GetCultureInfo("pt-BR");

    public const string Vazio = "—";

    public static string Texto(CelulaDoRelatorio celula, ColunaDoRelatorio coluna)
    {
        ArgumentNullException.ThrowIfNull(celula);
        ArgumentNullException.ThrowIfNull(coluna);

        return celula switch
        {
            CelulaDeTexto { Valor: { } texto } => texto,
            CelulaDeData { Valor: { } data } => Data(data),
            CelulaDeDataHora { Valor: { } dataHora } => DataHora(dataHora),
            CelulaDeNumero { Valor: 0 } when coluna.TextoQuandoZero is { } zero => zero,
            CelulaDeNumero { Valor: { } numero } => numero.ToString(CultureInfo.InvariantCulture),
            _ => Vazio,
        };
    }

    /// <summary>"05/11/2026".</summary>
    public static string Data(DateOnly data) => data.ToString("dd'/'MM'/'yyyy", Cultura);

    /// <summary>"05/11/2026 14:07".</summary>
    public static string DataHora(DateTime dataHora) => dataHora.ToString("dd'/'MM'/'yyyy HH':'mm", Cultura);
}
