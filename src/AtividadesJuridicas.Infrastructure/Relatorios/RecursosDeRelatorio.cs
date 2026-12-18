namespace AtividadesJuridicas.Infrastructure.Relatorios;

/// <summary>As fontes da marca e a logo, embutidas no assembly (ver o .csproj).</summary>
internal static class RecursosDeRelatorio
{
    public const string HankenRegular = "Relatorios.Fontes.HankenGrotesk-Regular.ttf";
    public const string HankenSemiBold = "Relatorios.Fontes.HankenGrotesk-SemiBold.ttf";
    public const string HankenBold = "Relatorios.Fontes.HankenGrotesk-Bold.ttf";
    public const string NewsreaderMedium = "Relatorios.Fontes.Newsreader-Medium.ttf";
    public const string Logo = "Relatorios.logo.svg";

    public static readonly string[] Fontes = [HankenRegular, HankenSemiBold, HankenBold, NewsreaderMedium];

    /// <summary>O autor nos metadados dos arquivos. O nome de quem emitiu nunca vai para os metadados.</summary>
    public const string Autor = "Araújo Advocacia";

    public static Stream Abrir(string nome) =>
        typeof(RecursosDeRelatorio).Assembly.GetManifestResourceStream(nome)
        ?? throw new InvalidOperationException($"Recurso embutido ausente: {nome}.");

    public static byte[] Ler(string nome)
    {
        using var recurso = Abrir(nome);
        using var copia = new MemoryStream();
        recurso.CopyTo(copia);
        return copia.ToArray();
    }

    public static string LerTexto(string nome)
    {
        using var leitor = new StreamReader(Abrir(nome));
        return leitor.ReadToEnd();
    }
}
