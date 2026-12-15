using System.Globalization;
using System.Text;

namespace AtividadesJuridicas.Application.Relatorios;

/// <summary>A regra única do nome dos arquivos de relatório (spec da exportação, seção 3).</summary>
public static class NomeDeArquivo
{
    public const string Padrao = "relatorio";

    /// <summary>
    /// Minúsculas, sem acentos, com cada sequência fora de <c>a-z</c> e <c>0-9</c> trocada por um hífen, sem hífen nas
    /// pontas e com até <see cref="RelatorioLimites.NomeDeArquivoMaximo"/> caracteres. O que fica vazio vira
    /// <see cref="Padrao"/>. A extensão vem do formato.
    /// </summary>
    public static string Limpo(string texto)
    {
        ArgumentNullException.ThrowIfNull(texto);

        var limpo = new StringBuilder(texto.Length);
        var hifenPendente = false;
        foreach (var c in texto.Normalize(NormalizationForm.FormD))
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) == UnicodeCategory.NonSpacingMark) continue;

            var minuscula = char.ToLowerInvariant(c);
            if (minuscula is >= 'a' and <= 'z' or >= '0' and <= '9')
            {
                if (hifenPendente && limpo.Length > 0) limpo.Append('-');
                hifenPendente = false;
                limpo.Append(minuscula);
            }
            else
            {
                hifenPendente = true;
            }
        }

        var nome = limpo.Length > RelatorioLimites.NomeDeArquivoMaximo
            ? limpo.ToString(0, RelatorioLimites.NomeDeArquivoMaximo).TrimEnd('-')
            : limpo.ToString();

        return nome.Length == 0 ? Padrao : nome;
    }
}
