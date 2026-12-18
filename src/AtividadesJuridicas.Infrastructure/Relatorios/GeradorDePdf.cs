using AtividadesJuridicas.Application.Relatorios;
using QuestPDF;
using QuestPDF.Drawing;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace AtividadesJuridicas.Infrastructure.Relatorios;

/// <summary>
/// Desenha um <see cref="Relatorio"/> em PDF (QuestPDF, licença Community: ver docs/licencas-de-terceiros.md). A
/// configuração da biblioteca é global e feita uma vez, na primeira geração, para os testes não dependerem da injeção.
/// </summary>
public sealed class GeradorDePdf
{
    private const string Verde = "#233026";
    private const string Tinta = "#1F2421";
    private const string Cinza = "#5F665F";
    private const string Linha = "#E6D9BF";       // o dourado #C9A96E, claro
    private const string FundoDestaque = "#E8EFE9";
    private const string FundoAviso = "#FCEBC7";
    private const string BordaCaixa = "#DCD6CB";

    private static readonly Lazy<Familias> Configuracao = new(Configurar, LazyThreadSafetyMode.ExecutionAndPublication);

    private sealed record Familias(string Texto, string Titulo, string Logo);

    /// <summary>Licença, fontes e verificação de glifos. Idempotente e segura entre threads.</summary>
    public static void Inicializar() => _ = Configuracao.Value;

    private static Familias Configurar()
    {
        Settings.License = LicenseType.Community;
        // Um caractere sem glifo (emoji, ideograma) sai em branco: nunca derruba o download.
        Settings.ThrowOnMissingTextGlyphs = false;
        Settings.UseSystemFonts = false;

        foreach (var fonte in RecursosDeRelatorio.Fontes)
        {
            using var arquivo = RecursosDeRelatorio.Abrir(fonte);
            FontManager.RegisterFontFromStream(arquivo);
        }

        // O nome de família vem do arquivo (a Newsreader estática traz o tamanho óptico nele): lido do registro.
        var registradas = FontManager.GetRegisteredFonts().ToList();
        string Familia(string postScript, string padrao) =>
            registradas.FirstOrDefault(f => f.PostScriptName.StartsWith(postScript, StringComparison.OrdinalIgnoreCase))?.FamilyName
            ?? padrao;

        return new Familias(
            Familia("HankenGrotesk", "Hanken Grotesk"),
            Familia("Newsreader", "Newsreader"),
            RecursosDeRelatorio.LerTexto(RecursosDeRelatorio.Logo));
    }

    public byte[] Gerar(Relatorio relatorio)
    {
        ArgumentNullException.ThrowIfNull(relatorio);
        var familias = Configuracao.Value;

        return Document.Create(documento => documento.Page(pagina =>
        {
            pagina.Size(relatorio.Orientacao == OrientacaoDoRelatorio.Paisagem ? PageSizes.A4.Landscape() : PageSizes.A4);
            pagina.Margin(15, Unit.Millimetre);
            pagina.DefaultTextStyle(estilo => estilo.FontFamily(familias.Texto, "Lato").FontSize(9).FontColor(Tinta));

            if (relatorio.Aviso is { } aviso) pagina.Header().PaddingBottom(6).Element(c => Faixa(c, aviso));

            pagina.Content().Column(coluna =>
            {
                coluna.Spacing(10);
                coluna.Item().Element(c => Abertura(c, relatorio, familias));
                if (relatorio.Totais.Count > 0) coluna.Item().Element(c => Totais(c, relatorio.Totais));
                foreach (var tabela in relatorio.Tabelas) coluna.Item().Element(c => Tabela(c, tabela, familias));
            });

            pagina.Footer().PaddingTop(6).Column(rodape =>
            {
                rodape.Spacing(3);
                if (relatorio.Observacao is { } observacao)
                    rodape.Item().Text(observacao).FontSize(7.5f).FontColor(Cinza);
                rodape.Item().Row(linha =>
                {
                    linha.RelativeItem().Text(Emissao(relatorio)).FontSize(7.5f).FontColor(Cinza);
                    linha.AutoItem().Text(texto =>
                    {
                        texto.DefaultTextStyle(e => e.FontSize(7.5f).FontColor(Cinza));
                        texto.Span("Página ");
                        texto.CurrentPageNumber();
                        texto.Span(" de ");
                        texto.TotalPages();
                    });
                });
                if (relatorio.Aviso is { } avisoNoPe) rodape.Item().Element(c => Faixa(c, avisoNoPe));
            });
        }))
        .WithMetadata(new DocumentMetadata
        {
            Title = relatorio.Titulo, Author = RecursosDeRelatorio.Autor, Creator = RecursosDeRelatorio.Autor,
            Language = "pt-BR",
        })
        .GeneratePdf();
    }

    /// <summary>"Emitido em 05/11/2026 14:07 por Diana": sem quem emitiu, só a data.</summary>
    private static string Emissao(Relatorio relatorio) =>
        relatorio.EmitidoPor is { } quem
            ? $"Emitido em {FormatacaoDeRelatorio.DataHora(relatorio.EmitidoEm)} por {quem}"
            : $"Emitido em {FormatacaoDeRelatorio.DataHora(relatorio.EmitidoEm)}";

    private static void Faixa(IContainer container, string aviso) =>
        container.Background(FundoAviso).PaddingVertical(4).PaddingHorizontal(8)
            .AlignCenter().Text(aviso).Bold().FontSize(9);

    private static void Abertura(IContainer container, Relatorio relatorio, Familias familias) =>
        container.Column(coluna =>
        {
            coluna.Spacing(6);
            coluna.Item().Row(linha =>
            {
                linha.ConstantItem(52, Unit.Millimetre).Height(12, Unit.Millimetre).Svg(familias.Logo).FitArea();
                linha.RelativeItem().AlignRight().AlignMiddle().Text(relatorio.Titulo)
                    .FontFamily(familias.Titulo, familias.Texto, "Lato").Medium().FontSize(18).FontColor(Verde);
            });
            foreach (var item in relatorio.Cabecalho)
            {
                coluna.Item().Text(texto =>
                {
                    texto.Span($"{item.Rotulo}: ").SemiBold();
                    texto.Span(item.Valor);
                });
            }
        });

    private static void Totais(IContainer container, IReadOnlyList<TotalDoRelatorio> totais) =>
        container.Row(linha =>
        {
            linha.Spacing(8);
            foreach (var total in totais)
            {
                linha.RelativeItem().Border(0.75f).BorderColor(BordaCaixa)
                    .Background(total.Destaque ? FundoDestaque : Colors.White)
                    .Padding(6).Column(caixa =>
                    {
                        caixa.Item().Text(total.Rotulo).FontSize(7.5f).FontColor(Cinza);
                        caixa.Item().Text(total.Valor.ToString(System.Globalization.CultureInfo.InvariantCulture))
                            .FontSize(16).SemiBold();
                    });
            }
        });

    private static void Tabela(IContainer container, TabelaDoRelatorio tabela, Familias familias) =>
        container.Column(coluna =>
        {
            coluna.Spacing(4);
            coluna.Item().Text(tabela.Titulo).FontFamily(familias.Titulo, familias.Texto, "Lato").Medium()
                .FontSize(13).FontColor(Verde);

            foreach (var grupo in tabela.Grupos)
            {
                if (grupo.Titulo is { } titulo)
                {
                    var quantidade = grupo.Linhas.Count.ToString(System.Globalization.CultureInfo.InvariantCulture);
                    coluna.Item().PaddingTop(4).Text($"{titulo} ({quantidade})").SemiBold().FontSize(10);
                }

                if (grupo.Linhas.Count == 0)
                {
                    coluna.Item().Text(tabela.TextoDeVazio).FontColor(Cinza);
                    continue;
                }

                coluna.Item().Table(t =>
                {
                    t.ColumnsDefinition(colunas =>
                    {
                        foreach (var c in tabela.Colunas) colunas.RelativeColumn(c.Peso);
                    });

                    t.Header(cabecalho =>
                    {
                        foreach (var c in tabela.Colunas)
                            Celula(cabecalho.Cell(), c, 1)
                                .Text(c.Titulo).SemiBold().FontSize(8);
                    });

                    foreach (var linha in grupo.Linhas)
                    {
                        for (var i = 0; i < tabela.Colunas.Count; i++)
                        {
                            var c = tabela.Colunas[i];
                            Celula(t.Cell(), c, 0.5f)
                                .Text(FormatacaoDeRelatorio.Texto(linha[i], c)).FontSize(8.5f);
                        }
                    }
                });
            }

            if (tabela.Grupos.Count == 0) coluna.Item().Text(tabela.TextoDeVazio).FontColor(Cinza);
        });

    private static IContainer Celula(IContainer celula, ColunaDoRelatorio coluna, float linha)
    {
        // A linha vem antes do espaçamento, para correr inteira sob a fileira.
        var comEspaco = celula.BorderBottom(linha).BorderColor(Linha).PaddingVertical(3).PaddingHorizontal(4);
        return coluna.Tipo == TipoDeColuna.Numero ? comEspaco.AlignRight() : comEspaco;
    }
}
