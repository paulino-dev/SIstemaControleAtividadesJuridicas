using System.Text;
using AtividadesJuridicas.Application.Relatorios;
using AtividadesJuridicas.Infrastructure.Relatorios;
using UglyToad.PdfPig;

namespace AtividadesJuridicas.IntegrationTests;

/// <summary>O PDF dos relatórios (spec da exportação, seção 5.4). Sem banco: o gerador é usado sem a injeção de dependências.</summary>
public class GeradorDePdfTests
{
    private static byte[] Gerar(Relatorio relatorio) => new GeradorDePdf().Gerar(relatorio);

    [Fact]
    public void Pdf_tem_titulo_cabecalho_colunas_grupos_com_quantidade_e_rodape()
    {
        var texto = RelatorioDeExemplo.Texto(Gerar(RelatorioDeExemplo.Com()));

        texto.Should().Contain("Relatório de produtividade")
            .And.Contain("Produtor: Pedro Produção").And.Contain("Período: novembro/2026")
            .And.Contain("Entregues com atraso")
            .And.Contain("Atividades concluídas")
            .And.Contain("Título").And.Contain("Entrega combinada").And.Contain("Registrado em").And.Contain("Dias de atraso")
            .And.Contain("Complexidade 1 (2)").And.Contain("Complexidade 2 (0)").And.Contain("Complexidade 3 (1)")
            .And.Contain("Nenhuma atividade.")
            .And.Contain("Petição 1 03/11/2026 04/11/2026 09:30 No prazo")
            .And.Contain("Petição 2 03/11/2026 04/11/2026 09:30 2")
            .And.Contain("Recurso — — —")
            .And.Contain("Números calculados na emissão.")
            .And.Contain("Emitido em 05/11/2026 14:07 por Diana Diretora")
            .And.Contain("Página 1 de 1");
    }

    [Fact]
    public void Pdf_sem_emitido_por_omite_o_por()
    {
        var texto = RelatorioDeExemplo.Texto(Gerar(RelatorioDeExemplo.Com(emitidoPor: null)));

        texto.Should().Contain("Emitido em 05/11/2026 14:07").And.NotContain(" por ");
    }

    [Fact]
    public void Pdf_com_aviso_repete_a_faixa_em_todas_as_paginas()
    {
        const string aviso = "Uso interno — não enviar ao cliente";

        var paginas = RelatorioDeExemplo.Paginas(Gerar(RelatorioDeExemplo.Com([RelatorioDeExemplo.Agrupada(150)], aviso: aviso)));

        paginas.Count.Should().BeGreaterThanOrEqualTo(2);
        paginas.Should().OnlyContain(p => CountOf(p, aviso) >= 2, "a faixa vai no topo e no pé de cada página");
    }

    [Fact]
    public void Muitas_linhas_geram_varias_paginas_com_o_cabecalho_das_colunas_repetido()
    {
        var paginas = RelatorioDeExemplo.Paginas(Gerar(RelatorioDeExemplo.Com([RelatorioDeExemplo.Agrupada(150)])));

        paginas.Count.Should().BeGreaterThanOrEqualTo(3);
        paginas.Skip(1).Should().OnlyContain(p => p.Contains("Entrega combinada"));
        paginas[^1].Should().Contain($"Página {paginas.Count} de {paginas.Count}");
    }

    [Fact]
    public void Pdf_embute_as_duas_familias_da_marca()
    {
        using var documento = PdfDocument.Open(Gerar(RelatorioDeExemplo.Com()));

        var fontes = documento.GetPages().SelectMany(p => p.Letters).Select(l => l.FontName ?? string.Empty).Distinct().ToList();

        fontes.Should().Contain(f => f.Contains("Hanken", StringComparison.OrdinalIgnoreCase));
        fontes.Should().Contain(f => f.Contains("Newsreader", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void Glifo_ausente_nao_derruba_a_geracao()
    {
        var pdf = Gerar(RelatorioDeExemplo.Com(titulo: "Relatório 🙂 测试 ✓"));

        Encoding.ASCII.GetString(pdf, 0, 4).Should().Be("%PDF");
        RelatorioDeExemplo.Texto(pdf).Should().Contain("Relatório");
    }

    [Fact]
    public void Texto_longo_de_4000_caracteres_atravessa_a_pagina_e_sai_inteiro()
    {
        // Palavras inteiras até 4.000 caracteres: "palavra00 palavra01 …".
        var lista = new List<string>();
        while (string.Join(' ', lista.Append("palavra00")).Length <= RelatorioLimites.TextoLongoMaximo)
            lista.Add($"palavra{lista.Count % 100:D2}");
        var palavras = string.Join(' ', lista);
        palavras.Length.Should().BeGreaterThan(3990);
        var andamento = new ColunaDoRelatorio("Andamento", TipoDeColuna.TextoLongo, 4);
        var tabela = new TabelaDoRelatorio("Consultas", [RelatorioDeExemplo.Titulo, andamento],
            [new GrupoDaTabela(null, [[new CelulaDeTexto("Consulta"), new CelulaDeTexto(palavras)]])], "Nenhuma consulta.");
        // Duas tabelas com a célula longa: a primeira já começa abaixo do cabeçalho e dos totais e não cabe na página.
        var relatorio = RelatorioDeExemplo.Com([tabela, tabela with { }], orientacao: OrientacaoDoRelatorio.Retrato);

        var pdf = Gerar(relatorio);

        RelatorioDeExemplo.Paginas(pdf).Count.Should().BeGreaterThanOrEqualTo(2);
        // A célula é cortada pela troca de página (rodapé e cabeçalho no meio): conferem-se as palavras, em ordem.
        using var documento = PdfDocument.Open(pdf);
        var lidas = documento.GetPages().SelectMany(p => p.GetWords()).Select(w => w.Text)
            .Where(w => w.StartsWith("palavra", StringComparison.Ordinal)).ToList();
        string.Join(' ', lidas).Should().Be(palavras + " " + palavras);
    }

    [Fact]
    public void Texto_longo_de_4000_caracteres_sem_espacos_sai_inteiro()
    {
        // Uma palavra só, sem espaço nem quebra (o andamento colado de um sistema do tribunal).
        // Só com letras que nenhum outro texto do relatório usa sozinhas, para os pedaços serem achados na página.
        const string Letras = "kqwyz";
        var palavra = new string([.. Enumerable.Range(0, RelatorioLimites.TextoLongoMaximo).Select(i => Letras[i * 7 / 3 % 5])]);
        var andamento = new ColunaDoRelatorio("Andamento", TipoDeColuna.TextoLongo, 4);
        var tabela = new TabelaDoRelatorio("Consultas", [RelatorioDeExemplo.Titulo, andamento],
            [new GrupoDaTabela(null, [[new CelulaDeTexto("Consulta"), new CelulaDeTexto(palavra)]])], "Nenhuma consulta.");

        var pdf = Gerar(RelatorioDeExemplo.Com([tabela, tabela with { }], orientacao: OrientacaoDoRelatorio.Retrato));

        // A palavra é partida em linhas (e talvez em páginas): juntando os pedaços na ordem, ela volta inteira.
        using var documento = PdfDocument.Open(pdf);
        var pedacos = string.Concat(documento.GetPages().SelectMany(p => p.GetWords()).Select(w => w.Text)
            .Where(w => w.Length > 0 && w.All(Letras.Contains)));
        pedacos.Should().Be(palavra + palavra);
    }

    [Fact]
    public void Metadados_nao_levam_o_nome_de_quem_emitiu()
    {
        var pdf = Gerar(RelatorioDeExemplo.Com(emitidoPor: "SENTINELA-EMISSOR"));

        using var documento = PdfDocument.Open(pdf);
        documento.Information.Author.Should().Be("Araújo Advocacia");
        documento.Information.Title.Should().Be("Relatório de produtividade");
        string.Join("|", documento.Information.DocumentInformationDictionary!.Data.Values.Select(v => v.ToString()))
            .Should().NotContain("SENTINELA-EMISSOR");
    }

    [Fact]
    public void Paisagem_tem_pagina_mais_larga_que_alta_e_retrato_o_contrario()
    {
        using var paisagem = PdfDocument.Open(Gerar(RelatorioDeExemplo.Com()));
        using var retrato = PdfDocument.Open(Gerar(RelatorioDeExemplo.Com(orientacao: OrientacaoDoRelatorio.Retrato)));

        paisagem.GetPage(1).Width.Should().BeGreaterThan(paisagem.GetPage(1).Height);
        retrato.GetPage(1).Width.Should().BeLessThan(retrato.GetPage(1).Height);
    }

    [Fact]
    public async Task Geracoes_em_paralelo_nao_falham()
    {
        var pdfs = await Task.WhenAll(Enumerable.Range(0, 8).Select(_ => Task.Run(() => Gerar(RelatorioDeExemplo.Com()))));

        pdfs.Should().OnlyContain(pdf => Encoding.ASCII.GetString(pdf, 0, 4) == "%PDF");
    }

    private static int CountOf(string texto, string trecho)
    {
        var n = 0;
        for (var i = texto.IndexOf(trecho, StringComparison.Ordinal); i >= 0; i = texto.IndexOf(trecho, i + trecho.Length, StringComparison.Ordinal)) n++;
        return n;
    }
}
