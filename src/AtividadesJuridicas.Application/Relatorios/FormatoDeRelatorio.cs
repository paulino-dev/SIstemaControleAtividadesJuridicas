namespace AtividadesJuridicas.Application.Relatorios;

public enum FormatoDeRelatorio { Pdf = 1, Excel = 2 }

/// <summary>A chave do formato no endereço (<c>formato=pdf|excel</c>), a extensão e o tipo de conteúdo.</summary>
public static class FormatosDeRelatorio
{
    /// <summary>Lê <c>pdf</c> ou <c>excel</c>, sem diferenciar maiúsculas. Qualquer outro texto é recusado.</summary>
    public static bool TentarLer(string? texto, out FormatoDeRelatorio formato)
    {
        foreach (var candidato in Enum.GetValues<FormatoDeRelatorio>())
        {
            if (string.Equals(texto, candidato.Chave(), StringComparison.OrdinalIgnoreCase))
            {
                formato = candidato;
                return true;
            }
        }

        formato = default;
        return false;
    }

    /// <summary>"pdf" ou "excel": o valor do formato no endereço.</summary>
    public static string Chave(this FormatoDeRelatorio formato) => formato switch
    {
        FormatoDeRelatorio.Pdf => "pdf",
        FormatoDeRelatorio.Excel => "excel",
        _ => throw new ArgumentOutOfRangeException(nameof(formato)),
    };

    public static string Extensao(this FormatoDeRelatorio formato) => formato switch
    {
        FormatoDeRelatorio.Pdf => ".pdf",
        FormatoDeRelatorio.Excel => ".xlsx",
        _ => throw new ArgumentOutOfRangeException(nameof(formato)),
    };

    public static string TipoDeConteudo(this FormatoDeRelatorio formato) => formato switch
    {
        FormatoDeRelatorio.Pdf => "application/pdf",
        FormatoDeRelatorio.Excel => "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
        _ => throw new ArgumentOutOfRangeException(nameof(formato)),
    };
}
