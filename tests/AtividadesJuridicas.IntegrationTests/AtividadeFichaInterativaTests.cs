using Microsoft.AspNetCore.Components;
using AngleSharp.Dom;
using AtividadesJuridicas.Application.Atividades;
using AtividadesJuridicas.Application.Comum;
using AtividadesJuridicas.Application.Documentos;
using AtividadesJuridicas.Application.Identidade;
using AtividadesJuridicas.Application.Lembretes;
using AtividadesJuridicas.Domain.Atividades;
using AtividadesJuridicas.Domain.Documentos;
using AtividadesJuridicas.Domain.Identidade;
using AtividadesJuridicas.Web.Components.Atividades;
using AtividadesJuridicas.Web.Components.Layout;
using AtividadesJuridicas.Web.Components.Pages;
using AtividadesJuridicas.Web.Infra;
using Bunit;
using Microsoft.Extensions.DependencyInjection;

namespace AtividadesJuridicas.IntegrationTests;

public class AtividadeFichaInterativaTests : TelaInterativa
{
    private static readonly Guid Id = Guid.Parse("0199a3f2-7c1e-7000-8000-0000000000a7");

    private static readonly AcoesDaAtividade SemAcoes = new(false, false, false, false, false, false, false, false, false, false, false);

    /// <summary>A atividade do quadro: Feita, com uma responsável que concluiu e um pendente, versão 7.</summary>
    private static AtividadeDetalhe Detalhe(
        StatusAtividade status = StatusAtividade.Feita, AcoesDaAtividade? acoes = null, IReadOnlyList<HistoricoDetalhe>? historico = null) => new(
        Id, "Minuta de acordo trabalhista", "Redigir a minuta de acordo.", new DateOnly(2026, 10, 9), status, false, null,
        Guid.Parse("0199a3f2-7c1e-7000-8000-0000000000c1"), "Transportes Litoral Ltda.",
        Guid.Parse("0199a3f2-7c1e-7000-8000-0000000000f1"), "Litoral — reclamação trabalhista",
        Guid.Parse("0199a3f2-7c1e-7000-8000-0000000000e1"), "Trabalhista",
        TipoAutor.Usuario, "Marina Couto", AtorDaDiretoria.Id, AtorDaDiretoria.Nome,
        [
            new ResponsavelDetalhe(Guid.Parse("0199a3f2-7c1e-7000-8000-0000000000b1"), "Beatriz Lins", true, "Redigir a minuta.",
                new DateTime(2026, 10, 7, 19, 42, 0, DateTimeKind.Utc)),
            new ResponsavelDetalhe(Guid.Parse("0199a3f2-7c1e-7000-8000-0000000000b2"), "Otávio Brandão", false, null, null),
        ],
        historico ?? new[] { new HistoricoDetalhe(null, StatusAtividade.Criada, "Marina Couto", new DateTime(2026, 10, 1, 13, 2, 0, DateTimeKind.Utc), null) },
        acoes ?? SemAcoes, 7, 2);

    /// <summary>O perfil, a atividade e as listas dos comentários e dos documentos (com quantos de cada).</summary>
    private void Combinar(AtividadeDetalhe? detalhe = null, UsuarioAutenticado? ator = null, int comentarios = 0, int documentos = 0)
    {
        Despachante
            .Responde<ObterMeuAcesso, UsuarioAutenticado?>(ator ?? AtorDaDiretoria)
            .Responde<ObterAtividade, Resultado<AtividadeDetalhe>>(Resultado<AtividadeDetalhe>.Ok(detalhe ?? Detalhe()))
            .Responde<ListarComentariosDaAtividade, Resultado<IReadOnlyList<ComentarioDetalhe>>>(Resultado<IReadOnlyList<ComentarioDetalhe>>.Ok(
                [.. Enumerable.Range(1, comentarios).Select(i => new ComentarioDetalhe(
                    Guid.NewGuid(), Guid.NewGuid(), "Beatriz Lins", $"Comentário {i}", new DateTime(2026, 10, 7, 19, 45, 0, DateTimeKind.Utc)))]))
            .Responde<ListarDocumentosDaAtividade, Resultado<Pagina<DocumentoResumo>>>(Resultado<Pagina<DocumentoResumo>>.Ok(new(
                [.. Enumerable.Range(1, documentos).Select(i => new DocumentoResumo(
                    Guid.NewGuid(), $"documento-{i}.docx", $"documento-{i}.docx", 84 * 1024, CategoriaDocumento.DocumentoAtividade,
                    new DateTime(2026, 10, 7, 19, 40, 0, DateTimeKind.Utc), "Beatriz Lins", Id, "Minuta de acordo trabalhista"))],
                documentos, 1, 20)));
    }

    private IRenderedComponent<AtividadeFicha> Ficha() => Desenhar<AtividadeFicha>(p => p.Add(f => f.Id, Id));

    [Fact]
    public void Tocar_numa_aba_mostra_o_painel_dela_e_esconde_os_outros_no_mobile()
    {
        Combinar();
        var ficha = Ficha();
        ficha.Find(".aj-abas button[aria-selected=true]").TextContent.Should().Be("Detalhes");

        ficha.FindAll(".aj-abas button").Single(b => b.TextContent == "Histórico").Click();

        ficha.Find(".aj-abas button[aria-selected=true]").TextContent.Should().Be("Histórico");
        ficha.Markup.Should()
            .MatchRegex("<div class=\"aj-aba-painel\" id=\"historico-da-atividade\">\\s*<section class=\"aj-painel aj-painel--ficha aj-painel--historico\">\\s*<h2>Histórico</h2>")
            .And.MatchRegex("<div class=\"aj-aba-painel aj-aba-painel--oculta\" id=\"detalhes-da-atividade\">\\s*<div class=\"aj-tablet-mobile\">\\s*<div class=\"aj-grade\">")
            .And.MatchRegex("<div class=\"aj-aba-painel aj-aba-painel--oculta\" id=\"comentarios-da-atividade\">\\s*<section class=\"aj-painel[^\"]*\">\\s*<h2>Comentários</h2>")
            .And.MatchRegex("<div class=\"aj-aba-painel aj-aba-painel--oculta\" id=\"documentos-da-atividade\">\\s*<section class=\"aj-painel[^\"]*\">\\s*<div class=\"aj-painel__cabecalho\">\\s*<h2>Documentos</h2>");
    }

    [Fact]
    public void Cada_aba_aponta_para_os_paineis_dela()
    {
        Combinar();

        var ficha = Ficha();

        AbasInterativasTests.CadaAbaApontaParaOsPaineisDela(ficha,
            "detalhes-da-atividade", "comentarios-da-atividade", "documentos-da-atividade", "historico-da-atividade");
    }

    [Fact]
    public void Comentarios_e_documentos_aparecem_uma_vez_so_e_contam_nas_abas()
    {
        Combinar(comentarios: 2, documentos: 3);

        var ficha = Ficha();

        ficha.FindComponents<ComentariosDaAtividade>().Should().ContainSingle();
        ficha.FindComponents<DocumentosDaAtividade>().Should().ContainSingle();
        ficha.WaitForAssertion(() => ficha.FindAll(".aj-abas button").Select(b => b.TextContent).Should()
            .Equal("Detalhes", "Comentários2", "Documentos3", "Histórico"));
    }

    [Fact]
    public void Aba_fica_sem_contador_quando_a_lista_dela_falha()
    {
        Combinar(documentos: 3);
        Despachante.Responde<ListarComentariosDaAtividade, Resultado<IReadOnlyList<ComentarioDetalhe>>>(
            Resultado<IReadOnlyList<ComentarioDetalhe>>.Falha(TipoErro.Validacao, "Falha de teste."));

        var ficha = Ficha();

        ficha.WaitForAssertion(() => ficha.FindAll(".aj-abas button").Select(b => b.TextContent).Should()
            .Equal("Detalhes", "Comentários", "Documentos3", "Histórico"));
    }

    [Fact]
    public void Historico_traz_a_mudanca_o_autor_o_motivo_e_a_cor_da_situacao_nova()
    {
        Combinar(Detalhe(StatusAtividade.ParaCorrecao, historico:
        [
            new(null, StatusAtividade.Criada, null, new DateTime(2026, 10, 1, 13, 2, 0, DateTimeKind.Utc), null),
            new(StatusAtividade.Criada, StatusAtividade.EmAndamento, "Marina Couto", new DateTime(2026, 10, 1, 13, 20, 0, DateTimeKind.Utc), null),
            new(StatusAtividade.EmAndamento, StatusAtividade.Feita, "Otávio Brandão", new DateTime(2026, 10, 8, 12, 15, 0, DateTimeKind.Utc), null),
            new(StatusAtividade.Feita, StatusAtividade.ParaCorrecao, "Marina Couto", new DateTime(2026, 10, 8, 14, 0, 0, DateTimeKind.Utc),
                "Conferir os valores da cláusula terceira."),
        ]));

        var ficha = Ficha();

        // O desktop vem antes na marcação; o tablet e o mobile repetem o mesmo painel.
        ficha.FindAll(".aj-so-desktop .aj-historico__mudanca").Select(e => e.TextContent).Should()
            .Equal("Criada", "Criada → Em andamento", "Em andamento → Feita", "Feita → Para correção");
        ficha.FindAll(".aj-so-desktop .aj-historico__autor").Select(e => e.TextContent).Should()
            .Equal("Sistema · 01/10/2026 10:02", "Marina Couto · 01/10/2026 10:20", "Otávio Brandão · 08/10/2026 09:15",
                "Marina Couto · 08/10/2026 11:00");
        var itens = ficha.FindAll(".aj-so-desktop .aj-historico__item");
        itens.Select(i => i.QuerySelector(".aj-historico__motivo")?.TextContent).Should()
            .Equal(null, null, null, "Conferir os valores da cláusula terceira.");
        ficha.FindAll(".aj-so-desktop .aj-historico__ponto").Select(p => p.ClassName).Should().Equal(
            "aj-historico__ponto",
            "aj-historico__ponto aj-historico__ponto--andamento",
            "aj-historico__ponto aj-historico__ponto--feita",
            "aj-historico__ponto aj-historico__ponto--correcao aj-historico__ponto--atual");
        ficha.FindAll(".aj-so-desktop .aj-historico__linha").Should().HaveCount(3);
    }

    [Fact]
    public void Responsaveis_trazem_a_parte_concluida_com_as_duas_datas_e_o_pendente_sem_icone()
    {
        Combinar();

        var ficha = Ficha();

        var beatriz = ficha.FindAll(".aj-painel--responsaveis .aj-responsavel")[0];
        beatriz.QuerySelector(".aj-avatar")!.TextContent.Should().Be("BL");
        beatriz.QuerySelector(".aj-avatar")!.ClassName.Should().Be($"aj-avatar {AvatarDePessoa.Classe("Beatriz Lins")}");
        beatriz.QuerySelector(".aj-responsavel__estado svg").Should().NotBeNull();
        beatriz.QuerySelector(".aj-responsavel__estado .aj-so-desktop")!.TextContent.Should().Be("Concluída em 07/10/2026 16:42");
        beatriz.QuerySelector(".aj-responsavel__estado .aj-tablet-mobile")!.TextContent.Should().Be("Concluída em 07/10 16:42");
        beatriz.QuerySelector(".aj-responsavel__direcionamento")!.TextContent.Should().Be("Redigir a minuta.");
        // O direcionamento de outra pessoa não chega do servidor: sem ele, a linha não aparece.
        var otavio = ficha.FindAll(".aj-painel--responsaveis .aj-responsavel")[1];
        otavio.QuerySelector(".aj-responsavel__estado--pendente")!.TextContent.Should().Be("Pendente");
        otavio.QuerySelector(".aj-responsavel__estado svg").Should().BeNull();
        otavio.QuerySelector(".aj-responsavel__direcionamento").Should().BeNull();
    }

    [Fact]
    public void Recado_de_outra_tela_aparece_uma_vez_no_topo()
    {
        Combinar();
        Services.GetRequiredService<Recados>().Deixar("Responsáveis salvos.");

        var ficha = Ficha();

        ficha.Find("p.aj-aviso--sucesso").TextContent.Should().Be("Responsáveis salvos.");
        // O recado da navegação não toma o foco: ele fica no título da página.
        ficha.Find("p.aj-aviso--sucesso").HasAttribute("tabindex").Should().BeFalse();
        Services.GetRequiredService<Recados>().Retirar().Should().BeNull();
    }

    /// <summary>O contador do menu, com o ator conhecido como o layout faria, e a resposta da contagem.</summary>
    private ContadorDeLembretes ContadorComNovas(int novas)
    {
        Despachante.Responde<ContarMeusLembretesNovos, Resultado<int>>(Resultado<int>.Ok(novas));
        var contador = Services.GetRequiredService<ContadorDeLembretes>();
        contador.ConhecerAtor(AtorDaDiretoria);
        return contador;
    }

    [Fact]
    public void Ficha_marca_o_lembrete_como_visto_uma_vez_e_atualiza_o_contador()
    {
        Combinar();
        Despachante.Responde<MarcarLembreteDaAtividadeVisto, Resultado>(Resultado.Ok());
        var contador = ContadorComNovas(2);

        var ficha = Ficha();
        ficha.FindAll(".aj-abas button").Single(b => b.TextContent.StartsWith("Histórico")).Click();

        ficha.WaitForAssertion(() => contador.Novos.Should().Be(2));
        Despachante.Recebidas.OfType<MarcarLembreteDaAtividadeVisto>().Should().ContainSingle()
            .Which.Should().Be(new MarcarLembreteDaAtividadeVisto(Id));
    }

    [Fact]
    public void Falha_ao_marcar_o_visto_nao_aparece_e_nao_atualiza_o_contador()
    {
        Combinar();
        Despachante.Responde<MarcarLembreteDaAtividadeVisto, Resultado>(_ => throw new InvalidOperationException("banco fora do ar"));
        var contador = ContadorComNovas(2);

        var ficha = Ficha();

        ficha.WaitForAssertion(() => Despachante.Recebidas.OfType<MarcarLembreteDaAtividadeVisto>().Should().ContainSingle());
        ficha.Find("h1.aj-titulo").TextContent.Should().Be("Minuta de acordo trabalhista");
        ficha.Markup.Should().NotContain("banco fora do ar").And.NotContain("aj-aviso--erro");
        Despachante.Recebidas.OfType<ContarMeusLembretesNovos>().Should().BeEmpty();
        contador.Novos.Should().BeNull();
    }

    [Fact]
    public void Ficha_que_nao_carrega_nao_marca_o_visto()
    {
        Combinar();
        Despachante
            .Responde<ObterAtividade, Resultado<AtividadeDetalhe>>(Resultado<AtividadeDetalhe>.Falha(TipoErro.NaoEncontrado, "Atividade não encontrada."))
            .Responde<MarcarLembreteDaAtividadeVisto, Resultado>(Resultado.Ok());

        var ficha = Ficha();

        ficha.Markup.Should().Contain("Atividade não encontrada.");
        Despachante.Recebidas.OfType<MarcarLembreteDaAtividadeVisto>().Should().BeEmpty();
    }

    [Fact]
    public void Nao_encontrada_mostra_o_voltar_sem_paineis_e_nao_consulta_comentarios_nem_documentos()
    {
        Combinar();
        Despachante.Responde<ObterAtividade, Resultado<AtividadeDetalhe>>(
            Resultado<AtividadeDetalhe>.Falha(TipoErro.NaoEncontrado, "Atividade não encontrada."));

        var ficha = Ficha();

        ficha.Markup.Should().Contain("Atividade não encontrada.").And.Contain("href=\"/atividades\"");
        ficha.FindAll(".aj-abas").Should().BeEmpty();
        ficha.FindComponents<ComentariosDaAtividade>().Should().BeEmpty();
        Despachante.Recebidas.OfType<ListarComentariosDaAtividade>().Should().BeEmpty();
        Despachante.Recebidas.OfType<ListarDocumentosDaAtividade>().Should().BeEmpty();
    }

    [Fact]
    public void Falha_na_consulta_mostra_o_erro_e_tentar_de_novo_traz_a_ficha()
    {
        var tentativas = 0;
        Combinar();
        Despachante.Responde<ObterAtividade, Resultado<AtividadeDetalhe>>(_ => ++tentativas == 1
            ? Resultado<AtividadeDetalhe>.Falha(TipoErro.Validacao, "Falha de teste.")
            : Resultado<AtividadeDetalhe>.Ok(Detalhe()));
        var ficha = Ficha();
        ficha.Markup.Should().Contain("Falha de teste.");
        ficha.FindAll(".aj-abas").Should().BeEmpty();
        Despachante.Recebidas.OfType<ListarComentariosDaAtividade>().Should().BeEmpty();

        ficha.FindAll("button").Single(b => b.TextContent == "Tentar de novo").Click();

        ficha.WaitForAssertion(() => ficha.Find("h1.aj-titulo").TextContent.Should().Be("Minuta de acordo trabalhista"));
        ficha.Markup.Should().NotContain("Falha de teste.");
    }

    [Fact]
    public void Comentarios_que_descobrem_a_atividade_sumida_levam_a_ficha_ao_nao_encontrada()
    {
        var leituras = 0;
        Combinar();
        Despachante
            .Responde<ObterAtividade, Resultado<AtividadeDetalhe>>(_ => ++leituras == 1
                ? Resultado<AtividadeDetalhe>.Ok(Detalhe())
                : Resultado<AtividadeDetalhe>.Falha(TipoErro.NaoEncontrado, "Atividade não encontrada."))
            .Responde<ListarComentariosDaAtividade, Resultado<IReadOnlyList<ComentarioDetalhe>>>(
                Resultado<IReadOnlyList<ComentarioDetalhe>>.Falha(TipoErro.NaoEncontrado, "Atividade não encontrada."));

        var ficha = Ficha();

        ficha.WaitForAssertion(() => ficha.FindAll(".aj-abas").Should().BeEmpty());
        ficha.Markup.Should().Contain("Atividade não encontrada.");
        Despachante.Recebidas.OfType<ObterAtividade>().Should().HaveCount(2);
    }

    [Fact]
    public void Acesso_negado_num_componente_encerra_a_tela()
    {
        Combinar();
        Despachante.Responde<ListarComentariosDaAtividade, Resultado<IReadOnlyList<ComentarioDetalhe>>>(
            Resultado<IReadOnlyList<ComentarioDetalhe>>.Falha(TipoErro.AcessoNegado, "Acesso negado."));

        var ficha = Ficha();

        ficha.WaitForAssertion(() => ficha.Markup.Should().Contain("Seu acesso foi encerrado. Entre novamente."));
        ficha.Markup.Should().NotContain("Minuta de acordo trabalhista").And.NotContain("<h2>Comentários</h2>").And.NotContain("<h2>Documentos</h2>");
        ficha.FindAll(".aj-abas").Should().BeEmpty();
        ficha.FindComponents<ComentariosDaAtividade>().Should().BeEmpty();
        ficha.FindComponents<DocumentosDaAtividade>().Should().BeEmpty();
    }

    [Fact]
    public void Acesso_negado_nos_documentos_tambem_encerra_a_tela_inteira()
    {
        Combinar();
        Despachante.Responde<ListarDocumentosDaAtividade, Resultado<Pagina<DocumentoResumo>>>(
            Resultado<Pagina<DocumentoResumo>>.Falha(TipoErro.AcessoNegado, "Acesso negado."));

        var ficha = Ficha();

        ficha.WaitForAssertion(() => ficha.Markup.Should().Contain("Seu acesso foi encerrado. Entre novamente."));
        ficha.Markup.Should().NotContain("Minuta de acordo trabalhista").And.NotContain("<h2>Comentários</h2>").And.NotContain("<h2>Documentos</h2>");
        ficha.FindAll(".aj-abas").Should().BeEmpty();
    }

    // ---- Ações da ficha ----

    private const string NaFaixa = ".aj-painel__botoes--faixa button";
    private const string NaConfirmacao = "[role=alertdialog] button";

    private static AcoesDaAtividade Acoes(bool editar = false, bool responsaveis = false, bool trocarRevisor = false,
        bool concluir = false, bool aprovar = false, bool reabrir = false, bool excluir = false) =>
        new(editar, responsaveis, trocarRevisor, concluir, aprovar, reabrir, excluir, false, false, false, false);

    private static void Clicar<T>(IRenderedComponent<T> tela, string seletor, string texto) where T : IComponent =>
        tela.FindAll(seletor).First(e => e.TextContent == texto).Click();

    private static List<string> Textos(IEnumerable<IElement> elementos) =>
        [.. elementos.Select(e => e.TextContent.Trim()).Where(t => t.Length > 0)];

    private static List<string> Lista(string textos) => textos.Length == 0 ? [] : [.. textos.Split('|')];

    private IRenderedComponent<ComBarraSuperior<AtividadeFicha>> FichaComBarra() =>
        Desenhar<ComBarraSuperior<AtividadeFicha>>(p => p.AddUnmatched(nameof(AtividadeFicha.Id), Id));

    [Theory]
    // Permissões (editar, responsáveis, trocar revisor, concluir, aprovar/devolver, reabrir, excluir) → faixa, divisor,
    // "Mais ações" e barra fixa do mobile. Os casos A a F da tabela da tarefa e as bordas do divisor.
    [InlineData(false, false, false, false, false, false, false, "", false, "", "")]
    [InlineData(false, false, false, true, false, false, false, "Concluir minha parte", false, "", "Concluir minha parte")]
    [InlineData(false, false, false, false, true, false, false, "Aprovar|Devolver", false, "", "Devolver|Aprovar")]
    // Responsáveis e Trocar revisor ficam no quadro "Responsáveis", não na faixa nem no "Mais ações".
    [InlineData(true, false, true, false, true, false, true, "Aprovar|Devolver|Editar|Excluir", true, "Editar|Excluir", "Devolver|Aprovar")]
    [InlineData(true, true, true, false, false, false, true, "Editar|Excluir", false, "Editar|Excluir", "")]
    [InlineData(true, true, true, true, false, false, true, "Concluir minha parte|Editar|Excluir", true, "Editar|Excluir", "Concluir minha parte")]
    [InlineData(true, false, false, false, false, true, true, "Reabrir|Editar|Excluir", true, "Editar|Excluir", "Reabrir")]
    [InlineData(true, false, true, false, false, false, true, "Editar|Excluir", false, "Editar|Excluir", "")]
    [InlineData(false, true, true, false, false, false, false, "", false, "", "")]
    public void Cada_acao_aparece_so_com_a_sua_permissao(
        bool editar, bool responsaveis, bool trocarRevisor, bool concluir, bool aprovar, bool reabrir, bool excluir,
        string faixa, bool divisor, string maisAcoes, string barraFixa)
    {
        Combinar(Detalhe(acoes: new(editar, responsaveis, trocarRevisor, concluir, aprovar, reabrir, excluir, false, false, false, false)));

        var ficha = FichaComBarra();

        ficha.Find(".aj-barra-superior h1").TextContent.Should().Be("Atividade");
        ficha.Find("h1.aj-titulo").TextContent.Should().Be("Minuta de acordo trabalhista");
        ficha.FindAll(".aj-painel__botoes--faixa").Should().HaveCount(faixa.Length == 0 ? 0 : 1);
        Textos(ficha.FindAll(".aj-painel__botoes--faixa a, .aj-painel__botoes--faixa button")).Should().Equal(Lista(faixa));
        ficha.FindAll(".aj-painel__divisor").Should().HaveCount(divisor ? 1 : 0);
        ficha.FindAll(".aj-painel__botoes--faixa button[aria-label='Excluir atividade']").Should().HaveCount(excluir ? 1 : 0);
        ficha.FindAll(".aj-barra-superior button[aria-label='Mais ações']").Should().HaveCount(maisAcoes.Length == 0 ? 0 : 1);
        Textos(ficha.FindAll(".aj-barra-superior .aj-menu-acoes__item")).Should().Equal(Lista(maisAcoes));
        ficha.FindAll(".aj-barra-superior .aj-menu-acoes__item--perigo").Should().HaveCount(excluir ? 1 : 0);
        Textos(ficha.FindAll(".aj-acoes--fixa a, .aj-acoes--fixa button")).Should().Equal(Lista(barraFixa));
    }

    [Fact]
    public void Concluir_minha_parte_pede_a_confirmacao_e_confirmar_envia_recarrega_e_avisa()
    {
        var concluida = false;
        Combinar(ator: AtorDaProducao);
        Despachante
            .Responde<ObterAtividade, Resultado<AtividadeDetalhe>>(_ => Resultado<AtividadeDetalhe>.Ok(concluida
                ? Detalhe(StatusAtividade.Feita)
                : Detalhe(StatusAtividade.EmAndamento, Acoes(concluir: true))))
            .Responde<ConcluirMinhaParte, Resultado>(_ =>
            {
                concluida = true;
                return Resultado.Ok();
            });
        var ficha = Ficha();

        Clicar(ficha, NaFaixa, "Concluir minha parte");

        ficha.Find("[role=alertdialog]").GetAttribute("aria-label").Should().Be("Confirmar conclusão");
        ficha.Find("[role=alertdialog] strong").TextContent.Should().Be("Concluir a sua parte em Minuta de acordo trabalhista?");
        ficha.Find("[role=alertdialog] .aj-aviso__texto").TextContent.Should().Contain("A sua parte fica registrada como concluída.");
        Textos(ficha.FindAll(NaConfirmacao)).Should().Equal("Cancelar", "Concluir minha parte");

        Clicar(ficha, NaConfirmacao, "Concluir minha parte");

        ficha.WaitForAssertion(() => ficha.Find("p.aj-aviso--sucesso").TextContent.Should().Be("Sua parte foi concluída."));
        Despachante.Recebidas.OfType<ConcluirMinhaParte>().Should().ContainSingle().Which.Should().Be(new ConcluirMinhaParte(Id));
        Despachante.Recebidas.OfType<ObterAtividade>().Should().HaveCount(2);
        ficha.FindAll("[role=alertdialog]").Should().BeEmpty();
        // A ficha recarregada é a de agora: Feita, e sem a ação que acabou de ser feita.
        ficha.Find("h1.aj-titulo").TextContent.Should().Be("Minuta de acordo trabalhista");
        ficha.FindAll(".aj-painel__botoes--faixa").Should().BeEmpty();
        ficha.Markup.Should().MatchRegex("aj-etiqueta--feita[^\"]*\">Feita</span>");
    }

    [Fact]
    public void Aprovar_pede_a_confirmacao_e_confirmar_envia_recarrega_e_avisa()
    {
        var aprovada = false;
        Combinar();
        Despachante
            .Responde<ObterAtividade, Resultado<AtividadeDetalhe>>(_ => Resultado<AtividadeDetalhe>.Ok(aprovada
                ? Detalhe(StatusAtividade.Concluida, Acoes(editar: true, reabrir: true, excluir: true))
                : Detalhe(acoes: Acoes(editar: true, trocarRevisor: true, aprovar: true, excluir: true))))
            .Responde<AprovarAtividade, Resultado>(_ =>
            {
                aprovada = true;
                return Resultado.Ok();
            });
        var ficha = Ficha();

        Clicar(ficha, NaFaixa, "Aprovar");

        ficha.Find("[role=alertdialog]").GetAttribute("aria-label").Should().Be("Confirmar aprovação");
        ficha.Find("[role=alertdialog] strong").TextContent.Should().Be("Aprovar Minuta de acordo trabalhista?");
        ficha.Find("[role=alertdialog] .aj-aviso__texto").TextContent.Should().Contain("A atividade fica concluída.");
        Textos(ficha.FindAll(NaConfirmacao)).Should().Equal("Cancelar", "Aprovar");

        Clicar(ficha, NaConfirmacao, "Aprovar");

        ficha.WaitForAssertion(() => ficha.Find("p.aj-aviso--sucesso").TextContent.Should().Be("Atividade aprovada."));
        Despachante.Recebidas.OfType<AprovarAtividade>().Should().ContainSingle().Which.Should().Be(new AprovarAtividade(Id));
        Despachante.Recebidas.OfType<ObterAtividade>().Should().HaveCount(2);
        ficha.FindAll("[role=alertdialog]").Should().BeEmpty();
        Textos(ficha.FindAll(".aj-painel__botoes--faixa a, .aj-painel__botoes--faixa button")).Should().Equal("Reabrir", "Editar", "Excluir");
    }

    [Fact]
    public void Excluir_pede_a_confirmacao_e_confirmar_envia_com_a_versao_e_volta_a_lista_com_o_recado()
    {
        Combinar(Detalhe(acoes: Acoes(editar: true, excluir: true)));
        Despachante.Responde<ExcluirAtividade, Resultado>(Resultado.Ok());
        var ficha = Ficha();

        Clicar(ficha, NaFaixa, "Excluir");

        ficha.Find("[role=alertdialog]").GetAttribute("aria-label").Should().Be("Confirmar exclusão");
        ficha.Find("[role=alertdialog] strong").TextContent.Should().Be("Confirmar a exclusão de Minuta de acordo trabalhista?");
        ficha.Find("[role=alertdialog] .aj-aviso__texto").TextContent.Should()
            .Contain("A atividade sai das listas com os responsáveis e o histórico.");
        Textos(ficha.FindAll(NaConfirmacao)).Should().Equal("Cancelar", "Confirmar exclusão");

        Clicar(ficha, NaConfirmacao, "Confirmar exclusão");

        ficha.WaitForAssertion(() => Services.GetRequiredService<NavigationManager>().Uri.Should().EndWith("/atividades"));
        Despachante.Recebidas.OfType<ExcluirAtividade>().Should().ContainSingle().Which.Should().Be(new ExcluirAtividade(Id, 7));
        Services.GetRequiredService<Recados>().Retirar()!.Texto.Should().Be("Atividade excluída.");
    }

    [Fact]
    public void Excluir_vindo_de_produtores_tambem_volta_a_lista_de_atividades_com_o_recado()
    {
        var produtor = Guid.Parse("0199a3f2-7c1e-7000-8000-0000000000d1");
        Combinar(Detalhe(acoes: Acoes(editar: true, excluir: true)));
        Despachante.Responde<ExcluirAtividade, Resultado>(Resultado.Ok());
        // A ficha lê "de" e "produtor" do endereço: a navegação de teste começa nele.
        Services.GetRequiredService<NavigationManager>().NavigateTo($"/atividades/{Id}?de=produtores&produtor={produtor}");
        var ficha = Ficha();
        // O voltar é o da tela do produtor: o endereço chegou à ficha.
        ficha.Find("a.aj-voltar").GetAttribute("href").Should().Be($"/produtores/{produtor}");

        Clicar(ficha, NaFaixa, "Excluir");
        Clicar(ficha, NaConfirmacao, "Confirmar exclusão");

        // Produtores não lê recados: a exclusão volta sempre à lista de atividades, que mostra o recado.
        ficha.WaitForAssertion(() => Services.GetRequiredService<NavigationManager>().Uri.Should().EndWith("/atividades"));
        Services.GetRequiredService<Recados>().Retirar()!.Texto.Should().Be("Atividade excluída.");
    }

    [Fact]
    public void Depois_de_excluir_com_sucesso_o_botao_fica_travado_ate_a_navegacao()
    {
        Combinar(Detalhe(acoes: Acoes(editar: true, excluir: true)));
        Despachante.Responde<ExcluirAtividade, Resultado>(Resultado.Ok());
        var ficha = Ficha();
        Clicar(ficha, NaFaixa, "Excluir");
        Clicar(ficha, NaConfirmacao, "Confirmar exclusão");
        ficha.WaitForAssertion(() => Services.GetRequiredService<NavigationManager>().Uri.Should().EndWith("/atividades"));

        Clicar(ficha, NaConfirmacao, "Confirmar exclusão");

        Despachante.Recebidas.OfType<ExcluirAtividade>().Should().ContainSingle();
        ficha.FindAll(NaConfirmacao).Should().OnlyContain(b => b.HasAttribute("disabled"));
    }

    [Fact]
    public void Excluir_pelo_mais_acoes_do_mobile_abre_a_mesma_confirmacao()
    {
        Combinar(Detalhe(acoes: Acoes(editar: true, excluir: true)));
        var ficha = FichaComBarra();

        ficha.Find(".aj-barra-superior button[aria-label='Mais ações']").Click();
        ficha.Find(".aj-barra-superior .aj-menu-acoes__item--perigo").Click();

        ficha.Find("[role=alertdialog]").GetAttribute("aria-label").Should().Be("Confirmar exclusão");
        Despachante.Recebidas.OfType<ExcluirAtividade>().Should().BeEmpty();
    }

    [Theory]
    [InlineData("Concluir minha parte", "Confirmar conclusão")]
    [InlineData("Aprovar", "Confirmar aprovação")]
    [InlineData("Excluir", "Confirmar exclusão")]
    public void Cancelar_fecha_a_confirmacao_e_nao_envia_nada(string acao, string rotulo)
    {
        var acoes = acao switch
        {
            "Concluir minha parte" => Acoes(concluir: true),
            "Aprovar" => Acoes(aprovar: true),
            _ => Acoes(editar: true, excluir: true),
        };
        Combinar(Detalhe(acoes: acoes));
        var ficha = Ficha();
        Clicar(ficha, NaFaixa, acao);
        ficha.Find("[role=alertdialog]").GetAttribute("aria-label").Should().Be(rotulo);

        Clicar(ficha, NaConfirmacao, "Cancelar");

        ficha.FindAll("[role=alertdialog]").Should().BeEmpty();
        ficha.FindAll(NaFaixa).Should().Contain(b => b.TextContent == acao);
        Despachante.Recebidas.OfType<ConcluirMinhaParte>().Should().BeEmpty();
        Despachante.Recebidas.OfType<AprovarAtividade>().Should().BeEmpty();
        Despachante.Recebidas.OfType<ExcluirAtividade>().Should().BeEmpty();
        Despachante.Recebidas.OfType<ObterAtividade>().Should().ContainSingle();
    }

    [Fact]
    public void Pedir_outra_confirmacao_troca_a_aberta_e_tira_o_recado()
    {
        Combinar(Detalhe(acoes: Acoes(editar: true, aprovar: true, excluir: true)));
        Services.GetRequiredService<Recados>().Deixar("Responsáveis salvos.");
        var ficha = Ficha();
        ficha.Find("p.aj-aviso--sucesso").TextContent.Should().Be("Responsáveis salvos.");

        Clicar(ficha, NaFaixa, "Aprovar");
        Clicar(ficha, NaFaixa, "Excluir");

        ficha.FindAll("[role=alertdialog]").Should().ContainSingle()
            .Which.GetAttribute("aria-label").Should().Be("Confirmar exclusão");
        ficha.FindAll("p.aj-aviso--sucesso").Should().BeEmpty();
    }

    [Fact]
    public void Clique_duplo_em_concluir_minha_parte_envia_uma_vez()
    {
        var resposta = new TaskCompletionSource<Resultado>();
        Combinar(Detalhe(StatusAtividade.EmAndamento, Acoes(concluir: true)), ator: AtorDaProducao);
        Despachante.RespondeDepois<ConcluirMinhaParte, Resultado>(resposta.Task);
        var ficha = Ficha();
        Clicar(ficha, NaFaixa, "Concluir minha parte");

        Clicar(ficha, NaConfirmacao, "Concluir minha parte");
        ficha.FindAll(NaConfirmacao).Should().OnlyContain(b => b.HasAttribute("disabled"));
        ficha.FindAll(NaFaixa).Should().OnlyContain(b => b.HasAttribute("disabled"));
        Clicar(ficha, NaConfirmacao, "Concluir minha parte");
        Clicar(ficha, NaFaixa, "Concluir minha parte");
        resposta.SetResult(Resultado.Ok());

        ficha.WaitForAssertion(() => ficha.Markup.Should().Contain("Sua parte foi concluída."));
        Despachante.Recebidas.OfType<ConcluirMinhaParte>().Should().ContainSingle();
    }

    [Fact]
    public void Clique_duplo_em_aprovar_envia_uma_vez()
    {
        var resposta = new TaskCompletionSource<Resultado>();
        Combinar(Detalhe(acoes: Acoes(aprovar: true)));
        Despachante.RespondeDepois<AprovarAtividade, Resultado>(resposta.Task);
        var ficha = Ficha();
        Clicar(ficha, NaFaixa, "Aprovar");

        Clicar(ficha, NaConfirmacao, "Aprovar");
        ficha.FindAll(NaConfirmacao).Should().OnlyContain(b => b.HasAttribute("disabled"));
        Clicar(ficha, NaConfirmacao, "Aprovar");
        Clicar(ficha, NaFaixa, "Aprovar");
        resposta.SetResult(Resultado.Ok());

        ficha.WaitForAssertion(() => ficha.Markup.Should().Contain("Atividade aprovada."));
        Despachante.Recebidas.OfType<AprovarAtividade>().Should().ContainSingle();
    }

    [Fact]
    public void Recusa_mostra_o_erro_e_traz_a_ficha_como_esta_agora()
    {
        var leituras = 0;
        Combinar();
        Despachante
            .Responde<ObterAtividade, Resultado<AtividadeDetalhe>>(_ => Resultado<AtividadeDetalhe>.Ok(++leituras == 1
                ? Detalhe(acoes: Acoes(aprovar: true))
                : Detalhe(StatusAtividade.Concluida)))
            .Responde<AprovarAtividade, Resultado>(Resultado.Falha(TipoErro.Validacao,
                "A atividade só pode ser aprovada ou devolvida quando está feita ou corrigida."));
        var ficha = Ficha();
        Clicar(ficha, NaFaixa, "Aprovar");

        Clicar(ficha, NaConfirmacao, "Aprovar");

        ficha.WaitForAssertion(() => ficha.Find("[role=alert]").TextContent.Should()
            .Contain("A atividade só pode ser aprovada ou devolvida quando está feita ou corrigida."));
        Despachante.Recebidas.OfType<ObterAtividade>().Should().HaveCount(2);
        ficha.FindAll("[role=alertdialog]").Should().BeEmpty();
        ficha.Find("h1.aj-titulo").TextContent.Should().Be("Minuta de acordo trabalhista");
        ficha.FindAll(".aj-painel__botoes--faixa").Should().BeEmpty();
    }

    [Fact]
    public void Exclusao_recusada_mostra_o_erro_recarrega_e_nao_sai_da_ficha()
    {
        Combinar(Detalhe(acoes: Acoes(editar: true, excluir: true)));
        Despachante.Responde<ExcluirAtividade, Resultado>(Resultado.Falha(TipoErro.Conflito,
            "A atividade foi alterada por outra pessoa. Recarregue e tente novamente."));
        var ficha = Ficha();
        Clicar(ficha, NaFaixa, "Excluir");

        Clicar(ficha, NaConfirmacao, "Confirmar exclusão");

        ficha.WaitForAssertion(() => ficha.Find("[role=alert]").TextContent.Should()
            .Contain("A atividade foi alterada por outra pessoa. Recarregue e tente novamente."));
        Despachante.Recebidas.OfType<ObterAtividade>().Should().HaveCount(2);
        ficha.FindAll("[role=alertdialog]").Should().BeEmpty();
        ficha.FindAll(NaFaixa).Should().OnlyContain(b => !b.HasAttribute("disabled"));
        Services.GetRequiredService<NavigationManager>().Uri.Should().NotEndWith("/atividades");
        Services.GetRequiredService<Recados>().Retirar().Should().BeNull();
    }

    [Fact]
    public void Recarga_que_falha_depois_do_sucesso_avisa_que_a_ficha_nao_foi_atualizada()
    {
        var leituras = 0;
        Combinar();
        Despachante
            .Responde<ObterAtividade, Resultado<AtividadeDetalhe>>(_ => ++leituras == 1
                ? Resultado<AtividadeDetalhe>.Ok(Detalhe(acoes: Acoes(aprovar: true)))
                : Resultado<AtividadeDetalhe>.Falha(TipoErro.Validacao, "Falha de teste."))
            .Responde<AprovarAtividade, Resultado>(Resultado.Ok());
        var ficha = Ficha();
        Clicar(ficha, NaFaixa, "Aprovar");

        Clicar(ficha, NaConfirmacao, "Aprovar");

        ficha.WaitForAssertion(() => ficha.Markup.Should().Contain("Atividade aprovada, mas não foi possível atualizar a ficha."));
        // Dados antigos não ficam na tela: no lugar da ficha, o erro da consulta com "Tentar de novo".
        ficha.Markup.Should().Contain("Falha de teste.").And.Contain("Tentar de novo");
        ficha.FindAll(".aj-abas").Should().BeEmpty();
    }

    [Fact]
    public void Acesso_negado_numa_acao_encerra_a_tela()
    {
        Combinar(Detalhe(acoes: Acoes(aprovar: true)));
        Despachante.Responde<AprovarAtividade, Resultado>(Resultado.Falha(TipoErro.AcessoNegado, "Acesso negado."));
        var ficha = Ficha();
        Clicar(ficha, NaFaixa, "Aprovar");

        Clicar(ficha, NaConfirmacao, "Aprovar");

        ficha.WaitForAssertion(() => ficha.Markup.Should().Contain("Seu acesso foi encerrado. Entre novamente."));
        ficha.Markup.Should().NotContain("Minuta de acordo trabalhista").And.NotContain("Acesso negado.");
        Despachante.Recebidas.OfType<ObterAtividade>().Should().ContainSingle();
    }

    private static readonly Guid ProdutorDeOrigem = Guid.Parse("0199a3f2-7c1e-7000-8000-0000000000d1");

    private static IEnumerable<string> LinksDeAcao(IRenderedComponent<AtividadeFicha> ficha) =>
        ficha.FindAll($"a[href^='/atividades/{Id}/']").Select(a => a.GetAttribute("href")!).Distinct();

    [Fact]
    public void Vindo_de_produtores_os_links_de_acao_levam_a_origem_adiante()
    {
        Combinar(Detalhe(acoes: Acoes(editar: true, responsaveis: true, trocarRevisor: true, aprovar: true)));
        Services.GetRequiredService<NavigationManager>().NavigateTo($"/atividades/{Id}?de=produtores&produtor={ProdutorDeOrigem}&mes=2026-10");

        var ficha = Ficha();

        var consulta = $"?de=produtores&produtor={ProdutorDeOrigem}&mes=2026-10";
        LinksDeAcao(ficha).Should().BeEquivalentTo([$"/atividades/{Id}/editar{consulta}"]);
    }

    // Reabrir abre um diálogo sobre a ficha: depois de gravar, o endereço (com a origem) fica como estava.
    [Fact]
    public void Reabrir_de_produtores_mantem_a_origem_no_endereco()
    {
        Combinar(Detalhe(StatusAtividade.Concluida, Acoes(editar: true, reabrir: true)));
        Despachante.Responde<ReabrirAtividade, Resultado>(Resultado.Ok());
        var navegacao = Services.GetRequiredService<NavigationManager>();
        navegacao.NavigateTo($"/atividades/{Id}?de=produtores&produtor={ProdutorDeOrigem}&mes=2026-10");
        var ficha = Ficha();
        LinksDeAcao(ficha).Should().NotContain(l => l.Contains("/reabrir"));

        ficha.Find("#reabrir-faixa").Click();
        ficha.Find("dialog textarea").Change("O cliente pediu uma nova versão.");
        ficha.Find("form#formulario-do-motivo").Submit();

        ficha.WaitForAssertion(() => ficha.Find("p.aj-aviso--sucesso").TextContent.Should().Be("Atividade reaberta."));
        navegacao.Uri.Should().EndWith($"/atividades/{Id}?de=produtores&produtor={ProdutorDeOrigem}&mes=2026-10");
    }

    [Theory]
    [InlineData("lixo")]
    [InlineData("%3Cscript%3E")]
    [InlineData("2026-10%26x%3D1")]
    public void Vindo_de_produtores_mes_estranho_nao_segue_adiante(string mes)
    {
        Combinar(Detalhe(acoes: Acoes(editar: true)));
        Services.GetRequiredService<NavigationManager>().NavigateTo($"/atividades/{Id}?de=produtores&produtor={ProdutorDeOrigem}&mes={mes}");

        var ficha = Ficha();

        LinksDeAcao(ficha).Should().BeEquivalentTo([$"/atividades/{Id}/editar?de=produtores&produtor={ProdutorDeOrigem}"]);
        ficha.Find("a.aj-voltar").GetAttribute("href").Should().Be($"/produtores/{ProdutorDeOrigem}");
    }

    [Fact]
    public void Vindo_de_produtores_sem_produtor_valido_so_o_de_segue_adiante()
    {
        Combinar(Detalhe(acoes: Acoes(editar: true)));
        Services.GetRequiredService<NavigationManager>().NavigateTo($"/atividades/{Id}?de=produtores&produtor=nao-e-um-id");

        var ficha = Ficha();

        LinksDeAcao(ficha).Should().BeEquivalentTo([$"/atividades/{Id}/editar?de=produtores"]);
    }

    [Fact]
    public void Fora_de_produtores_os_links_de_acao_vao_sem_query()
    {
        Combinar(Detalhe(acoes: Acoes(editar: true, responsaveis: true, aprovar: true)));
        // Um "produtor" solto, sem "de=produtores", não conta como origem.
        Services.GetRequiredService<NavigationManager>().NavigateTo($"/atividades/{Id}?produtor={ProdutorDeOrigem}");

        var ficha = Ficha();

        LinksDeAcao(ficha).Should().BeEquivalentTo([$"/atividades/{Id}/editar"]);
    }

    // ---- Origem "calendario" (#6) ----

    private const string DoCalendario = "?de=calendario&visao=mes&data=2026-12-10";

    [Fact]
    public void Ficha_do_calendario_volta_ao_calendario()
    {
        Combinar(Detalhe(acoes: Acoes(editar: true, responsaveis: true, aprovar: true)));
        Services.GetRequiredService<NavigationManager>().NavigateTo($"/atividades/{Id}{DoCalendario}");

        var ficha = Ficha();

        ficha.FindAll("a.aj-voltar").Should().NotBeEmpty().And.OnlyContain(a =>
            a.GetAttribute("href") == "/atividades/calendario?visao=mes&data=2026-12-10" && a.TextContent.Contains("Calendário"));
        LinksDeAcao(ficha).Should().BeEquivalentTo(
            [$"/atividades/{Id}/editar{DoCalendario}"]);
    }

    [Fact]
    public void Devolver_da_ficha_do_calendario_mantem_a_origem_no_endereco()
    {
        Combinar(Detalhe(acoes: Acoes(editar: true, aprovar: true)));
        Despachante.Responde<DevolverAtividade, Resultado>(Resultado.Ok());
        var navegacao = Services.GetRequiredService<NavigationManager>();
        navegacao.NavigateTo($"/atividades/{Id}{DoCalendario}");
        var ficha = Ficha();

        ficha.Find("#devolver-faixa").Click();
        ficha.Find("dialog textarea").Change("Conferir a cláusula de quitação.");
        ficha.Find("form#formulario-do-motivo").Submit();

        ficha.WaitForAssertion(() => ficha.Find("p.aj-aviso--sucesso").TextContent.Should().Be("Atividade devolvida para correção."));
        navegacao.Uri.Should().EndWith($"/atividades/{Id}{DoCalendario}");
    }

    [Fact]
    public void Excluir_da_ficha_do_calendario()
    {
        Combinar(Detalhe(acoes: Acoes(editar: true, excluir: true)));
        Despachante.Responde<ExcluirAtividade, Resultado>(Resultado.Ok());
        Services.GetRequiredService<NavigationManager>().NavigateTo($"/atividades/{Id}{DoCalendario}");
        var ficha = Ficha();

        Clicar(ficha, NaFaixa, "Excluir");
        Clicar(ficha, NaConfirmacao, "Confirmar exclusão");

        ficha.WaitForAssertion(() => Services.GetRequiredService<NavigationManager>().Uri
            .Should().EndWith("/atividades/calendario?visao=mes&data=2026-12-10"));
        Services.GetRequiredService<Recados>().Retirar()!.Texto.Should().Be("Atividade excluída.");
    }

    [Fact]
    public void Ficha_sem_origem_volta_a_lista_mesmo_com_visao_e_data_soltas()
    {
        Combinar(Detalhe(acoes: Acoes(editar: true)));
        Services.GetRequiredService<NavigationManager>().NavigateTo($"/atividades/{Id}?visao=mes&data=2026-12-10");

        var ficha = Ficha();

        ficha.FindAll("a.aj-voltar").Should().OnlyContain(a => a.GetAttribute("href") == "/atividades");
        LinksDeAcao(ficha).Should().BeEquivalentTo([$"/atividades/{Id}/editar"]);
    }

    [Theory]
    [InlineData("Concluir minha parte", "#concluir-minha-parte-faixa, #concluir-minha-parte-barra")]
    [InlineData("Aprovar", "#aprovar-faixa, #aprovar-barra")]
    [InlineData("Excluir", "#excluir-atividade-desktop, #excluir-atividade-tablet, .aj-barra-superior .aj-menu-acoes > [aria-label=\"Mais ações\"]")]
    public void Cancelar_devolve_o_foco_ao_botao_que_abriu_a_confirmacao(string acao, string seletor)
    {
        var acoes = acao switch
        {
            "Concluir minha parte" => Acoes(concluir: true),
            "Aprovar" => Acoes(aprovar: true),
            _ => Acoes(editar: true, excluir: true),
        };
        Combinar(Detalhe(acoes: acoes));
        var ficha = Ficha();
        // Cada id do seletor existe uma vez (a cópia da faixa e a da barra fixa, ou a do desktop e a do tablet).
        foreach (var parte in seletor.Split(", ").Where(p => p.StartsWith('#')))
            ficha.FindAll(parte).Should().ContainSingle(parte);
        Clicar(ficha, NaFaixa, acao);

        Clicar(ficha, NaConfirmacao, "Cancelar");

        ficha.FindAll("[role=alertdialog]").Should().BeEmpty();
        UltimoSeletorFocado().Should().Be(seletor);
    }

    [Fact]
    public void O_mais_acoes_do_mobile_e_o_excluir_do_mobile_que_o_foco_de_volta_procura()
    {
        Combinar(Detalhe(acoes: Acoes(editar: true, excluir: true)));

        var ficha = FichaComBarra();

        ficha.FindAll(".aj-barra-superior .aj-menu-acoes > [aria-label=\"Mais ações\"]").Should().ContainSingle();
        ficha.Find("#excluir-atividade-desktop").TextContent.Should().Be("Excluir");
        ficha.Find("#excluir-atividade-tablet").GetAttribute("aria-label").Should().Be("Excluir atividade");
    }

    [Fact]
    public void Concluir_minha_parte_leva_o_foco_ao_aviso_de_resultado()
    {
        Combinar(Detalhe(StatusAtividade.EmAndamento, Acoes(concluir: true)), ator: AtorDaProducao);
        Despachante.Responde<ConcluirMinhaParte, Resultado>(Resultado.Ok());
        var ficha = Ficha();
        Clicar(ficha, NaFaixa, "Concluir minha parte");

        Clicar(ficha, NaConfirmacao, "Concluir minha parte");

        ficha.WaitForAssertion(() => ficha.Find("p.aj-aviso--sucesso").TextContent.Should().Be("Sua parte foi concluída."));
        var aviso = ficha.Find("p.aj-aviso--sucesso");
        aviso.GetAttribute("tabindex").Should().Be("-1");
        UltimoFocoPedido().Arguments[0].ShouldBeElementReferenceTo(aviso);
    }

    // ---- Suspender, retomar, cancelar e reativar ----

    // Editar, DefinirResponsaveis, TrocarRevisor, ConcluirMinhaParte, AprovarOuDevolver, Reabrir, Excluir,
    // Suspender, Retomar, Cancelar, Reativar.
    private static readonly AcoesDaAtividade DaEmAndamento = new(true, true, true, false, false, false, true, true, false, true, false);
    private static readonly AcoesDaAtividade DaSuspensa = new(true, false, true, false, false, false, true, false, true, true, false);
    private static readonly AcoesDaAtividade DaCancelada = new(false, false, false, false, false, false, true, false, false, false, true);

    // A faixa sem o "Mais ações" do tablet (o que o desktop mostra) e só ele (o que vai para o menu no tablet).
    private static List<string> FaixaDoDesktop<T>(IRenderedComponent<T> tela) where T : IComponent =>
        Textos(tela.FindAll(".aj-painel__botoes--faixa :is(a, button)").Where(e => e.Closest(".aj-so-tablet") is null));

    private static List<string> MenuDaFaixa<T>(IRenderedComponent<T> tela) where T : IComponent =>
        Textos(tela.FindAll(".aj-painel__botoes--faixa .aj-so-tablet .aj-menu-acoes__item"));

    [Fact]
    public void Faixa_com_suspender_e_cancelar_atividade_e_no_tablet_o_mais_acoes()
    {
        var solicitacao = Guid.Parse("0199a3f2-7c1e-7000-8000-0000000000d9");
        Combinar(Detalhe(StatusAtividade.EmAndamento, DaEmAndamento) with { SolicitacaoId = solicitacao });

        var ficha = FichaComBarra();

        FaixaDoDesktop(ficha).Should().Equal("Editar", "Ver solicitação", "Suspender", "Cancelar atividade", "Excluir");
        ficha.Find("#suspender-desktop").ClassName.Should().Be("aj-botao aj-botao--fantasma");
        ficha.Find("#cancelar-atividade-desktop").ClassName.Should().Be("aj-botao aj-botao--fantasma");
        ficha.FindAll(".aj-painel__botoes--faixa .aj-so-tablet button[aria-label='Mais ações']").Should().ContainSingle();
        MenuDaFaixa(ficha).Should().Equal("Suspender", "Cancelar atividade");
        Textos(ficha.FindAll(".aj-barra-superior .aj-menu-acoes__item")).Should().Equal(
            "Editar", "Ver solicitação", "Suspender", "Cancelar atividade", "Excluir");
        ficha.FindAll("a[href$='/suspender'], a[href$='/cancelar']").Should().BeEmpty();
    }

    [Fact]
    public void Suspensa_tem_Retomar()
    {
        Combinar(Detalhe(StatusAtividade.Suspensa, DaSuspensa));
        var suspensa = FichaComBarra();

        FaixaDoDesktop(suspensa).Should().Equal("Retomar", "Editar", "Cancelar atividade", "Excluir");
        MenuDaFaixa(suspensa).Should().Equal("Cancelar atividade");
        suspensa.Find("#retomar-faixa").ClassName.Should().Be("aj-botao aj-botao--secundario");
        suspensa.Find("#retomar-faixa").TagName.Should().Be("BUTTON");
        Textos(suspensa.FindAll(".aj-acoes--fixa a, .aj-acoes--fixa button")).Should().Equal("Retomar");
        suspensa.Find("#retomar-barra").TextContent.Should().Be("Retomar");
        suspensa.Markup.Should().NotContain(">Suspender<");
    }

    [Fact]
    public void Cancelada_tem_Reativar()
    {
        Combinar(Detalhe(StatusAtividade.Cancelada, DaCancelada));
        var cancelada = FichaComBarra();

        FaixaDoDesktop(cancelada).Should().Equal("Reativar", "Excluir");
        cancelada.FindAll(".aj-painel__botoes--faixa .aj-menu-acoes").Should().BeEmpty("sem Suspender nem Cancelar, o tablet não tem o menu");
        cancelada.Find("#reativar-faixa").TextContent.Should().Be("Reativar");
        Textos(cancelada.FindAll(".aj-acoes--fixa a, .aj-acoes--fixa button")).Should().Equal("Reativar");
        cancelada.Markup.Should().NotContain(">Suspender<").And.NotContain(">Retomar<").And.NotContain(">Cancelar atividade<");
    }

    // O caso com mais ações (Feita, Diretoria revisora): no tablet, a faixa fica com Aprovar, Devolver, Editar, o "Mais
    // ações" (Suspender e Cancelar atividade) e o Excluir só com o ícone. O "Trocar revisor" fica no quadro.
    [Fact]
    public void Feita_da_diretoria_revisora_cabe_no_tablet_com_o_mais_acoes()
    {
        Combinar(Detalhe(StatusAtividade.Feita,
            new(true, false, true, false, true, false, true, true, false, true, false)));

        var ficha = FichaComBarra();

        FaixaDoDesktop(ficha).Should().Equal(
            "Aprovar", "Devolver", "Editar", "Suspender", "Cancelar atividade", "Excluir");
        // O que o tablet mostra: os filhos da faixa sem os blocos do desktop; de cada bloco do tablet, o primeiro botão (o
        // do "Mais ações", não os itens dele). Botão só de ícone conta pelo aria-label.
        var tablet = new List<string>();
        foreach (var filho in ficha.Find(".aj-painel__botoes--faixa").Children)
        {
            if (filho.ClassList.Contains("aj-so-desktop")) continue;
            var alvo = filho.ClassList.Contains("aj-so-tablet") ? filho.QuerySelector("button")! : filho;
            tablet.Add(alvo.TextContent.Trim() is { Length: > 0 } texto ? texto : alvo.GetAttribute("aria-label")!);
        }
        tablet.Should().Equal("Aprovar", "Devolver", "Editar", "Mais ações", "Excluir atividade");
    }

    [Fact]
    public void Producao_ve_a_suspensa_sem_acoes()
    {
        Combinar(Detalhe(StatusAtividade.Suspensa, SemAcoes, historico:
        [
            new(null, StatusAtividade.Criada, null, new DateTime(2026, 10, 1, 13, 2, 0, DateTimeKind.Utc), null),
            new(StatusAtividade.Criada, StatusAtividade.EmAndamento, "Marina Couto", new DateTime(2026, 10, 1, 13, 20, 0, DateTimeKind.Utc), null),
            new(StatusAtividade.EmAndamento, StatusAtividade.Suspensa, "Marina Couto", new DateTime(2026, 10, 8, 14, 0, 0, DateTimeKind.Utc),
                "Aguardando documentos do cliente."),
        ]), AtorDaProducao);

        var ficha = FichaComBarra();

        ficha.FindAll(".aj-etiqueta--suspensa").Should().NotBeEmpty();
        ficha.FindAll(".aj-so-desktop .aj-historico__mudanca").Select(e => e.TextContent).Last().Should().Be("Em andamento → Suspensa");
        ficha.FindAll(".aj-so-desktop .aj-historico__motivo").Select(e => e.TextContent).Should().Equal("Aguardando documentos do cliente.");
        ficha.FindAll(".aj-so-desktop .aj-historico__ponto").Last().ClassName
            .Should().Be("aj-historico__ponto aj-historico__ponto--suspensa aj-historico__ponto--atual");
        ficha.Markup.Should().NotContain(">Suspender<").And.NotContain(">Retomar<").And.NotContain(">Cancelar atividade<")
            .And.NotContain(">Reativar<");
    }

    // ---- O quadro de responsáveis na ficha ----

    private static readonly Guid Beatriz = Guid.Parse("0199a3f2-7c1e-7000-8000-0000000000b1");
    private static readonly Guid Otavio = Guid.Parse("0199a3f2-7c1e-7000-8000-0000000000b2");
    private static readonly Guid OutraAtividade = Guid.Parse("0199a3f2-7c1e-7000-8000-0000000000a8");

    private const string PrimeiroControleDosResponsaveis =
        "#formulario-de-responsaveis input:not([disabled]), #formulario-de-responsaveis select:not([disabled]), " +
        "#formulario-de-responsaveis button";

    // A Em andamento da Diretoria com tudo o que a faixa pode ter ao mesmo tempo: Concluir minha parte, Editar, Suspender,
    // Cancelar atividade e Excluir; a edição dos responsáveis fica no quadro.
    private static readonly AcoesDaAtividade TudoNaEmAndamento = new(true, true, true, true, false, false, true, true, false, true, false);

    /// <summary>A lista de usuários da edição e as respostas da gravação.</summary>
    private void CombinarEdicao()
    {
        UsuarioResumo Usuario(Guid id, string nome, TipoPerfil tipo) =>
            new(id, nome, $"{id:N}@x.com", Guid.Empty, tipo == TipoPerfil.Diretoria ? "Diretoria" : "Produção", tipo, null, true, null);
        Despachante
            .Responde<ListarUsuarios, Resultado<IReadOnlyList<UsuarioResumo>>>(Resultado<IReadOnlyList<UsuarioResumo>>.Ok(
            [
                Usuario(AtorDaDiretoria.Id, AtorDaDiretoria.Nome, TipoPerfil.Diretoria),
                Usuario(Beatriz, "Beatriz Lins", TipoPerfil.Producao),
                Usuario(Otavio, "Otávio Brandão", TipoPerfil.Producao),
            ]))
            .Responde<DefinirResponsaveisDaAtividade, Resultado>(Resultado.Ok());
    }

    private static void AbrirResponsaveis<T>(IRenderedComponent<T> ficha) where T : IComponent
    {
        ficha.Find("#alterar-responsaveis, #escolher-responsaveis").Click();
        ficha.WaitForAssertion(() => ficha.FindAll("#formulario-de-responsaveis").Should().ContainSingle());
    }

    [Fact]
    public void Quadro_de_responsaveis_aparece_uma_vez_so()
    {
        Combinar(Detalhe(acoes: Acoes(editar: true, trocarRevisor: true)));

        var ficha = Ficha();

        ficha.FindComponents<ResponsaveisDaAtividade>().Should().ContainSingle();
        ficha.FindAll(".aj-painel--responsaveis").Should().ContainSingle();
        // No tablet e no mobile, ele fica na aba Detalhes, depois da grade de Descrição e Dados.
        ficha.Markup.Should().MatchRegex(
            "(?s)<div class=\"aj-aba-painel\" id=\"detalhes-da-atividade\">\\s*<div class=\"aj-tablet-mobile\">\\s*<div class=\"aj-grade\">.*?</div>\\s*</div>\\s*" +
            "<section class=\"aj-painel aj-painel--ficha aj-painel--responsaveis\" aria-labelledby=\"titulo-dos-responsaveis\">");
    }

    [Fact]
    public void Faixa_e_mais_acoes_nao_tem_responsaveis_nem_trocar_revisor()
    {
        Combinar(Detalhe(acoes: Acoes(editar: true, responsaveis: true, trocarRevisor: true)));

        var ficha = FichaComBarra();

        Textos(ficha.FindAll(".aj-painel__botoes--faixa a, .aj-painel__botoes--faixa button")).Should().Equal("Editar");
        Textos(ficha.FindAll(".aj-barra-superior .aj-menu-acoes__item")).Should().Equal("Editar");
        ficha.FindAll($"a[href*='/responsaveis']").Should().BeEmpty();
        ficha.Find("#alterar-responsaveis").TextContent.Should().Be("Alterar");
    }

    [Fact]
    public void So_responsaveis_e_trocar_revisor_nao_fazem_a_faixa_aparecer()
    {
        Combinar(Detalhe(acoes: Acoes(responsaveis: true, trocarRevisor: true)));

        var ficha = FichaComBarra();

        ficha.FindAll(".aj-painel__botoes--faixa").Should().BeEmpty();
        ficha.FindAll(".aj-barra-superior button[aria-label='Mais ações']").Should().BeEmpty();
        ficha.Find("#alterar-responsaveis").TextContent.Should().Be("Alterar");
    }

    [Fact]
    public void Com_a_edicao_aberta_as_acoes_ficam_travadas()
    {
        Combinar(Detalhe(StatusAtividade.EmAndamento, TudoNaEmAndamento));
        CombinarEdicao();
        var ficha = FichaComBarra();

        AbrirResponsaveis(ficha);

        ficha.FindAll(".aj-painel__botoes--faixa button").Should().NotBeEmpty().And.OnlyContain(b => b.HasAttribute("disabled"));
        ficha.FindAll(".aj-acoes--fixa button").Should().NotBeEmpty().And.OnlyContain(b => b.HasAttribute("disabled"));
        var editar = ficha.FindAll(".aj-painel__botoes--faixa a").Single(a => a.TextContent == "Editar");
        editar.HasAttribute("href").Should().BeFalse();
        editar.GetAttribute("aria-disabled").Should().Be("true");
        ficha.Find(".aj-barra-superior button[aria-label='Mais ações']").HasAttribute("disabled").Should().BeTrue();

        ficha.FindAll("#formulario-de-responsaveis button").Single(b => b.TextContent == "Cancelar").Click();

        ficha.FindAll(".aj-painel__botoes--faixa button").Should().OnlyContain(b => !b.HasAttribute("disabled"));
        ficha.FindAll(".aj-acoes--fixa button").Should().OnlyContain(b => !b.HasAttribute("disabled"));
        editar = ficha.FindAll(".aj-painel__botoes--faixa a").Single(a => a.TextContent == "Editar");
        editar.GetAttribute("href").Should().Be($"/atividades/{Id}/editar");
        editar.HasAttribute("aria-disabled").Should().BeFalse();
        ficha.Find(".aj-barra-superior button[aria-label='Mais ações']").HasAttribute("disabled").Should().BeFalse();
    }

    [Theory]
    [InlineData("devolver")]
    [InlineData("reabrir")]
    public void Com_a_edicao_de_responsaveis_aberta_devolver_e_reabrir_ficam_travados(string acao)
    {
        Combinar(acao == "devolver"
            ? Detalhe(acoes: Acoes(editar: true, responsaveis: true, aprovar: true))
            : Detalhe(StatusAtividade.Concluida, Acoes(editar: true, responsaveis: true, reabrir: true)));
        CombinarEdicao();
        var ficha = Ficha();
        AbrirResponsaveis(ficha);
        var leituras = Despachante.Recebidas.OfType<ObterAtividade>().Count();

        var botoes = ficha.FindAll($"#{acao}-faixa, #{acao}-barra");
        botoes.Should().HaveCount(2).And.OnlyContain(b => b.HasAttribute("disabled"));
        ficha.Find($"#{acao}-faixa").Click();

        Despachante.Recebidas.OfType<ObterAtividade>().Should().HaveCount(leituras);
        ficha.FindAll("dialog").Should().BeEmpty();
        ficha.FindAll($"a[href^='/atividades/{Id}/']").Should().BeEmpty();
    }

    [Fact]
    public void Com_a_edicao_aberta_comentarios_continuam_livres()
    {
        Combinar(Detalhe(StatusAtividade.EmAndamento, TudoNaEmAndamento));
        CombinarEdicao();
        var ficha = Ficha();

        AbrirResponsaveis(ficha);

        ficha.FindAll(".aj-painel--comentarios button, .aj-painel--comentarios textarea").Should().NotBeEmpty()
            .And.OnlyContain(c => !c.HasAttribute("disabled"));
        ficha.FindAll(".aj-abas button").Should().OnlyContain(b => !b.HasAttribute("disabled"));
    }

    [Fact]
    public void Com_uma_confirmacao_aberta_o_botao_de_abrir_fica_desabilitado()
    {
        Combinar(Detalhe(StatusAtividade.EmAndamento, TudoNaEmAndamento));
        var ficha = Ficha();

        Clicar(ficha, NaFaixa, "Concluir minha parte");

        ficha.Find("#alterar-responsaveis").HasAttribute("disabled").Should().BeTrue();
        Clicar(ficha, NaConfirmacao, "Cancelar");
        ficha.Find("#alterar-responsaveis").HasAttribute("disabled").Should().BeFalse();
    }

    [Fact]
    public void Abrir_pelo_botao_tira_o_recado()
    {
        Combinar(Detalhe(StatusAtividade.EmAndamento, TudoNaEmAndamento));
        CombinarEdicao();
        Services.GetRequiredService<Recados>().Deixar("Atividade salva.");
        var ficha = Ficha();
        ficha.Find("p.aj-aviso--sucesso").TextContent.Should().Be("Atividade salva.");

        AbrirResponsaveis(ficha);

        ficha.FindAll("p.aj-aviso--sucesso").Should().BeEmpty();
    }

    [Fact]
    public void Salvar_rele_a_ficha_e_avisa_responsaveis_salvos()
    {
        Combinar(Detalhe(StatusAtividade.EmAndamento, TudoNaEmAndamento));
        CombinarEdicao();
        var ficha = Ficha();
        AbrirResponsaveis(ficha);

        ficha.Find("#formulario-de-responsaveis").Submit();

        ficha.WaitForAssertion(() => ficha.Find("p.aj-aviso--sucesso").TextContent.Should().Be("Responsáveis salvos."));
        // A carga, a releitura ao abrir e a releitura depois de gravar.
        Despachante.Recebidas.OfType<ObterAtividade>().Should().HaveCount(3);
        ficha.FindAll("#formulario-de-responsaveis").Should().BeEmpty();
        ficha.FindAll(".aj-painel__botoes--faixa button").Should().OnlyContain(b => !b.HasAttribute("disabled"));
        UltimoFocoPedido().Arguments[0].ShouldBeElementReferenceTo(ficha.Find("p.aj-aviso--sucesso"));
    }

    [Fact]
    public void Gravar_com_a_releitura_que_falha_avisa_que_a_ficha_nao_foi_atualizada()
    {
        var leituras = 0;
        Combinar(Detalhe(StatusAtividade.EmAndamento, TudoNaEmAndamento));
        CombinarEdicao();
        Despachante.Responde<ObterAtividade, Resultado<AtividadeDetalhe>>(_ => ++leituras <= 2
            ? Resultado<AtividadeDetalhe>.Ok(Detalhe(StatusAtividade.EmAndamento, TudoNaEmAndamento))
            : Resultado<AtividadeDetalhe>.Falha(TipoErro.Validacao, "Não foi possível consultar a atividade."));
        var ficha = Ficha();
        AbrirResponsaveis(ficha);

        ficha.Find("#formulario-de-responsaveis").Submit();

        ficha.WaitForAssertion(() => ficha.Find("p.aj-aviso--erro").TextContent
            .Should().Be("Responsáveis salvos, mas não foi possível atualizar a ficha."));
    }

    [Fact]
    public void Relida_sem_a_acao_mostra_o_aviso_de_atencao_e_a_ficha_relida()
    {
        var leituras = 0;
        Combinar(Detalhe(StatusAtividade.EmAndamento, TudoNaEmAndamento));
        CombinarEdicao();
        // Entre a carga e o clique, outra pessoa suspendeu a atividade: só a troca do revisor continua.
        Despachante.Responde<ObterAtividade, Resultado<AtividadeDetalhe>>(_ => Resultado<AtividadeDetalhe>.Ok(++leituras == 1
            ? Detalhe(StatusAtividade.EmAndamento, TudoNaEmAndamento)
            : Detalhe(StatusAtividade.Suspensa, DaSuspensa)));
        var ficha = Ficha();

        ficha.Find("#alterar-responsaveis").Click();

        ficha.WaitForAssertion(() => ficha.Find("p.aj-aviso--atencao").TextContent.Should().Be("Esta atividade não permite mais essa ação."));
        // O aviso se revela (foco e rolagem até ele): com a página rolada até o quadro, ele ficaria fora da vista.
        UltimoFocoPedido().Arguments[0].ShouldBeElementReferenceTo(ficha.Find("p.aj-aviso--atencao"));
        ficha.FindAll("#formulario-de-responsaveis").Should().BeEmpty();
        ficha.Find("#alterar-responsaveis").TextContent.Should().Be("Trocar revisor");
        ficha.FindAll(".aj-etiqueta--suspensa").Should().NotBeEmpty();
        ficha.FindAll(".aj-painel__botoes--faixa button").Should().OnlyContain(b => !b.HasAttribute("disabled"));
    }

    [Fact]
    public void Recado_com_abrir_responsaveis_abre_a_edicao_sem_mover_o_foco()
    {
        Combinar(Detalhe(StatusAtividade.Criada, TudoNaEmAndamento) with { Responsaveis = [], RevisorId = null, RevisorNome = null });
        CombinarEdicao();
        Services.GetRequiredService<Recados>().Deixar("Atividade salva.", abrirResponsaveis: true);

        var ficha = Ficha();

        ficha.WaitForAssertion(() => ficha.FindAll("#formulario-de-responsaveis").Should().ContainSingle());
        ficha.Find("p.aj-aviso--sucesso").TextContent.Should().Be("Atividade salva.");
        SeletoresFocados.Should().NotContain(PrimeiroControleDosResponsaveis);
        ficha.FindAll(".aj-painel__botoes--faixa button").Should().OnlyContain(b => b.HasAttribute("disabled"));
    }

    [Fact]
    public void Recado_sem_abrir_responsaveis_nao_abre()
    {
        Combinar(Detalhe(StatusAtividade.Criada, TudoNaEmAndamento) with { Responsaveis = [] });
        CombinarEdicao();
        Services.GetRequiredService<Recados>().Deixar("Atividade salva.");

        var ficha = Ficha();

        ficha.FindAll("#formulario-de-responsaveis").Should().BeEmpty();
        ficha.Find("#escolher-responsaveis").TextContent.Should().Be("Escolher responsáveis");
    }

    [Fact]
    public void Primeira_carga_que_falha_abre_depois_do_tentar_de_novo()
    {
        var leituras = 0;
        Combinar();
        CombinarEdicao();
        Despachante.Responde<ObterAtividade, Resultado<AtividadeDetalhe>>(_ => ++leituras == 1
            ? Resultado<AtividadeDetalhe>.Falha(TipoErro.Validacao, "Não foi possível consultar a atividade.")
            : Resultado<AtividadeDetalhe>.Ok(Detalhe(StatusAtividade.Criada, TudoNaEmAndamento) with { Responsaveis = [] }));
        Services.GetRequiredService<Recados>().Deixar("Atividade salva.", abrirResponsaveis: true);
        var ficha = Ficha();
        ficha.FindAll("#formulario-de-responsaveis").Should().BeEmpty();

        Clicar(ficha, "button", "Tentar de novo");

        ficha.WaitForAssertion(() => ficha.FindAll("#formulario-de-responsaveis").Should().ContainSingle());
    }

    [Fact]
    public void Pedido_de_abrir_nao_passa_para_outra_atividade()
    {
        Combinar();
        CombinarEdicao();
        Despachante.Responde<ObterAtividade, Resultado<AtividadeDetalhe>>(r => r.Id == Id
            ? Resultado<AtividadeDetalhe>.Falha(TipoErro.Validacao, "Não foi possível consultar a atividade.")
            : Resultado<AtividadeDetalhe>.Ok(Detalhe(StatusAtividade.Criada, TudoNaEmAndamento) with { Id = OutraAtividade, Responsaveis = [] }));
        Services.GetRequiredService<Recados>().Deixar("Atividade salva.", abrirResponsaveis: true);
        var ficha = Ficha();

        ficha.Render(p => p.Add(f => f.Id, OutraAtividade));

        ficha.WaitForAssertion(() => ficha.FindAll("#escolher-responsaveis").Should().ContainSingle());
        ficha.FindAll("#formulario-de-responsaveis").Should().BeEmpty();
    }

    [Fact]
    public void Atividade_sumida_ao_gravar_tira_o_quadro_da_ficha()
    {
        var leituras = 0;
        Combinar(Detalhe(StatusAtividade.EmAndamento, TudoNaEmAndamento));
        CombinarEdicao();
        // A releitura ao gravar não acha mais a atividade: a ficha vai ao "não encontrada" e a edição fecha com ela.
        Despachante
            .Responde<ObterAtividade, Resultado<AtividadeDetalhe>>(_ => ++leituras <= 2
                ? Resultado<AtividadeDetalhe>.Ok(Detalhe(StatusAtividade.EmAndamento, TudoNaEmAndamento))
                : Resultado<AtividadeDetalhe>.Falha(TipoErro.NaoEncontrado, "Atividade não encontrada."))
            .Responde<DefinirResponsaveisDaAtividade, Resultado>(Resultado.Falha(TipoErro.NaoEncontrado, "Atividade não encontrada."));
        var ficha = Ficha();
        AbrirResponsaveis(ficha);

        ficha.Find("#formulario-de-responsaveis").Submit();

        ficha.WaitForAssertion(() => ficha.Markup.Should().Contain("Atividade não encontrada."));
        ficha.FindComponents<ResponsaveisDaAtividade>().Should().BeEmpty();
    }

    // ---- Marca Urgente (#12) ----

    // A etiqueta segue MostraUrgente (a marca ligada e a atividade não encerrada), para quem vê a ficha.
    [Theory]
    [InlineData(true, true, 2)]
    [InlineData(true, false, 0)]
    [InlineData(false, false, 0)]
    public void Ficha_mostra_Urgente_so_com_MostraUrgente(bool urgente, bool mostra, int etiquetas)
    {
        foreach (var ator in new[] { AtorDaDiretoria, AtorDaProducao })
        {
            Combinar(Detalhe() with { Urgente = urgente, MostraUrgente = mostra }, ator);
            var ficha = Ficha();

            // Uma no cabeçalho do desktop e do tablet, outra no do mobile, depois da situação.
            ficha.FindAll(".aj-titulo-da-ficha__situacao .aj-etiqueta--urgente").Should().HaveCount(etiquetas, ator.Nome);
            if (etiquetas > 0)
                ficha.Find(".aj-titulo-da-ficha__situacao").TextContent.Should().StartWith("FeitaUrgente");
        }
    }

    // ---- Devolver e reabrir em diálogo (#15) ----

    private static readonly Guid Helena = Guid.Parse("0199a3f2-7c1e-7000-8000-0000000000b3");

    private static readonly AcoesDaAtividade DaFeitaParaDevolver = Acoes(editar: true, responsaveis: true, aprovar: true);

    /// <summary>A ficha com a atividade de cada leitura: a primeira, a releitura ao abrir, e as de depois.</summary>
    private IRenderedComponent<ComBarraSuperior<AtividadeFicha>> FichaQueRele(params Resultado<AtividadeDetalhe>[] leituras)
    {
        var lidas = 0;
        Combinar();
        Despachante
            .Responde<ObterAtividade, Resultado<AtividadeDetalhe>>(_ => leituras[Math.Min(lidas++, leituras.Length - 1)])
            .Responde<DevolverAtividade, Resultado>(Resultado.Ok())
            .Responde<ReabrirAtividade, Resultado>(Resultado.Ok());
        return FichaComBarra();
    }

    private static Resultado<AtividadeDetalhe> Lida(AtividadeDetalhe detalhe) => Resultado<AtividadeDetalhe>.Ok(detalhe);

    private static Resultado<AtividadeDetalhe> Feita() => Lida(Detalhe(acoes: DaFeitaParaDevolver));

    private int Leituras => Despachante.Recebidas.OfType<ObterAtividade>().Count();

    private static bool DialogoAberto<T>(IRenderedComponent<T> ficha) where T : IComponent => ficha.FindAll("dialog").Count > 0;

    private static void EnviarMotivo<T>(IRenderedComponent<T> ficha, string motivo) where T : IComponent
    {
        ficha.Find("dialog textarea").Change(motivo);
        ficha.Find("form#formulario-do-motivo").Submit();
    }

    [Fact]
    public void Devolver_e_reabrir_sao_botoes_por_visao_sem_aria_haspopup()
    {
        Combinar(Detalhe(acoes: DaFeitaParaDevolver));
        var feita = Ficha();
        var devolver = feita.FindAll("#devolver-faixa, #devolver-barra");
        devolver.Should().HaveCount(2).And.OnlyContain(b => b.TagName == "BUTTON" && b.GetAttribute("type") == "button"
            && b.ClassName == "aj-botao aj-botao--secundario aj-botao--com-icone" && b.TextContent == "Devolver"
            && !b.HasAttribute("aria-haspopup") && !b.HasAttribute("disabled"));
        feita.FindAll("a[href$='/devolver'], a[href$='/reabrir']").Should().BeEmpty();

        Combinar(Detalhe(StatusAtividade.Concluida, Acoes(editar: true, reabrir: true)));
        var concluida = Ficha();
        concluida.FindAll("#reabrir-faixa, #reabrir-barra").Should().HaveCount(2).And.OnlyContain(b => b.TagName == "BUTTON"
            && b.ClassName == "aj-botao aj-botao--secundario" && b.TextContent == "Reabrir" && !b.HasAttribute("aria-haspopup"));
        concluida.FindAll("a[href$='/devolver'], a[href$='/reabrir']").Should().BeEmpty();
    }

    [Fact]
    public void Abrir_devolver_rele_a_atividade_e_abre_o_dialogo()
    {
        var ficha = FichaQueRele(Feita());
        Leituras.Should().Be(1);
        DialogoAberto(ficha).Should().BeFalse();

        ficha.Find("#devolver-faixa").Click();

        ficha.WaitForAssertion(() => ficha.Find("dialog#devolver").Should().NotBeNull());
        Leituras.Should().Be(2);
        ficha.Find("#devolver-titulo").TextContent.Should().Be("Devolver para correção");
    }

    [Fact]
    public void Abrir_reabrir_pela_barra_rele_e_abre_o_dialogo_de_reabrir()
    {
        var ficha = FichaQueRele(Lida(Detalhe(StatusAtividade.Concluida, Acoes(editar: true, reabrir: true))));

        ficha.Find("#reabrir-barra").Click();

        ficha.WaitForAssertion(() => ficha.Find("#reabrir-titulo").TextContent.Should().Be("Reabrir atividade"));
        Leituras.Should().Be(2);
    }

    [Fact]
    public void Abrir_relida_mostra_marcado_o_responsavel_acrescentado_depois()
    {
        var relida = Detalhe(acoes: DaFeitaParaDevolver) with
        {
            Responsaveis =
            [
                .. Detalhe().Responsaveis,
                new ResponsavelDetalhe(Helena, "Helena Prado", false, null, null),
            ],
        };
        var ficha = FichaQueRele(Feita(), Lida(relida));

        ficha.Find("#devolver-faixa").Click();

        ficha.WaitForAssertion(() => ficha.FindAll("dialog fieldset.aj-conjunto label.aj-opcao").Select(l => l.TextContent)
            .Should().Equal("Beatriz Lins", "Otávio Brandão", "Helena Prado"));
        ficha.FindAll("dialog fieldset.aj-conjunto input").Should().OnlyContain(c => c.HasAttribute("checked"));
    }

    [Fact]
    public void Dois_cliques_fazem_uma_releitura_so()
    {
        var ficha = FichaQueRele(Feita());
        var releitura = new TaskCompletionSource<Resultado<AtividadeDetalhe>>();
        Despachante.RespondeDepois<ObterAtividade, Resultado<AtividadeDetalhe>>(releitura.Task);

        ficha.Find("#devolver-faixa").Click();
        ficha.Find("#devolver-faixa").HasAttribute("disabled").Should().BeTrue("enquanto relê, a ficha fica travada");
        ficha.Find("#devolver-faixa").Click();

        Leituras.Should().Be(2);
        ficha.InvokeAsync(() => releitura.SetResult(Feita()));
        ficha.WaitForAssertion(() => DialogoAberto(ficha).Should().BeTrue());
        Leituras.Should().Be(2);
    }

    [Fact]
    public void Abrir_fecha_a_confirmacao_aberta_e_tira_o_recado()
    {
        Services.GetRequiredService<Recados>().Deixar("Atividade salva.");
        var ficha = FichaQueRele(Feita());
        ficha.Markup.Should().Contain("Atividade salva.");
        Clicar(ficha, NaFaixa, "Aprovar");
        ficha.FindAll("[role=alertdialog]").Should().ContainSingle();

        ficha.Find("#devolver-faixa").Click();

        ficha.WaitForAssertion(() => DialogoAberto(ficha).Should().BeTrue());
        ficha.FindAll("[role=alertdialog]").Should().BeEmpty();
        ficha.Markup.Should().NotContain("Atividade salva.");
    }

    [Fact]
    public void Releitura_que_tira_a_permissao_avisa_e_nao_abre()
    {
        var ficha = FichaQueRele(Feita(), Lida(Detalhe(StatusAtividade.ParaCorrecao, Acoes(editar: true, responsaveis: true))));

        ficha.Find("#devolver-faixa").Click();

        ficha.WaitForAssertion(() => ficha.Find("p.aj-aviso--atencao").TextContent.Should().Be("Esta atividade não permite mais essa ação."));
        DialogoAberto(ficha).Should().BeFalse();
        ficha.FindAll("#devolver-faixa, #devolver-barra").Should().BeEmpty();
        UltimoFocoPedido().Arguments[0].ShouldBeElementReferenceTo(ficha.Find("p.aj-aviso--atencao"));
    }

    [Fact]
    public void Releitura_que_falha_mostra_o_erro_com_tentar_de_novo_e_nao_abre()
    {
        var ficha = FichaQueRele(Feita(), Resultado<AtividadeDetalhe>.Falha(TipoErro.Validacao, "Falha de teste."));

        ficha.Find("#devolver-faixa").Click();

        ficha.WaitForAssertion(() => ficha.Markup.Should().Contain("Falha de teste."));
        ficha.FindAll("button").Should().Contain(b => b.TextContent == "Tentar de novo");
        DialogoAberto(ficha).Should().BeFalse();
    }

    [Fact]
    public void Releitura_nao_encontrada_mostra_nao_encontrada()
    {
        var ficha = FichaQueRele(Feita(), Resultado<AtividadeDetalhe>.Falha(TipoErro.NaoEncontrado, "Atividade não encontrada."));

        ficha.Find("#devolver-faixa").Click();

        ficha.WaitForAssertion(() => ficha.Markup.Should().Contain("Atividade não encontrada."));
        DialogoAberto(ficha).Should().BeFalse();
    }

    [Fact]
    public void Releitura_com_acesso_negado_encerra()
    {
        var ficha = FichaQueRele(Feita(), Resultado<AtividadeDetalhe>.Falha(TipoErro.AcessoNegado, "Acesso negado."));

        ficha.Find("#devolver-faixa").Click();

        ficha.WaitForAssertion(() => ficha.Markup.Should().Contain("Seu acesso foi encerrado. Entre novamente."));
        DialogoAberto(ficha).Should().BeFalse();
    }

    [Fact]
    public void Com_o_dialogo_de_motivo_aberto_o_quadro_de_responsaveis_fica_bloqueado()
    {
        var ficha = FichaQueRele(Feita());
        ficha.Find("#alterar-responsaveis").HasAttribute("disabled").Should().BeFalse();

        ficha.Find("#devolver-faixa").Click();

        ficha.WaitForAssertion(() => DialogoAberto(ficha).Should().BeTrue());
        ficha.Find("#alterar-responsaveis").HasAttribute("disabled").Should().BeTrue();
    }

    [Fact]
    public void Devolver_com_sucesso_fecha_rele_e_avisa()
    {
        var ficha = FichaQueRele(Feita(), Feita(), Lida(Detalhe(StatusAtividade.ParaCorrecao, Acoes(editar: true))));
        var endereco = Services.GetRequiredService<NavigationManager>().Uri;
        ficha.Find("#devolver-faixa").Click();
        ficha.WaitForAssertion(() => DialogoAberto(ficha).Should().BeTrue());

        EnviarMotivo(ficha, "Conferir a cláusula de quitação.");

        ficha.WaitForAssertion(() => ficha.Find("p.aj-aviso--sucesso").TextContent.Should().Be("Atividade devolvida para correção."));
        DialogoAberto(ficha).Should().BeFalse();
        Leituras.Should().Be(3);
        UltimoFocoPedido().Arguments[0].ShouldBeElementReferenceTo(ficha.Find("p.aj-aviso--sucesso"));
        Services.GetRequiredService<NavigationManager>().Uri.Should().Be(endereco);
        Despachante.Recebidas.OfType<DevolverAtividade>().Should().ContainSingle()
            .Which.Responsaveis.Should().Equal(Beatriz, Otavio);
    }

    [Fact]
    public void Sucesso_com_releitura_que_falha_avisa_que_nao_atualizou()
    {
        var ficha = FichaQueRele(Feita(), Feita(), Resultado<AtividadeDetalhe>.Falha(TipoErro.Validacao, "Falha de teste."));
        ficha.Find("#devolver-faixa").Click();
        ficha.WaitForAssertion(() => DialogoAberto(ficha).Should().BeTrue());

        EnviarMotivo(ficha, "Conferir a cláusula de quitação.");

        ficha.WaitForAssertion(() => ficha.Find("p.aj-aviso--erro").TextContent
            .Should().Be("Atividade devolvida para correção, mas não foi possível atualizar a ficha."));
        DialogoAberto(ficha).Should().BeFalse();
    }

    [Theory]
    [InlineData("devolver", "Voltar")]
    [InlineData("devolver", "Esc")]
    [InlineData("devolver", "Voltar do aparelho")]
    [InlineData("reabrir", "Fechar")]
    public void Fechar_sem_recusa_devolve_o_foco_e_nao_rele(string acao, string como)
    {
        var ficha = acao == "devolver"
            ? FichaQueRele(Feita())
            : FichaQueRele(Lida(Detalhe(StatusAtividade.Concluida, Acoes(editar: true, reabrir: true))));
        ficha.Find($"#{acao}-faixa").Click();
        ficha.WaitForAssertion(() => DialogoAberto(ficha).Should().BeTrue());

        switch (como)
        {
            case "Voltar":
                ficha.FindAll("dialog .aj-dialogo__rodape button").Single(b => b.TextContent == "Voltar").Click();
                break;
            case "Fechar":
                ficha.Find("dialog button[aria-label='Fechar']").Click();
                break;
            case "Esc":
                ficha.InvokeAsync(() => ficha.FindComponent<MotivoComResponsaveis>().FindComponent<Dialogo>().Instance.PedirParaFecharAsync());
                break;
            default:
                ficha.InvokeAsync(() => ficha.FindComponent<MotivoComResponsaveis>().FindComponent<Dialogo>().Instance.VoltouPeloHistoricoAsync());
                break;
        }

        ficha.WaitForAssertion(() => DialogoAberto(ficha).Should().BeFalse());
        Leituras.Should().Be(2, "fechar sem recusa não relê de novo");
        ficha.WaitForAssertion(() => UltimoSeletorFocado().Should().Be($"#{acao}-faixa, #{acao}-barra"));
        Despachante.Recebidas.OfType<DevolverAtividade>().Should().BeEmpty();
        Despachante.Recebidas.OfType<ReabrirAtividade>().Should().BeEmpty();
    }

    [Fact]
    public void Fechar_depois_de_recusa_rele_a_ficha()
    {
        var ficha = FichaQueRele(Feita());
        Despachante.Responde<DevolverAtividade, Resultado>(Resultado.Falha(TipoErro.Validacao, "Não deu."));
        ficha.Find("#devolver-faixa").Click();
        ficha.WaitForAssertion(() => DialogoAberto(ficha).Should().BeTrue());
        EnviarMotivo(ficha, "Conferir a cláusula de quitação.");
        ficha.WaitForAssertion(() => ficha.Find("dialog p.aj-aviso--erro").TextContent.Should().Contain("Não deu."));
        Leituras.Should().Be(2);

        ficha.FindAll("dialog .aj-dialogo__rodape button").Single(b => b.TextContent == "Voltar").Click();

        ficha.WaitForAssertion(() => Leituras.Should().Be(3));
        DialogoAberto(ficha).Should().BeFalse();
        ficha.WaitForAssertion(() => UltimoSeletorFocado().Should().Be("#devolver-faixa, #devolver-barra"));
    }

    [Fact]
    public void Acesso_negado_no_envio_encerra_e_fecha_o_dialogo()
    {
        var ficha = FichaQueRele(Feita());
        Despachante.Responde<DevolverAtividade, Resultado>(Resultado.Falha(TipoErro.AcessoNegado, "Acesso negado."));
        ficha.Find("#devolver-faixa").Click();
        ficha.WaitForAssertion(() => DialogoAberto(ficha).Should().BeTrue());

        EnviarMotivo(ficha, "Conferir a cláusula de quitação.");

        ficha.WaitForAssertion(() => ficha.Markup.Should().Contain("Seu acesso foi encerrado. Entre novamente."));
        DialogoAberto(ficha).Should().BeFalse();
    }

    [Fact]
    public void Trocar_de_atividade_fecha_o_dialogo()
    {
        Combinar();
        Despachante.Responde<ObterAtividade, Resultado<AtividadeDetalhe>>(r =>
            Lida(Detalhe(acoes: DaFeitaParaDevolver) with { Id = r.Id }));
        var ficha = Ficha();
        ficha.Find("#devolver-faixa").Click();
        ficha.WaitForAssertion(() => DialogoAberto(ficha).Should().BeTrue());
        var focos = SeletoresFocados.Count;

        ficha.Render(p => p.Add(f => f.Id, OutraAtividade));

        ficha.WaitForAssertion(() => ficha.Find("#devolver-faixa").Should().NotBeNull());
        DialogoAberto(ficha).Should().BeFalse();
        SeletoresFocados.Skip(focos).Should().NotContain(s => s.Contains("#devolver-faixa"));
    }
}
