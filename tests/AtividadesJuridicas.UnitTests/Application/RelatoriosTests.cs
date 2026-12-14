using System.Globalization;
using AtividadesJuridicas.Application.Relatorios;

namespace AtividadesJuridicas.UnitTests.Application;

/// <summary>O modelo neutro de relatório, a formatação de célula, o nome de arquivo e os formatos (spec, seções 3 e 4).</summary>
public class RelatoriosTests
{
    private static readonly ColunaDoRelatorio Titulo = new("Título", TipoDeColuna.Texto);
    private static readonly ColunaDoRelatorio Entrega = new("Entrega", TipoDeColuna.Data);
    private static readonly ColunaDoRelatorio Atraso = new("Dias de atraso", TipoDeColuna.Numero, TextoQuandoZero: "No prazo");

    private static IReadOnlyList<CelulaDoRelatorio> Linha(params CelulaDoRelatorio[] celulas) => celulas;

    private static TabelaDoRelatorio Tabela(IReadOnlyList<ColunaDoRelatorio> colunas, params IReadOnlyList<CelulaDoRelatorio>[] linhas) =>
        new("Atividades", colunas, [new GrupoDaTabela(null, linhas)], "Nenhuma atividade.");

    private static Relatorio Relatorio(string nome = "produtividade-2026-11", string? aviso = null, string? observacao = null) =>
        new("Relatório", nome, OrientacaoDoRelatorio.Retrato, [], [], [], new DateTime(2026, 11, 5, 14, 7, 0), "Diana",
            aviso, observacao);

    // ---- Validação do modelo ----

    [Fact]
    public void Celula_de_tipo_diferente_da_coluna_e_recusada()
    {
        var criar = () => Tabela([Titulo, Entrega], Linha(new CelulaDeTexto("a"), new CelulaDeTexto("05/11/2026")));

        criar.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void Celula_de_texto_vale_para_texto_longo_e_numero_nao_vale_para_data()
    {
        var longo = new ColunaDoRelatorio("Andamento", TipoDeColuna.TextoLongo);

        ((Func<TabelaDoRelatorio>)(() => Tabela([longo], Linha(new CelulaDeTexto("ok"))))).Should().NotThrow();
        ((Func<TabelaDoRelatorio>)(() => Tabela([Entrega], Linha(new CelulaDeNumero(1))))).Should().Throw<ArgumentException>();
    }

    [Fact]
    public void Texto_no_lugar_do_zero_so_vale_para_numero()
    {
        var criar = () => Tabela([new ColunaDoRelatorio("Título", TipoDeColuna.Texto, TextoQuandoZero: "Nada")], Linha(new CelulaDeTexto("a")));

        criar.Should().Throw<ArgumentException>();
        ((Func<TabelaDoRelatorio>)(() => Tabela([Atraso], Linha(new CelulaDeNumero(0))))).Should().NotThrow();
    }

    [Fact]
    public void Linha_com_numero_errado_de_celulas_e_recusada()
    {
        var criar = () => Tabela([Titulo, Entrega], Linha(new CelulaDeTexto("a")));

        criar.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void Texto_acima_de_500_e_recusado_e_texto_longo_aceita_4000_mas_nao_4001()
    {
        var longo = new ColunaDoRelatorio("Andamento", TipoDeColuna.TextoLongo);

        ((Func<TabelaDoRelatorio>)(() => Tabela([Titulo], Linha(new CelulaDeTexto(new string('a', 500)))))).Should().NotThrow();
        ((Func<TabelaDoRelatorio>)(() => Tabela([Titulo], Linha(new CelulaDeTexto(new string('a', 501)))))).Should().Throw<ArgumentException>();
        ((Func<TabelaDoRelatorio>)(() => Tabela([longo], Linha(new CelulaDeTexto(new string('a', 4000)))))).Should().NotThrow();
        ((Func<TabelaDoRelatorio>)(() => Tabela([longo], Linha(new CelulaDeTexto(new string('a', 4001)))))).Should().Throw<ArgumentException>();
    }

    [Fact]
    public void Titulos_de_coluna_repetidos_ou_iguais_ao_rotulo_do_grupo_sao_recusados()
    {
        var repetidas = () => Tabela([Titulo, new ColunaDoRelatorio("Título", TipoDeColuna.Data)]);
        var igualAoGrupo = () => new TabelaDoRelatorio("Atividades", [Titulo], [], "Nada.", RotuloDoGrupo: "Título");
        var semColunas = () => Tabela([]);

        repetidas.Should().Throw<ArgumentException>();
        igualAoGrupo.Should().Throw<ArgumentException>();
        semColunas.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void Aviso_e_observacao_acima_do_limite_sao_recusados()
    {
        ((Func<Relatorio>)(() => Relatorio(aviso: new string('a', 200), observacao: new string('b', 600)))).Should().NotThrow();
        ((Func<Relatorio>)(() => Relatorio(aviso: new string('a', 201)))).Should().Throw<ArgumentException>();
        ((Func<Relatorio>)(() => Relatorio(observacao: new string('b', 601)))).Should().Throw<ArgumentException>();
    }

    [Fact]
    public void Nome_de_arquivo_nao_limpo_e_recusado()
    {
        ((Func<Relatorio>)(() => Relatorio("Produtividade Pedro"))).Should().Throw<ArgumentException>();
        ((Func<Relatorio>)(() => Relatorio("produtividade-pedro"))).Should().NotThrow();
    }

    // ---- Formatação de célula ----

    [Fact]
    public void Formatacao_de_cada_tipo()
    {
        var antes = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("ar-SA");   // outros algarismos e outro calendário
            var dataHora = new ColunaDoRelatorio("Quando", TipoDeColuna.DataHora);
            var numero = new ColunaDoRelatorio("Quantos", TipoDeColuna.Numero);

            FormatacaoDeRelatorio.Texto(new CelulaDeTexto(null), Titulo).Should().Be("—");
            FormatacaoDeRelatorio.Texto(new CelulaDeTexto("Petição"), Titulo).Should().Be("Petição");
            FormatacaoDeRelatorio.Texto(new CelulaDeData(new DateOnly(2026, 11, 5)), Entrega).Should().Be("05/11/2026");
            FormatacaoDeRelatorio.Texto(new CelulaDeData(null), Entrega).Should().Be("—");
            FormatacaoDeRelatorio.Texto(new CelulaDeDataHora(new DateTime(2026, 11, 5, 14, 7, 0)), dataHora).Should().Be("05/11/2026 14:07");
            FormatacaoDeRelatorio.Texto(new CelulaDeNumero(12), numero).Should().Be("12");
            FormatacaoDeRelatorio.Texto(new CelulaDeNumero(0), numero).Should().Be("0");
            FormatacaoDeRelatorio.Texto(new CelulaDeNumero(0), Atraso).Should().Be("No prazo");
            FormatacaoDeRelatorio.Texto(new CelulaDeNumero(3), Atraso).Should().Be("3");
            FormatacaoDeRelatorio.Texto(new CelulaDeNumero(null), Atraso).Should().Be("—");
        }
        finally
        {
            CultureInfo.CurrentCulture = antes;
        }
    }

    // ---- Nome de arquivo ----

    [Theory]
    [InlineData("Produtividade Rafael Tanaka 2026-11", "produtividade-rafael-tanaka-2026-11")]
    [InlineData("  Ação: João/Maria!! ", "acao-joao-maria")]
    [InlineData("🙂🙂", "relatorio")]
    [InlineData("", "relatorio")]
    [InlineData("produtividade 🙂 李 2026-11", "produtividade-2026-11")]
    public void Nome_limpo(string texto, string esperado)
    {
        NomeDeArquivo.Limpo(texto).Should().Be(esperado);
    }

    [Fact]
    public void Nome_limpo_tem_no_maximo_80_caracteres_sem_hifen_no_fim()
    {
        var nome = NomeDeArquivo.Limpo(string.Join(' ', Enumerable.Repeat("abcdefghi", 30)));

        nome.Length.Should().BeLessThanOrEqualTo(80);
        nome.Should().NotEndWith("-").And.StartWith("abcdefghi-abcdefghi");
    }

    // ---- Formatos ----

    [Fact]
    public void Formatos()
    {
        FormatosDeRelatorio.TentarLer("PDF", out var pdf).Should().BeTrue();
        pdf.Should().Be(FormatoDeRelatorio.Pdf);
        FormatosDeRelatorio.TentarLer("excel", out var excel).Should().BeTrue();
        excel.Should().Be(FormatoDeRelatorio.Excel);
        FormatosDeRelatorio.TentarLer("xlsx", out _).Should().BeFalse();
        FormatosDeRelatorio.TentarLer("1", out _).Should().BeFalse();
        FormatosDeRelatorio.TentarLer(null, out _).Should().BeFalse();

        FormatoDeRelatorio.Pdf.Extensao().Should().Be(".pdf");
        FormatoDeRelatorio.Excel.Extensao().Should().Be(".xlsx");
        FormatoDeRelatorio.Pdf.TipoDeConteudo().Should().Be("application/pdf");
        FormatoDeRelatorio.Excel.TipoDeConteudo().Should().Be("application/vnd.openxmlformats-officedocument.spreadsheetml.sheet");
        FormatoDeRelatorio.Pdf.Chave().Should().Be("pdf");
        FormatoDeRelatorio.Excel.Chave().Should().Be("excel");
    }
}
