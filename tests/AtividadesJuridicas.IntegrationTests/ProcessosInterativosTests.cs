using AngleSharp.Dom;
using AtividadesJuridicas.Application.Cadastros;
using AtividadesJuridicas.Application.Comum;
using AtividadesJuridicas.Application.Identidade;
using AtividadesJuridicas.Domain.Cadastros;
using AtividadesJuridicas.Web.Components.Pages;
using Bunit;

namespace AtividadesJuridicas.IntegrationTests;

public class ProcessosInterativosTests : TelaInterativa
{
    [Fact]
    public void Tocar_num_chip_busca_a_situacao_e_marca_o_chip()
    {
        Despachante
            .Responde<ObterMeuAcesso, UsuarioAutenticado?>(AtorDaDiretoria)
            .Responde<ListarProcessos, Resultado<PaginaDeProcessos>>(pedido =>
                Resultado<PaginaDeProcessos>.Ok(new([], 0, 1, 20, 5)));
        var tela = Desenhar<Processos>();

        tela.FindAll(".aj-chips button").Single(b => b.TextContent == "Suspensos").Click();

        Despachante.Recebidas.OfType<ListarProcessos>().Last().Status.Should().Be(StatusProcesso.Suspenso);
        tela.Find(".aj-chips button[aria-pressed=true]").TextContent.Should().Be("Suspensos");
        tela.Find(".aj-chips button").TextContent.Should().Be("Todas · 5");
    }

    // Consultado em 12/12 às 01:30 UTC: no escritório ainda é 11/12 (22:30).
    private static readonly ProcessoResumo Consultado = new(Guid.NewGuid(), null, "Litoral — reclamação", "Trabalhista",
        StatusProcesso.Ativo, ["Transportes Litoral Ltda."], "Paulo Mendes", new DateTime(2026, 12, 12, 1, 30, 0, DateTimeKind.Utc));
    private static readonly ProcessoResumo NuncaConsultado = new(Guid.NewGuid(), null, "Figueiredo — inventário", "Cível",
        StatusProcesso.Ativo, ["Maria Silva"], "Empresa X");

    private IRenderedComponent<Processos> Lista(int todasAsSituacoes = 2)
    {
        Despachante
            .Responde<ObterMeuAcesso, UsuarioAutenticado?>(AtorDaDiretoria)
            .Responde<ListarProcessos, Resultado<PaginaDeProcessos>>(_ =>
                Resultado<PaginaDeProcessos>.Ok(new([Consultado, NuncaConsultado], 2, 1, 20, todasAsSituacoes)));
        return Desenhar<Processos>();
    }

    private static IElement Chip(IRenderedComponent<Processos> tela, string texto) =>
        tela.FindAll(".aj-chips button").Single(b => b.TextContent.StartsWith(texto, StringComparison.Ordinal));

    [Fact]
    public void Coluna_Ultima_consulta_com_data_e_com_Nunca()
    {
        var tela = Lista();

        tela.FindAll("table thead th").Select(th => th.TextContent).Should()
            .ContainInOrder("Parte contrária", "Última consulta", "Situação");
        var linhas = tela.FindAll("table tbody tr");
        var indice = tela.FindAll("table thead th").Select(th => th.TextContent).ToList().IndexOf("Última consulta");
        linhas[0].Children[indice].TextContent.Should().Be("11/12/2026");
        linhas[1].Children[indice].TextContent.Should().Be("Nunca");
    }

    [Fact]
    public void Cartao_com_Ultima_consulta_e_Nunca_consultado()
    {
        var tela = Lista();

        var cartoes = tela.FindAll("a.aj-cartao");
        cartoes[0].QuerySelector(".aj-cartao__nota")!.TextContent.Should().Be("Última consulta: 11/12/2026");
        cartoes[1].QuerySelector(".aj-cartao__nota")!.TextContent.Should().Be("Nunca consultado");
    }

    [Fact]
    public void Caixa_do_desktop_envia_o_filtro_pelo_Buscar()
    {
        var tela = Lista();
        var formulario = tela.Find("form.aj-barra-filtros");
        var caixa = formulario.QuerySelectorAll("label.aj-opcao").Single(l => l.TextContent == "Sem consulta nos últimos 7 dias")
            .QuerySelector("input[type=checkbox]")!;

        caixa.Change(true);

        Despachante.Recebidas.OfType<ListarProcessos>().Should().ContainSingle("a caixa só vale pelo Buscar");
        var situacao = tela.Find("form.aj-barra-filtros select");
        situacao.HasAttribute("disabled").Should().BeTrue();
        situacao.QuerySelectorAll("option").Select(o => o.TextContent).Should().Equal("Ativo");

        tela.Find("form.aj-barra-filtros").Submit();

        Despachante.Recebidas.OfType<ListarProcessos>().Last().SemConsultaRecente.Should().BeTrue();
    }

    [Fact]
    public void Chip_do_celular_envia_o_filtro_ao_toque()
    {
        var tela = Lista();
        Chip(tela, "Sem consulta há 7 dias").GetAttribute("aria-pressed").Should().Be("false");

        Chip(tela, "Sem consulta há 7 dias").Click();

        Despachante.Recebidas.OfType<ListarProcessos>().Last().SemConsultaRecente.Should().BeTrue();
        Chip(tela, "Sem consulta há 7 dias").GetAttribute("aria-pressed").Should().Be("true");
        var situacoes = tela.Find(".aj-chips[aria-label='Filtrar por situação']").QuerySelectorAll("button");
        situacoes.Should().OnlyContain(b => b.HasAttribute("disabled"));
        situacoes.Single(b => b.GetAttribute("aria-pressed") == "true").TextContent.Should().Be("Ativos");

        Chip(tela, "Sem consulta há 7 dias").Click();

        Despachante.Recebidas.OfType<ListarProcessos>().Last().SemConsultaRecente.Should().BeFalse();
        Chip(tela, "Sem consulta há 7 dias").GetAttribute("aria-pressed").Should().Be("false");
        tela.Find(".aj-chips[aria-label='Filtrar por situação']").QuerySelectorAll("button")
            .Should().OnlyContain(b => !b.HasAttribute("disabled"));
    }

    [Fact]
    public void Subtitulo_respeita_o_filtro()
    {
        var tela = Lista(todasAsSituacoes: 3);

        Chip(tela, "Sem consulta há 7 dias").Click();

        tela.Markup.Should().Contain("3 processos");
        Chip(tela, "Todas").TextContent.Should().Be("Todas · 3");
    }
}
