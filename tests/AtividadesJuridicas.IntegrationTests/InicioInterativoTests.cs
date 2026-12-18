using AtividadesJuridicas.Application.Agenda;
using AtividadesJuridicas.Application.Atividades;
using AtividadesJuridicas.Application.Comum;
using AtividadesJuridicas.Application.Identidade;
using AtividadesJuridicas.Application.Lembretes;
using AtividadesJuridicas.Web.Components.Pages;
using Bunit;

namespace AtividadesJuridicas.IntegrationTests;

/// <summary>A tela inicial da equipe com os blocos: o erro de um bloco não derruba a tela, e o acesso negado a encerra.</summary>
public class InicioInterativoTests : TelaInterativa
{
    private static readonly ResumoDaSemana Resumo = new(new DateOnly(2026, 12, 14), new DateOnly(2026, 12, 16), 3, 1, null);

    private const string AvisoDoBloco = "Não foi possível carregar as audiências e reuniões da semana.";

    private static readonly QuadrosDoInicio Quadros = new(null, 4, 1, 0, 2, 5);

    // Os quadros de atividades (#12) e as notificações (#11, sem lembretes) respondem; cada teste combina o resto.
    private IRenderedComponent<Home> Inicio()
    {
        if (!_quadrosCombinados)
            Despachante.Responde<ObterQuadrosDoInicio, Resultado<QuadrosDoInicio>>(Resultado<QuadrosDoInicio>.Ok(Quadros));
        if (!_notificacoesCombinadas)
            Despachante.Responde<ListarMeusLembretes, Resultado<LembretesDoDia>>(
                Resultado<LembretesDoDia>.Ok(new LembretesDoDia(new DateOnly(2026, 12, 16), 0, 0, [])));
        return Desenhar<Home>();
    }

    private bool _quadrosCombinados;
    private bool _notificacoesCombinadas;

    private static List<string> Titulos(IRenderedComponent<Home> tela) => [.. tela.FindAll("h2").Select(h => h.TextContent)];

    [Fact]
    public void Excecao_no_bloco_mostra_o_aviso_e_mantem_a_tela()
    {
        Despachante
            .Responde<ObterMeuAcesso, UsuarioAutenticado?>(AtorDaProducao)
            .Responde<ObterResumoDaSemana, Resultado<ResumoDaSemana>>(_ => throw new InvalidOperationException("banco fora do ar"));

        var tela = Inicio();

        tela.Find(".aj-aviso--erro").TextContent.Should().Contain(AvisoDoBloco).And.NotContain("banco fora do ar");
        var tentar = tela.FindAll("button").Single(b => b.TextContent == "Tentar de novo");
        tentar.ClassList.Should().Contain("aj-botao--secundario");
        tela.Find("h1.aj-titulo").TextContent.Should().Be("Início");
        tela.Markup.Should().Contain("Olá, Pedro Produção.");
        Titulos(tela).Should().Equal("Notificações", "Resumo das atividades");
    }

    [Fact]
    public void Tentar_de_novo_remonta_o_bloco()
    {
        var chamadas = 0;
        Despachante
            .Responde<ObterMeuAcesso, UsuarioAutenticado?>(AtorDaProducao)
            .Responde<ObterResumoDaSemana, Resultado<ResumoDaSemana>>(_ =>
                ++chamadas == 1 ? throw new InvalidOperationException("banco fora do ar") : Resultado<ResumoDaSemana>.Ok(Resumo));
        var tela = Inicio();

        tela.FindAll("button").Single(b => b.TextContent == "Tentar de novo").Click();

        tela.WaitForAssertion(() => Titulos(tela).Should().Equal("Notificações", "Resumo das atividades", "Audiências e reuniões da semana"));
        tela.WaitForAssertion(() => tela.FindAll(".aj-linha__lado strong").Select(s => s.TextContent).Should().Equal("3", "1"));
        tela.Markup.Should().NotContain(AvisoDoBloco);
        chamadas.Should().Be(2);
    }

    [Fact]
    public void Perder_o_acesso_no_bloco_encerra_a_tela()
    {
        Despachante
            .Responde<ObterMeuAcesso, UsuarioAutenticado?>(AtorDaProducao)
            .Responde<ObterResumoDaSemana, Resultado<ResumoDaSemana>>(
                Resultado<ResumoDaSemana>.Falha(TipoErro.AcessoNegado, "Acesso negado."));

        var tela = Inicio();

        tela.WaitForAssertion(() => tela.Find(".aj-aviso--erro").TextContent.Should().Contain("Seu acesso foi encerrado. Entre novamente."));
        tela.Markup.Should().NotContain("Resumo das atividades").And.NotContain("Audiências e reuniões da semana")
            .And.NotContain("Acesso negado.");
    }

    // ---- O bloco dos quadros (#12) ----

    private const string AvisoDosQuadros = "Não foi possível carregar o resumo das atividades.";

    [Fact]
    public void Quadros_vem_antes_da_semana_e_o_cartao_Minhas_atividades_saiu()
    {
        Despachante
            .Responde<ObterMeuAcesso, UsuarioAutenticado?>(AtorDaDiretoria)
            .Responde<ObterResumoDaSemana, Resultado<ResumoDaSemana>>(Resultado<ResumoDaSemana>.Ok(Resumo));

        var tela = Inicio();

        Titulos(tela).Should().Equal("Notificações", "Resumo das atividades", "Audiências e reuniões da semana");
        tela.Markup.Should().NotContain("Minhas atividades").And.NotContain("Prazos, situações e o que espera por você.");
    }

    [Fact]
    public void Excecao_nos_quadros_e_contida_com_Tentar_de_novo()
    {
        var chamadas = 0;
        _quadrosCombinados = true;
        Despachante
            .Responde<ObterMeuAcesso, UsuarioAutenticado?>(AtorDaProducao)
            .Responde<ObterResumoDaSemana, Resultado<ResumoDaSemana>>(Resultado<ResumoDaSemana>.Ok(Resumo))
            .Responde<ObterQuadrosDoInicio, Resultado<QuadrosDoInicio>>(_ =>
                ++chamadas == 1 ? throw new InvalidOperationException("banco fora do ar") : Resultado<QuadrosDoInicio>.Ok(Quadros));

        var tela = Inicio();

        tela.Find(".aj-aviso--erro").TextContent.Should().Contain(AvisoDosQuadros).And.NotContain("banco fora do ar");
        Titulos(tela).Should().Equal("Notificações", "Audiências e reuniões da semana");

        tela.FindAll("button").Single(b => b.TextContent == "Tentar de novo").Click();

        tela.WaitForAssertion(() => Titulos(tela).Should().Equal("Notificações", "Resumo das atividades", "Audiências e reuniões da semana"));
        tela.Markup.Should().NotContain(AvisoDosQuadros);
        chamadas.Should().Be(2);
    }

    [Fact]
    public void Perder_o_acesso_nos_quadros_encerra_a_tela()
    {
        _quadrosCombinados = true;
        Despachante
            .Responde<ObterMeuAcesso, UsuarioAutenticado?>(AtorDaProducao)
            .Responde<ObterResumoDaSemana, Resultado<ResumoDaSemana>>(Resultado<ResumoDaSemana>.Ok(Resumo))
            .Responde<ObterQuadrosDoInicio, Resultado<QuadrosDoInicio>>(Resultado<QuadrosDoInicio>.Falha(TipoErro.AcessoNegado, "Acesso negado."));

        var tela = Inicio();

        tela.WaitForAssertion(() => tela.Find(".aj-aviso--erro").TextContent.Should().Contain("Seu acesso foi encerrado. Entre novamente."));
        tela.Markup.Should().NotContain("Resumo das atividades").And.NotContain("Acesso negado.");
    }

    // ---- O bloco das notificações (#11) ----

    private const string AvisoDasNotificacoes = "Não foi possível carregar as notificações.";

    [Fact]
    public void Notificacoes_vem_antes_dos_outros_blocos()
    {
        Despachante
            .Responde<ObterMeuAcesso, UsuarioAutenticado?>(AtorDaProducao)
            .Responde<ObterResumoDaSemana, Resultado<ResumoDaSemana>>(Resultado<ResumoDaSemana>.Ok(Resumo));

        var tela = Inicio();

        Titulos(tela).Should().Equal("Notificações", "Resumo das atividades", "Audiências e reuniões da semana");
    }

    [Fact]
    public void Excecao_nas_notificacoes_e_contida_com_Tentar_de_novo()
    {
        var chamadas = 0;
        _notificacoesCombinadas = true;
        Despachante
            .Responde<ObterMeuAcesso, UsuarioAutenticado?>(AtorDaProducao)
            .Responde<ObterResumoDaSemana, Resultado<ResumoDaSemana>>(Resultado<ResumoDaSemana>.Ok(Resumo))
            .Responde<ListarMeusLembretes, Resultado<LembretesDoDia>>(_ =>
                ++chamadas == 1
                    ? throw new InvalidOperationException("banco fora do ar")
                    : Resultado<LembretesDoDia>.Ok(new LembretesDoDia(new DateOnly(2026, 12, 16), 0, 0, [])));

        var tela = Inicio();

        tela.Find(".aj-aviso--erro").TextContent.Should().Contain(AvisoDasNotificacoes).And.NotContain("banco fora do ar");
        Titulos(tela).Should().Equal("Resumo das atividades", "Audiências e reuniões da semana");

        tela.FindAll("button").Single(b => b.TextContent == "Tentar de novo").Click();

        tela.WaitForAssertion(() => Titulos(tela).Should().Equal("Notificações", "Resumo das atividades", "Audiências e reuniões da semana"));
        tela.Markup.Should().NotContain(AvisoDasNotificacoes);
        chamadas.Should().Be(2);
    }

    [Fact]
    public void Perder_o_acesso_nas_notificacoes_encerra_a_tela()
    {
        _notificacoesCombinadas = true;
        Despachante
            .Responde<ObterMeuAcesso, UsuarioAutenticado?>(AtorDaProducao)
            .Responde<ObterResumoDaSemana, Resultado<ResumoDaSemana>>(Resultado<ResumoDaSemana>.Ok(Resumo))
            .Responde<ListarMeusLembretes, Resultado<LembretesDoDia>>(Resultado<LembretesDoDia>.Falha(TipoErro.AcessoNegado, "Acesso negado."));

        var tela = Inicio();

        tela.WaitForAssertion(() => tela.Find(".aj-aviso--erro").TextContent.Should().Contain("Seu acesso foi encerrado. Entre novamente."));
        tela.Markup.Should().NotContain("Resumo das atividades").And.NotContain("Acesso negado.");
    }
}
