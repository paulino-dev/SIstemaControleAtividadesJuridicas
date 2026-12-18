using System.Text.RegularExpressions;
using AngleSharp.Dom;
using AtividadesJuridicas.Application.Atividades;
using AtividadesJuridicas.Application.Comum;
using AtividadesJuridicas.Application.Identidade;
using AtividadesJuridicas.Web.Components.Inicio;
using Bunit;

namespace AtividadesJuridicas.IntegrationTests;

/// <summary>O bloco "Resumo das atividades" da tela inicial (#12), com o despachante falso.</summary>
public class QuadrosDeAtividadesInterativosTests : TelaInterativa
{
    private static readonly QuadrosDoInicio DaDiretoria = new(3, 12, 2, 1, 4, 13);
    private static readonly QuadrosDoInicio DoEscritorio = new(3, 40, 5, 6, 9, 44);
    private static readonly QuadrosDoInicio DaProducao = new(null, 7, 0, 0, 0, 8);

    private const string Troca = "[role=group][aria-label='Quais atividades contar']";

    private int _perdasDeAcesso;

    // Responde conforme o modo: "Minhas" com os números da diretora, "Escritório" com os do escritório.
    private void Responder(QuadrosDoInicio minhas, QuadrosDoInicio? escritorio = null) =>
        Despachante.Responde<ObterQuadrosDoInicio, Resultado<QuadrosDoInicio>>(c =>
            Resultado<QuadrosDoInicio>.Ok(c.SomenteMinhas ? minhas : escritorio ?? minhas));

    private IRenderedComponent<QuadrosDeAtividades> Bloco(UsuarioAutenticado ator) =>
        Desenhar<QuadrosDeAtividades>(p => p
            .Add(b => b.Ator, ator)
            .Add(b => b.AoPerderAcesso, () => _perdasDeAcesso++));

    private List<ObterQuadrosDoInicio> Consultas => [.. Despachante.Recebidas.OfType<ObterQuadrosDoInicio>()];

    private static string Texto(IElement elemento) => Regex.Replace(elemento.TextContent, "\\s+", " ").Trim();

    // O texto do link como o desktop o mostra: sem o nome curto do mobile.
    private static string NomeAcessivel(IElement link)
    {
        var copia = (IElement)link.Clone();
        foreach (var curto in copia.QuerySelectorAll(".aj-so-mobile").ToList()) curto.Remove();
        return Texto(copia);
    }

    private static List<(string Nome, string Href)> Quadros(IRenderedComponent<QuadrosDeAtividades> bloco) =>
        [.. bloco.FindAll("ul.aj-quadros > li > a.aj-quadro").Select(a => (NomeAcessivel(a), a.GetAttribute("href")!))];

    private static IElement Botao(IRenderedComponent<QuadrosDeAtividades> bloco, string rotulo) =>
        bloco.Find(Troca).QuerySelectorAll("button").Single(b => b.TextContent == rotulo);

    private static string Status(IRenderedComponent<QuadrosDeAtividades> bloco) => bloco.Find("[role=status]").TextContent;

    [Fact]
    public void Diretoria_ve_seis_quadros_na_ordem_com_links_de_Minhas()
    {
        Responder(DaDiretoria);

        var bloco = Bloco(AtorDaDiretoria);

        Consultas.Should().ContainSingle().Which.SomenteMinhas.Should().BeTrue();
        Quadros(bloco).Should().Equal(
            ("Solicitações pendentes de distribuição 3", "/solicitacoes"),
            ("Atividades em aberto 12", "/atividades?situacao=em-aberto&minhas=sim"),
            ("Atividades em aberto — urgentes 2", "/atividades?situacao=em-aberto&urgentes=sim&minhas=sim"),
            ("Atividades com prazo hoje 1", "/atividades?prazo=hoje&minhas=sim"),
            ("Atividades atrasadas 4", "/atividades?prazo=atrasadas&minhas=sim"),
            ("Atividades pendentes de conclusão Inclui as suspensas. 13", "/atividades?situacao=pendentes-de-conclusao&minhas=sim"));
        Status(bloco).Should().BeEmpty("a primeira carga não anuncia");
    }

    [Fact]
    public void Troca_para_Escritorio_consulta_com_SomenteMinhas_falso_e_tira_minhas_dos_links()
    {
        Responder(DaDiretoria, DoEscritorio);
        var bloco = Bloco(AtorDaDiretoria);

        Botao(bloco, "Escritório").Click();

        Consultas.Select(c => c.SomenteMinhas).Should().Equal(true, false);
        Quadros(bloco).Should().Equal(
            ("Solicitações pendentes de distribuição 3", "/solicitacoes"),
            ("Atividades em aberto 40", "/atividades?situacao=em-aberto"),
            ("Atividades em aberto — urgentes 5", "/atividades?situacao=em-aberto&urgentes=sim"),
            ("Atividades com prazo hoje 6", "/atividades?prazo=hoje"),
            ("Atividades atrasadas 9", "/atividades?prazo=atrasadas"),
            ("Atividades pendentes de conclusão Inclui as suspensas. 44", "/atividades?situacao=pendentes-de-conclusao"));
        Status(bloco).Should().Be("Mostrando as atividades do escritório.");

        Botao(bloco, "Minhas").Click();

        Consultas.Select(c => c.SomenteMinhas).Should().Equal(true, false, true);
        Status(bloco).Should().Be("Mostrando as suas atividades.");
        Quadros(bloco)[1].Should().Be(("Atividades em aberto 12", "/atividades?situacao=em-aberto&minhas=sim"));
    }

    [Fact]
    public void Troca_tem_grupo_rotulado_e_aria_pressed_e_o_modo_pressionado_nao_consulta()
    {
        Responder(DaDiretoria, DoEscritorio);
        var bloco = Bloco(AtorDaDiretoria);

        bloco.Find(Troca).ClassList.Should().Contain("aj-segmentado");
        Botao(bloco, "Minhas").GetAttribute("aria-pressed").Should().Be("true");
        Botao(bloco, "Escritório").GetAttribute("aria-pressed").Should().Be("false");

        Botao(bloco, "Minhas").Click();

        Consultas.Should().ContainSingle();
        Botao(bloco, "Escritório").Click();
        Botao(bloco, "Minhas").GetAttribute("aria-pressed").Should().Be("false");
        Botao(bloco, "Escritório").GetAttribute("aria-pressed").Should().Be("true");
    }

    [Fact]
    public void Durante_a_consulta_aria_disabled_aria_busy_e_numeros_antigos()
    {
        Responder(DaDiretoria);
        var bloco = Bloco(AtorDaDiretoria);
        var resposta = new TaskCompletionSource<Resultado<QuadrosDoInicio>>();
        Despachante.RespondeDepois<ObterQuadrosDoInicio, Resultado<QuadrosDoInicio>>(resposta.Task);

        Botao(bloco, "Escritório").Click();

        bloco.Find("ul.aj-quadros").GetAttribute("aria-busy").Should().Be("true");
        Botao(bloco, "Minhas").GetAttribute("aria-disabled").Should().Be("true");
        Botao(bloco, "Escritório").GetAttribute("aria-disabled").Should().Be("true");
        Botao(bloco, "Minhas").HasAttribute("disabled").Should().BeFalse("o foco não se perde");
        Quadros(bloco)[1].Nome.Should().Be("Atividades em aberto 12");

        // O clique durante a consulta é ignorado.
        Botao(bloco, "Minhas").Click();
        Consultas.Should().HaveCount(2);

        resposta.SetResult(Resultado<QuadrosDoInicio>.Ok(DoEscritorio));

        bloco.WaitForAssertion(() => Quadros(bloco)[1].Nome.Should().Be("Atividades em aberto 40"));
        bloco.Find("ul.aj-quadros").HasAttribute("aria-busy").Should().BeFalse();
        Botao(bloco, "Minhas").HasAttribute("aria-disabled").Should().BeFalse();
    }

    [Fact]
    public void Producao_ve_cinco_quadros_sem_solicitacoes_e_sem_troca()
    {
        Responder(DaProducao);

        var bloco = Bloco(AtorDaProducao);

        Consultas.Should().ContainSingle().Which.SomenteMinhas.Should().BeFalse();
        bloco.FindAll(Troca).Should().BeEmpty();
        Quadros(bloco).Should().Equal(
            ("Atividades em aberto 7", "/atividades?situacao=em-aberto"),
            ("Atividades em aberto — urgentes 0", "/atividades?situacao=em-aberto&urgentes=sim"),
            ("Atividades com prazo hoje 0", "/atividades?prazo=hoje"),
            ("Atividades atrasadas 0", "/atividades?prazo=atrasadas"),
            ("Atividades pendentes de conclusão Inclui as suspensas. 8", "/atividades?situacao=pendentes-de-conclusao"));
    }

    [Theory]
    [InlineData(0, false)]
    [InlineData(1, true)]
    public void Atrasadas_com_alerta_so_acima_de_zero(int atrasadas, bool alerta)
    {
        Responder(DaProducao with { Atrasadas = atrasadas });

        var bloco = Bloco(AtorDaProducao);

        var numeros = bloco.FindAll(".aj-quadro__numero");
        numeros.Select(n => n.TextContent).Should().Equal("7", "0", "0", atrasadas.ToString(), "8");
        numeros.Where(n => n.ClassList.Contains("aj-quadro__numero--alerta")).Should().HaveCount(alerta ? 1 : 0);
        if (alerta) numeros[3].ClassList.Should().Contain("aj-quadro__numero--alerta");
    }

    [Fact]
    public void Pendentes_tem_a_ajuda_e_os_outros_nao()
    {
        Responder(DaDiretoria);

        var bloco = Bloco(AtorDaDiretoria);

        bloco.FindAll(".aj-quadro__ajuda").Should().ContainSingle().Which.TextContent.Should().Be("Inclui as suspensas.");
        bloco.FindAll("a.aj-quadro")[5].QuerySelector(".aj-quadro__ajuda").Should().NotBeNull();
    }

    [Fact]
    public void Nome_curto_no_mobile_e_inteiro_no_desktop_e_tablet()
    {
        Responder(DaDiretoria);

        var bloco = Bloco(AtorDaDiretoria);

        bloco.FindAll(".aj-quadro__nome .aj-desktop-tablet").Select(s => s.TextContent).Should().Equal(
            "Solicitações pendentes de distribuição", "Atividades em aberto", "Atividades em aberto — urgentes",
            "Atividades com prazo hoje", "Atividades atrasadas", "Atividades pendentes de conclusão");
        bloco.FindAll(".aj-quadro__nome .aj-so-mobile").Select(s => s.TextContent).Should().Equal(
            "Solicitações a distribuir", "Em aberto", "Urgentes", "Prazo hoje", "Atrasadas", "Pendentes de conclusão");
        bloco.FindAll("a.aj-quadro").Should().HaveCount(6, "o link é um só por quadro");
    }

    [Fact]
    public void Primeira_carga_mostra_Carregando_no_lugar_da_grade()
    {
        Despachante.RespondeDepois<ObterQuadrosDoInicio, Resultado<QuadrosDoInicio>>(new TaskCompletionSource<Resultado<QuadrosDoInicio>>().Task);

        var bloco = Bloco(AtorDaDiretoria);

        bloco.Find(".aj-subtitulo").TextContent.Should().Be("Carregando…");
        bloco.FindAll("ul.aj-quadros").Should().BeEmpty();
        bloco.Find("h2").TextContent.Should().Be("Resumo das atividades");
    }

    [Fact]
    public void Falha_mostra_o_erro_sem_numeros_e_mantem_titulo_e_troca_que_tenta_de_novo()
    {
        var chamadas = 0;
        Despachante.Responde<ObterQuadrosDoInicio, Resultado<QuadrosDoInicio>>(_ => ++chamadas == 1
            ? Resultado<QuadrosDoInicio>.Falha(TipoErro.Validacao, "O banco não respondeu.")
            : Resultado<QuadrosDoInicio>.Ok(DoEscritorio));

        var bloco = Bloco(AtorDaDiretoria);

        bloco.Find(".aj-aviso--erro").TextContent.Should().Contain("O banco não respondeu.");
        bloco.FindAll(".aj-quadro__numero").Should().BeEmpty();
        bloco.Find("h2").TextContent.Should().Be("Resumo das atividades");
        bloco.FindAll(Troca).Should().ContainSingle();

        Botao(bloco, "Escritório").Click();

        bloco.WaitForAssertion(() => Quadros(bloco)[1].Nome.Should().Be("Atividades em aberto 40"));
        bloco.FindAll(".aj-aviso--erro").Should().BeEmpty();
    }

    [Fact]
    public void Depois_da_falha_o_modo_pressionado_tambem_tenta_de_novo()
    {
        var chamadas = 0;
        Despachante.Responde<ObterQuadrosDoInicio, Resultado<QuadrosDoInicio>>(_ => ++chamadas == 1
            ? Resultado<QuadrosDoInicio>.Falha(TipoErro.Validacao, "O banco não respondeu.")
            : Resultado<QuadrosDoInicio>.Ok(DaDiretoria));
        var bloco = Bloco(AtorDaDiretoria);

        Botao(bloco, "Minhas").Click();

        bloco.WaitForAssertion(() => Quadros(bloco)[1].Nome.Should().Be("Atividades em aberto 12"));
        Consultas.Select(c => c.SomenteMinhas).Should().Equal(true, true);
    }

    [Fact]
    public void Producao_tenta_de_novo_pelo_botao_do_aviso()
    {
        var chamadas = 0;
        Despachante.Responde<ObterQuadrosDoInicio, Resultado<QuadrosDoInicio>>(_ => ++chamadas == 1
            ? Resultado<QuadrosDoInicio>.Falha(TipoErro.Validacao, "O banco não respondeu.")
            : Resultado<QuadrosDoInicio>.Ok(DaProducao));
        var bloco = Bloco(AtorDaProducao);

        var tentar = bloco.Find(".aj-aviso--erro").QuerySelectorAll("button").Single(b => b.TextContent == "Tentar de novo");
        tentar.ClassList.Should().Contain("aj-botao--secundario");
        tentar.Click();

        bloco.WaitForAssertion(() => Quadros(bloco)[0].Nome.Should().Be("Atividades em aberto 7"));
        bloco.FindAll(".aj-aviso--erro").Should().BeEmpty();
        Consultas.Select(c => c.SomenteMinhas).Should().Equal(false, false);
        Status(bloco).Should().BeEmpty("tentar de novo não troca o modo");
    }

    [Fact]
    public void Acesso_negado_chama_AoPerderAcesso()
    {
        Despachante.Responde<ObterQuadrosDoInicio, Resultado<QuadrosDoInicio>>(
            Resultado<QuadrosDoInicio>.Falha(TipoErro.AcessoNegado, "Acesso negado."));

        Bloco(AtorDaProducao);

        _perdasDeAcesso.Should().Be(1);
    }

    [Fact]
    public void Section_rotulada_pelo_h2_e_quadros_em_ul()
    {
        Responder(DaDiretoria);

        var bloco = Bloco(AtorDaDiretoria);

        var secao = bloco.Find("section");
        var titulo = secao.QuerySelector("h2")!;
        secao.GetAttribute("aria-labelledby").Should().Be(titulo.Id);
        titulo.Id.Should().NotBeNullOrEmpty();
        bloco.FindAll("ul.aj-quadros > li").Should().HaveCount(6);
        bloco.Find(".aj-painel__cabecalho").ClassList.Should().Contain("aj-painel__cabecalho--quebra");
    }
}
