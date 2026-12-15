using AtividadesJuridicas.Application.Atividades;
using AtividadesJuridicas.Application.Relatorios;

namespace AtividadesJuridicas.UnitTests.Application;

/// <summary>O montador do relatório de produtividade: textos, totais, atraso pela parte do produtor e fuso.</summary>
public class RelatorioDeProdutividadeTests
{
    private static readonly CalendarioFixo Calendario = new();
    private static readonly DateOnly Novembro = new(2026, 11, 1);
    private static readonly DateTime EmitidoEmUtc = new(2026, 12, 2, 13, 7, 0, DateTimeKind.Utc);

    private static DateTime Utc(int mes, int dia, int hora = 15, int minuto = 0) =>
        new(2026, mes, dia, hora, minuto, 0, DateTimeKind.Utc);

    private static AtividadeRealizada Realizada(
        string titulo, int complexidade = 1, DateOnly? entrega = null, DateTime? parte = null, DateTime? concluida = null,
        string? cliente = null, string? numero = null, string? processo = null, string? area = null) =>
        new(Guid.NewGuid(), titulo, complexidade, concluida ?? Utc(11, 10), cliente, numero, processo, area, entrega, parte);

    private static ProdutividadeDoProdutor Produtividade(
        string nome = "Rafael Tanaka", bool ativo = true, params AtividadeRealizada[] atividades) =>
        new(Guid.NewGuid(), nome, "Produção", null, ativo,
            [.. Enumerable.Range(1, 3).Select(c => new GrupoDeComplexidade(c, [.. atividades.Where(a => a.Complexidade == c)]))],
            null);

    private static Relatorio Montar(ProdutividadeDoProdutor produtividade, string? emitidoPor = "Diana Diretora") =>
        MontadorDoRelatorioDeProdutividade.Montar(produtividade, Novembro, Calendario, EmitidoEmUtc, emitidoPor);

    private static TabelaDoRelatorio Tabela(Relatorio relatorio) => Assert.Single(relatorio.Tabelas);

    [Fact]
    public void Tres_grupos_sempre_presentes_com_texto_de_vazio()
    {
        var tabela = Tabela(Montar(Produtividade(atividades: Realizada("Parecer", 2))));

        Assert.Equal("Atividades concluídas", tabela.Titulo);
        Assert.Equal("Complexidade", tabela.RotuloDoGrupo);
        Assert.Equal("Nenhuma atividade.", tabela.TextoDeVazio);
        Assert.Equal(["Complexidade 1", "Complexidade 2", "Complexidade 3"], tabela.Grupos.Select(g => g.Titulo));
        Assert.Equal([0, 1, 0], tabela.Grupos.Select(g => g.Linhas.Count));
        Assert.Equal(
            ["Título", "Cliente", "Processo", "Área", "Entrega combinada", "Parte concluída em", "Concluída em", "Dias de atraso"],
            tabela.Colunas.Select(c => c.Titulo));
        Assert.Equal(
            [TipoDeColuna.Texto, TipoDeColuna.Texto, TipoDeColuna.Texto, TipoDeColuna.Texto,
             TipoDeColuna.Data, TipoDeColuna.Data, TipoDeColuna.Data, TipoDeColuna.Numero],
            tabela.Colunas.Select(c => c.Tipo));
        Assert.Equal("No prazo", tabela.Colunas[^1].TextoQuandoZero);
    }

    [Fact]
    public void Linhas_seguem_a_ordem_do_grupo()
    {
        var tabela = Tabela(Montar(Produtividade(atividades:
            [Realizada("Primeira", concluida: Utc(11, 3)), Realizada("Segunda", concluida: Utc(11, 20))])));

        Assert.Equal(["Primeira", "Segunda"],
            tabela.Grupos[0].Linhas.Select(l => ((CelulaDeTexto)l[0]).Valor));
    }

    [Fact]
    public void Totais_por_complexidade_total_e_entregues_com_atraso()
    {
        var entrega = new DateOnly(2026, 11, 5);
        var relatorio = Montar(Produtividade(atividades:
        [
            Realizada("No prazo", 1, entrega, Utc(11, 5)),
            Realizada("Atrasada", 1, entrega, Utc(11, 8)),
            Realizada("Sem entrega", 2, null, Utc(11, 8)),
            Realizada("Também atrasada", 3, entrega, Utc(11, 6)),
        ]));

        Assert.Equal(
            [("Complexidade 1", 2, false), ("Complexidade 2", 1, false), ("Complexidade 3", 1, false), ("Total", 4, true),
             ("Entregues com atraso", 2, false)],
            relatorio.Totais.Select(t => (t.Rotulo, t.Valor, t.Destaque)));
    }

    [Fact]
    public void Dias_de_atraso()
    {
        var entrega = new DateOnly(2026, 10, 20);

        Assert.Equal(0, MontadorDoRelatorioDeProdutividade.DiasDeAtraso(entrega, Utc(10, 19), Calendario));
        // 20/10 23:30 no escritório é 21/10 02:30 em UTC: ainda no dia da entrega.
        Assert.Equal(0, MontadorDoRelatorioDeProdutividade.DiasDeAtraso(entrega, Utc(10, 21, 2, 30), Calendario));
        Assert.Equal(1, MontadorDoRelatorioDeProdutividade.DiasDeAtraso(entrega, Utc(10, 21, 3, 0), Calendario));
        Assert.Equal(3, MontadorDoRelatorioDeProdutividade.DiasDeAtraso(entrega, Utc(10, 23), Calendario));
        Assert.Null(MontadorDoRelatorioDeProdutividade.DiasDeAtraso(null, Utc(10, 23), Calendario));
        Assert.Null(MontadorDoRelatorioDeProdutividade.DiasDeAtraso(entrega, null, Calendario));
    }

    [Fact]
    public void Celulas_de_data_sao_do_dia_no_fuso()
    {
        var linha = Tabela(Montar(Produtividade(atividades: Realizada(
            "Parecer", entrega: new DateOnly(2026, 9, 28), parte: Utc(10, 1, 2, 30), concluida: Utc(10, 1, 2, 30)))))
            .Grupos[0].Linhas.Single();

        Assert.Equal(new CelulaDeData(new DateOnly(2026, 9, 28)), linha[4]);
        Assert.Equal(new CelulaDeData(new DateOnly(2026, 9, 30)), linha[5]);
        Assert.Equal(new CelulaDeData(new DateOnly(2026, 9, 30)), linha[6]);
        Assert.Equal(new CelulaDeNumero(2), linha[7]);
    }

    [Fact]
    public void Processo_com_numero_e_titulo_so_titulo_ou_vazio()
    {
        var tabela = Tabela(Montar(Produtividade(atividades:
        [
            Realizada("Com número", cliente: "Maria Silva", numero: "0001234-56.2026.8.26.0100", processo: "Cobrança", area: "Cível"),
            Realizada("Sem número", processo: "Cobrança"),
            Realizada("Sem processo"),
        ])));

        var linhas = tabela.Grupos[0].Linhas;
        Assert.Equal(
            [new CelulaDeTexto("Com número"), new CelulaDeTexto("Maria Silva"),
             new CelulaDeTexto("0001234-56.2026.8.26.0100 — Cobrança"), new CelulaDeTexto("Cível")],
            linhas[0].Take(4));
        Assert.Equal(new CelulaDeTexto("Cobrança"), linhas[1][2]);
        Assert.Equal(new CelulaDeTexto(null), linhas[2][2]);
        Assert.Equal(new CelulaDeTexto(null), linhas[2][1]);
        Assert.Equal(new CelulaDeTexto(null), linhas[2][3]);
    }

    [Fact]
    public void Cabecalho_marca_inativo_e_periodo()
    {
        var ativo = Montar(Produtividade("Rafael Tanaka"));
        var inativa = Montar(Produtividade("Iara", ativo: false));

        Assert.Equal([("Produtor", "Rafael Tanaka"), ("Período", "novembro/2026")],
            ativo.Cabecalho.Select(i => (i.Rotulo, i.Valor)));
        Assert.Equal("Iara (inativo)", inativa.Cabecalho[0].Valor);
    }

    [Fact]
    public void Observacao_emissao_orientacao_e_nome_do_arquivo()
    {
        var relatorio = Montar(Produtividade("Rafael Tanaka"));

        Assert.Equal("Relatório de produtividade", relatorio.Titulo);
        Assert.Equal(
            "Números calculados na emissão: uma atividade reaberta, excluída ou com a complexidade alterada muda meses " +
            "já passados. Dias de atraso contam do dia da entrega combinada atual até o dia em que o produtor concluiu " +
            "a parte dele; a data de entrega pode ter sido repactuada.",
            relatorio.Observacao);
        Assert.Null(relatorio.Aviso);
        Assert.Equal("Diana Diretora", relatorio.EmitidoPor);
        Assert.Equal(new DateTime(2026, 12, 2, 10, 7, 0), relatorio.EmitidoEm);
        Assert.Equal(DateTimeKind.Unspecified, relatorio.EmitidoEm.Kind);
        Assert.Equal(OrientacaoDoRelatorio.Paisagem, relatorio.Orientacao);
        Assert.Equal("produtividade-rafael-tanaka-2026-11", relatorio.NomeDoArquivo);
        Assert.Null(Montar(Produtividade(), emitidoPor: null).EmitidoPor);
    }

    [Fact]
    public void Nome_sem_letras_latinas_vira_so_produtividade_e_mes()
    {
        Assert.Equal("produtividade-2026-11", Montar(Produtividade("🙂 李")).NomeDoArquivo);
    }

    [Fact]
    public void Nome_muito_longo_nao_perde_o_mes()
    {
        var nome = Montar(Produtividade(string.Join(' ', Enumerable.Repeat("Bartolomeu", 20)))).NomeDoArquivo;

        Assert.True(nome.Length <= RelatorioLimites.NomeDeArquivoMaximo);
        Assert.StartsWith("produtividade-bartolomeu-", nome);
        Assert.EndsWith("-2026-11", nome);
        Assert.DoesNotContain("--", nome);
    }

    [Fact]
    public void Valores_no_tamanho_maximo_do_dominio_montam_sem_erro()
    {
        var relatorio = Montar(Produtividade(new string('n', 200), atividades: Realizada(
            new string('t', 200), cliente: new string('c', 200), numero: "0001234-56.2026.8.26.0100",
            processo: new string('p', 200), area: new string('a', 100), entrega: new DateOnly(2026, 11, 1), parte: Utc(11, 30))));

        Assert.Single(Tabela(relatorio).Grupos[0].Linhas);
    }
}
