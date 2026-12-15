namespace AtividadesJuridicas.Application.Comum;

/// <summary>
/// Um arquivo pronto para o download: um documento enviado ou um relatório gerado. Quem recebe fecha
/// <paramref name="Conteudo"/>. <paramref name="TipoDeConteudo"/> é o tipo que o relatório declara; o download de
/// documentos não o usa e manda sempre o tipo neutro.
/// </summary>
public sealed record ArquivoParaBaixar(
    string NomeArquivo, long TamanhoBytes, Stream Conteudo, string TipoDeConteudo = ArquivoParaBaixar.TipoNeutro)
    : IAsyncDisposable, IDisposable
{
    public const string TipoNeutro = "application/octet-stream";

    public void Dispose() => Conteudo.Dispose();

    public ValueTask DisposeAsync() => Conteudo.DisposeAsync();
}
