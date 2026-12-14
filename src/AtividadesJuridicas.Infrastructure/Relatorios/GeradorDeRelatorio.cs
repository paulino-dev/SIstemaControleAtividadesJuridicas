using AtividadesJuridicas.Application.Comum;
using AtividadesJuridicas.Application.Relatorios;

namespace AtividadesJuridicas.Infrastructure.Relatorios;

/// <summary>A porta <see cref="IGeradorDeRelatorio"/>: escolhe o gerador do formato e embrulha os bytes para o download.</summary>
public sealed class GeradorDeRelatorio : IGeradorDeRelatorio
{
    private readonly GeradorDePdf pdf = new();
    private readonly GeradorDeExcel excel = new();

    public ArquivoParaBaixar Gerar(Relatorio relatorio, FormatoDeRelatorio formato)
    {
        ArgumentNullException.ThrowIfNull(relatorio);

        var bytes = formato switch
        {
            FormatoDeRelatorio.Pdf => pdf.Gerar(relatorio),
            FormatoDeRelatorio.Excel => excel.Gerar(relatorio),
            _ => throw new ArgumentOutOfRangeException(nameof(formato), formato, "Formato de relatório desconhecido."),
        };

        return new ArquivoParaBaixar(
            relatorio.NomeDoArquivo + formato.Extensao(), bytes.Length, new MemoryStream(bytes, writable: false),
            formato.TipoDeConteudo());
    }
}
