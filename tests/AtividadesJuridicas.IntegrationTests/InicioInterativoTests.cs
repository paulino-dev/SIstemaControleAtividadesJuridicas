using AtividadesJuridicas.Application.Agenda;
using AtividadesJuridicas.Application.Comum;
using AtividadesJuridicas.Application.Identidade;
using AtividadesJuridicas.Web.Components.Pages;
using Bunit;

namespace AtividadesJuridicas.IntegrationTests;

/// <summary>A tela inicial da equipe com os blocos: o erro de um bloco não derruba a tela, e o acesso negado a encerra.</summary>
public class InicioInterativoTests : TelaInterativa
{
    private static readonly ResumoDaSemana Resumo = new(new DateOnly(2026, 12, 14), new DateOnly(2026, 12, 16), 3, 1, null);

    private const string AvisoDoBloco = "Não foi possível carregar as audiências e reuniões da semana.";

    private IRenderedComponent<Home> Inicio() =>
        Desenhar<Home>();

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
        tela.Markup.Should().Contain("Minhas atividades").And.Contain("Olá, Pedro Produção.");
        tela.FindAll("h2").Should().NotContain(h => h.TextContent == "Audiências e reuniões da semana");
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

        tela.WaitForAssertion(() => tela.Find("h2").TextContent.Should().Be("Audiências e reuniões da semana"));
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
        tela.Markup.Should().NotContain("Minhas atividades").And.NotContain("Audiências e reuniões da semana")
            .And.NotContain("Acesso negado.");
    }
}
