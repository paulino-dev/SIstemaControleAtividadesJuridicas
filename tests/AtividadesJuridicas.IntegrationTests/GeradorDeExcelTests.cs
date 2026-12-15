using AtividadesJuridicas.Application.Relatorios;
using AtividadesJuridicas.Infrastructure.Relatorios;
using ClosedXML.Excel;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Validation;

namespace AtividadesJuridicas.IntegrationTests;

/// <summary>O Excel dos relatórios, lido de volta pela ClosedXML: tipos das células, abas e validade do arquivo.</summary>
public class GeradorDeExcelTests
{
    private static XLWorkbook Abrir(byte[] bytes) => new(new MemoryStream(bytes));

    private static byte[] Gerar(Relatorio relatorio) => new GeradorDeExcel().Gerar(relatorio);

    /// <summary>A célula ao lado do rótulo, na coluna A da aba.</summary>
    private static IXLCell AoLadoDe(IXLWorksheet aba, string rotulo) =>
        aba.CellsUsed(c => c.Address.ColumnNumber == 1 && c.GetString() == rotulo).Single().CellRight();

    private static TabelaDoRelatorio DeTexto(string titulo, params string[] valores) => new(
        titulo,
        [new ColunaDoRelatorio("Valor", TipoDeColuna.Texto)],
        [new GrupoDaTabela(null, [.. valores.Select(v => (IReadOnlyList<CelulaDoRelatorio>)[new CelulaDeTexto(v)])])],
        "Nada.");

    [Fact]
    public void Resumo_e_a_primeira_aba_com_cabecalho_totais_e_emissao()
    {
        using var livro = Abrir(Gerar(RelatorioDeExemplo.Com()));

        var resumo = livro.Worksheet(1);
        Assert.Equal("Resumo", resumo.Name);
        Assert.Equal("Relatório de produtividade", resumo.Cell(1, 1).GetString());
        Assert.Equal("Pedro Produção", AoLadoDe(resumo, "Produtor").GetString());
        Assert.Equal("novembro/2026", AoLadoDe(resumo, "Período").GetString());

        var total = AoLadoDe(resumo, "Total");
        Assert.Equal(XLDataType.Number, total.DataType);
        Assert.Equal(3, total.GetValue<int>());
        Assert.Equal(1, AoLadoDe(resumo, "Entregues com atraso").GetValue<int>());

        var emitido = AoLadoDe(resumo, "Emitido em");
        Assert.Equal(XLDataType.DateTime, emitido.DataType);
        Assert.Equal(RelatorioDeExemplo.EmitidoEm, emitido.GetDateTime());
        Assert.Equal("dd/mm/yyyy hh:mm", emitido.Style.NumberFormat.Format);
        Assert.Equal("Diana Diretora", AoLadoDe(resumo, "Emitido por").GetString());
        Assert.Contains(resumo.CellsUsed(), c => c.GetString() == "Números calculados na emissão.");
    }

    [Fact]
    public void Sem_emitido_por_a_linha_nao_existe()
    {
        using var livro = Abrir(Gerar(RelatorioDeExemplo.Com(emitidoPor: null)));

        Assert.DoesNotContain(livro.Worksheet("Resumo").CellsUsed(), c => c.GetString() == "Emitido por");
    }

    [Fact]
    public void Tabela_agrupada_vira_lista_unica_com_a_coluna_do_grupo()
    {
        using var livro = Abrir(Gerar(RelatorioDeExemplo.Com()));

        var aba = livro.Worksheet("Atividades concluídas");
        Assert.Equal(2, aba.Position);
        Assert.Equal(["Complexidade", "Título", "Entrega combinada", "Registrado em", "Dias de atraso"],
            Enumerable.Range(1, 5).Select(c => aba.Cell(1, c).GetString()));
        Assert.Equal(["Complexidade 1", "Complexidade 1", "Complexidade 3"],
            Enumerable.Range(2, 3).Select(l => aba.Cell(l, 1).GetString()));
        Assert.Equal(["Petição 1", "Petição 2", "Recurso"], Enumerable.Range(2, 3).Select(l => aba.Cell(l, 2).GetString()));
        Assert.True(aba.Cell(5, 1).IsEmpty());

        var tabela = Assert.Single(aba.Tables);
        Assert.True(tabela.ShowAutoFilter);
        Assert.Equal("A1:E4", tabela.RangeAddress.ToString());
        Assert.Equal(1, aba.SheetView.SplitRow);
    }

    [Fact]
    public void Datas_e_numeros_tem_tipo_e_formato()
    {
        using var livro = Abrir(Gerar(RelatorioDeExemplo.Com()));
        var aba = livro.Worksheet("Atividades concluídas");

        var entrega = aba.Cell(2, 3);
        Assert.Equal(XLDataType.DateTime, entrega.DataType);
        Assert.Equal(new DateTime(2026, 11, 3), entrega.GetDateTime());
        Assert.Equal("dd/mm/yyyy", entrega.Style.NumberFormat.Format);

        var quando = aba.Cell(2, 4);
        Assert.Equal(XLDataType.DateTime, quando.DataType);
        Assert.Equal(new DateTime(2026, 11, 4, 9, 30, 0), quando.GetDateTime());
        Assert.Equal("dd/mm/yyyy hh:mm", quando.Style.NumberFormat.Format);

        var atraso = aba.Cell(2, 5);
        Assert.Equal(XLDataType.Number, atraso.DataType);
        Assert.Equal(0, atraso.GetValue<int>()); // "No prazo" é só do PDF: no Excel, zero é zero.
        Assert.Equal(2, aba.Cell(3, 5).GetValue<int>());

        Assert.True(aba.Cell(4, 3).IsEmpty());
        Assert.True(aba.Cell(4, 5).IsEmpty());
    }

    [Fact]
    public void Texto_que_parece_formula_continua_texto()
    {
        using var livro = Abrir(Gerar(RelatorioDeExemplo.Com([DeTexto("Textos", "=1+1", "+5", "-3", "@x", "comum")])));
        var aba = livro.Worksheet("Textos");

        foreach (var linha in Enumerable.Range(2, 4))
        {
            var celula = aba.Cell(linha, 1);
            Assert.False(celula.HasFormula);
            Assert.Equal(XLDataType.Text, celula.DataType);
            Assert.True(celula.Style.IncludeQuotePrefix);
        }

        Assert.Equal("=1+1", aba.Cell(2, 1).GetString());
        Assert.False(aba.Cell(6, 1).Style.IncludeQuotePrefix);
    }

    [Fact]
    public void Nomes_de_aba_sao_saneados_unicos_e_resumo_e_reservado()
    {
        var longo = new string('x', 40);
        using var livro = Abrir(Gerar(RelatorioDeExemplo.Com(
            [DeTexto("Resumo", "a"), DeTexto("A/B:C*?", "a"), DeTexto(longo, "a"), DeTexto(longo, "a"), DeTexto("", "a"),
             DeTexto("'[Sigilo]'", "a")])));

        Assert.Equal(
            ["Resumo", "Resumo (2)", "ABC", new string('x', 31), new string('x', 27) + " (2)", "Tabela", "Sigilo"],
            livro.Worksheets.Select(a => a.Name));
    }

    [Fact]
    public void Nome_de_aba_cortado_nao_termina_em_apostrofo_nem_parte_emoji()
    {
        var comApostrofo = new string('a', 30) + "'abc";
        var comEmoji = new string('b', 30) + "\U0001F642z";
        using var livro = Abrir(Gerar(RelatorioDeExemplo.Com(
            [DeTexto(comApostrofo, "a"), DeTexto(comEmoji, "a"), DeTexto("   " + new string('c', 31), "a")])));

        Assert.Equal([new string('a', 30), new string('b', 30), new string('c', 31)], livro.Worksheets.Skip(1).Select(a => a.Name));
    }

    [Fact]
    public void Tabela_vazia_tem_so_cabecalho_e_texto_de_vazio()
    {
        using var livro = Abrir(Gerar(RelatorioDeExemplo.Com([DeTexto("Vazia")])));
        var aba = livro.Worksheet("Vazia");

        Assert.Equal("Valor", aba.Cell(1, 1).GetString());
        Assert.Equal("Nada.", aba.Cell(2, 1).GetString());
        Assert.Empty(aba.Tables);
    }

    [Fact]
    public void Aviso_na_primeira_linha_de_cada_aba()
    {
        using var livro = Abrir(Gerar(RelatorioDeExemplo.Com(aviso: "AMBIENTE DE TESTE")));

        foreach (var aba in livro.Worksheets)
        {
            Assert.Equal("AMBIENTE DE TESTE", aba.Cell(1, 1).GetString());
            Assert.True(aba.Cell(1, 1).Style.Font.Bold);
            Assert.True(aba.Row(2).IsEmpty());
        }

        var tabela = livro.Worksheet("Atividades concluídas");
        Assert.Equal("Complexidade", tabela.Cell(3, 1).GetString());
        Assert.Equal(3, tabela.SheetView.SplitRow);
        Assert.Equal("Relatório de produtividade", livro.Worksheet("Resumo").Cell(3, 1).GetString());
    }

    [Fact]
    public void Texto_longo_tem_quebra_de_linha()
    {
        var tabela = new TabelaDoRelatorio(
            "Longos",
            [new ColunaDoRelatorio("Curto", TipoDeColuna.Texto), new ColunaDoRelatorio("Descrição", TipoDeColuna.TextoLongo)],
            [new GrupoDaTabela(null, [[new CelulaDeTexto("a"), new CelulaDeTexto(new string('y', 4000))]])],
            "Nada.");

        using var livro = Abrir(Gerar(RelatorioDeExemplo.Com([tabela])));
        var aba = livro.Worksheet("Longos");

        Assert.True(aba.Cell(2, 2).Style.Alignment.WrapText);
        Assert.Equal(80, aba.Column(2).Width);
        Assert.Equal(8, aba.Column(1).Width);
        Assert.Equal(new string('y', 4000), aba.Cell(2, 2).GetString());
    }

    [Fact]
    public void Metadados_nao_levam_o_nome_de_quem_emitiu()
    {
        using var livro = Abrir(Gerar(RelatorioDeExemplo.Com(emitidoPor: "SENTINELA-EMISSOR")));

        Assert.Equal("Araújo Advocacia", livro.Properties.Author);
        Assert.Equal("Araújo Advocacia", livro.Properties.LastModifiedBy);
        Assert.Equal("Relatório de produtividade", livro.Properties.Title);
        Assert.DoesNotContain("SENTINELA-EMISSOR",
            string.Join("|", livro.Properties.Author, livro.Properties.LastModifiedBy, livro.Properties.Title,
                livro.Properties.Subject, livro.Properties.Company, livro.Properties.Manager, livro.Properties.Comments));
    }

    [Fact]
    public void Arquivo_passa_no_validador_do_open_xml()
    {
        var bytes = Gerar(RelatorioDeExemplo.Com(
            [RelatorioDeExemplo.Agrupada(), DeTexto("Vazia"), DeTexto("Textos", "=1+1")], aviso: "AMBIENTE DE TESTE"));

        using var documento = SpreadsheetDocument.Open(new MemoryStream(bytes), false);
        var erros = new OpenXmlValidator().Validate(documento).Select(e => $"{e.Path?.XPath}: {e.Description}").ToList();

        Assert.Empty(erros);
    }

    [Fact]
    public async Task Geracoes_em_paralelo_nao_falham()
    {
        var arquivos = await Task.WhenAll(Enumerable.Range(0, 16).Select(_ =>
            Task.Run(() => Gerar(RelatorioDeExemplo.Com([RelatorioDeExemplo.Agrupada(50)])))));

        Assert.All(arquivos, a => Assert.True(a.Length > 0));
    }

    [Theory]
    [InlineData(FormatoDeRelatorio.Pdf, "produtividade-pedro-2026-11.pdf", "application/pdf")]
    [InlineData(FormatoDeRelatorio.Excel, "produtividade-pedro-2026-11.xlsx",
        "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet")]
    public async Task Gerador_da_porta_da_nome_tipo_e_tamanho(FormatoDeRelatorio formato, string nome, string tipo)
    {
        await using var arquivo = new GeradorDeRelatorio().Gerar(RelatorioDeExemplo.Com(), formato);

        Assert.Equal(nome, arquivo.NomeArquivo);
        Assert.Equal(tipo, arquivo.TipoDeConteudo);
        Assert.True(arquivo.TamanhoBytes > 0);
        Assert.Equal(arquivo.TamanhoBytes, arquivo.Conteudo.Length);
        Assert.Equal(0, arquivo.Conteudo.Position);
    }
}
