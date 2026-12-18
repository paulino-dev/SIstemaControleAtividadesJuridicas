using AtividadesJuridicas.Application.Comum;
using AtividadesJuridicas.Application.Identidade;
using AtividadesJuridicas.Application.Lembretes;
using AtividadesJuridicas.Domain.Atividades;
using AtividadesJuridicas.Web.Components.Inicio;
using AtividadesJuridicas.Web.Infra;
using Bunit;
using Microsoft.Extensions.DependencyInjection;

namespace AtividadesJuridicas.IntegrationTests;

/// <summary>O bloco "Notificações" da tela inicial (issue #11), com o despachante falso.</summary>
public class QuadroDeNotificacoesInterativoTests : TelaInterativa
{
    private static readonly DateOnly Hoje = new(2026, 12, 18);

    private static LembreteDoDia Lembrete(int i, bool novo, string? cliente = null) =>
        new(Guid.Parse($"0199a3f2-7c1e-7000-8000-0000000002{i:00}"), $"Atividade {i}", cliente, Hoje.AddDays(-i), 1,
            i == 0 ? TipoDeLembrete.VenceHoje : TipoDeLembrete.Vencida, i, RazaoDoLembrete.PartePendente, novo);

    private static LembretesDoDia Lista(params LembreteDoDia[] itens) => new(Hoje, itens.Length, itens.Count(l => l.Novo), itens);

    private void Responder(LembretesDoDia lista) =>
        Despachante.Responde<ListarMeusLembretes, Resultado<LembretesDoDia>>(Resultado<LembretesDoDia>.Ok(lista));

    private int _perdasDeAcesso;

    private IRenderedComponent<QuadroDeNotificacoes> Bloco(UsuarioAutenticado? ator = null) =>
        Desenhar<QuadroDeNotificacoes>(p => p
            .Add(b => b.Ator, ator ?? AtorDaProducao)
            .Add(b => b.AoPerderAcesso, () => _perdasDeAcesso++));

    private static IEnumerable<AngleSharp.Dom.IElement> BotoesDeMarcar(IRenderedComponent<QuadroDeNotificacoes> bloco) =>
        bloco.FindAll("button").Where(b => b.TextContent == "Marcar todos como vistos");

    [Fact]
    public void Mostra_no_maximo_cinco_e_Ver_todas_com_o_total()
    {
        Responder(Lista([.. Enumerable.Range(0, 7).Select(i => Lembrete(i, novo: false, i == 1 ? "Maria Silva" : null))]));

        var bloco = Bloco();

        bloco.Find("section.aj-painel.aj-painel--medio .aj-painel__cabecalho h2").TextContent.Should().Be("Notificações");
        var verTodas = bloco.Find(".aj-painel__cabecalho a");
        verTodas.TextContent.Should().Be("Ver todas (7)");
        verTodas.GetAttribute("href").Should().Be("/notificacoes");
        var linhas = bloco.FindAll("a.aj-linha.aj-linha--link");
        linhas.Should().HaveCount(5);
        linhas[0].GetAttribute("href").Should().Be($"/atividades/{Lembrete(0, false).AtividadeId}?de=inicio");
        linhas[0].QuerySelector(".aj-linha__titulo")!.TextContent.Should().Be("Atividade 0");
        linhas[0].QuerySelector(".aj-ajuda")!.TextContent.Should().Be("Vence hoje");
        linhas[1].QuerySelector(".aj-ajuda")!.TextContent.Should().Be("Venceu ontem · Maria Silva");
    }

    [Fact]
    public void Marcar_todos_so_com_todos_os_novos_a_vista()
    {
        Responder(Lista([.. Enumerable.Range(0, 6).Select(i => Lembrete(i, novo: i is 1 or 2 or 3 or 4))]));
        BotoesDeMarcar(Bloco()).Should().ContainSingle("os quatro novos estão entre os cinco mostrados");

        Responder(Lista([.. Enumerable.Range(0, 6).Select(i => Lembrete(i, novo: i == 5))]));
        BotoesDeMarcar(Bloco()).Should().BeEmpty("o único novo é o sexto, que o bloco não mostra");

        Responder(Lista(Lembrete(0, novo: false)));
        BotoesDeMarcar(Bloco()).Should().BeEmpty("sem novos não há o que marcar");
    }

    [Fact]
    public void Marcar_todos_no_quadro()
    {
        Services.GetRequiredService<ContadorDeLembretes>().ConhecerAtor(AtorDaProducao);
        Despachante.Responde<ContarMeusLembretesNovos, Resultado<int>>(Resultado<int>.Ok(0));
        Despachante.Responde<MarcarLembretesVistos, Resultado>(Resultado.Ok());
        Responder(Lista(Lembrete(0, novo: true), Lembrete(1, novo: true)));
        var bloco = Bloco();

        Responder(Lista(Lembrete(0, novo: false), Lembrete(1, novo: false)));
        BotoesDeMarcar(bloco).Single().Click();

        var marcacao = Despachante.Recebidas.OfType<MarcarLembretesVistos>().Should().ContainSingle().Subject;
        marcacao.Dia.Should().Be(Hoje);
        marcacao.Lembretes.Select(l => l.AtividadeId).Should().Equal(Lembrete(0, false).AtividadeId, Lembrete(1, false).AtividadeId);
        bloco.Find("[role=status]").TextContent.Should().Contain("Os lembretes foram marcados como vistos.");
        BotoesDeMarcar(bloco).Should().BeEmpty();
        bloco.FindAll(".aj-marca-novo").Should().BeEmpty();
        SeletoresFocados.Should().Equal("#titulo-das-notificacoes");
        bloco.Find("h2").GetAttribute("tabindex").Should().Be("-1");
        Despachante.Recebidas.OfType<ContarMeusLembretesNovos>().Should().ContainSingle();
    }

    [Fact]
    public void Marcar_a_lista_de_outro_dia_avisa_que_nada_foi_marcado()
    {
        Despachante.Responde<MarcarLembretesVistos, Resultado>(Resultado.Ok());
        Responder(Lista(Lembrete(0, novo: true)));
        var bloco = Bloco();

        Responder(Lista(Lembrete(0, novo: true)) with { Dia = Hoje.AddDays(1) });
        BotoesDeMarcar(bloco).Single().Click();

        var aviso = bloco.Find(".aj-aviso");
        aviso.TextContent.Should().Contain("A lista era de outro dia, e nada foi marcado. Confira os lembretes de hoje.");
        aviso.ClassList.Should().NotContain("aj-aviso--sucesso");
    }

    [Fact]
    public void Vazio_sem_Ver_todas()
    {
        Responder(Lista());

        var bloco = Bloco();

        bloco.Find(".aj-estado-lista strong").TextContent.Should().Be("Nenhum prazo vencido, para hoje ou para o próximo dia útil.");
        bloco.FindAll(".aj-painel__cabecalho a").Should().BeEmpty();
    }

    [Fact]
    public void Erro_no_quadro_mostra_o_estado_com_Tentar_de_novo()
    {
        Despachante.Responde<ListarMeusLembretes, Resultado<LembretesDoDia>>(
            Resultado<LembretesDoDia>.Falha(TipoErro.Validacao, "Não foi possível consultar as notificações."));

        var bloco = Bloco();

        bloco.Find(".aj-aviso--erro").TextContent.Should().Contain("Não foi possível consultar as notificações.");
        Responder(Lista(Lembrete(0, novo: true)));
        bloco.FindAll("button").Single(b => b.TextContent == "Tentar de novo").Click();
        bloco.FindAll("a.aj-linha").Should().ContainSingle();
    }

    [Fact]
    public void Acesso_negado_chama_AoPerderAcesso()
    {
        Despachante.Responde<ListarMeusLembretes, Resultado<LembretesDoDia>>(
            Resultado<LembretesDoDia>.Falha(TipoErro.AcessoNegado, "Acesso negado."));

        Bloco();

        _perdasDeAcesso.Should().Be(1);
    }

    [Fact]
    public void Marca_Novo_nos_novos()
    {
        Responder(Lista(Lembrete(0, novo: true), Lembrete(1, novo: false)));

        var linhas = Bloco().FindAll("a.aj-linha");

        linhas[0].QuerySelector(".aj-linha__titulo .aj-marca-novo")!.TextContent.Should().Be("Novo");
        linhas[0].QuerySelector(".aj-linha__titulo")!.TextContent.Should().Be(Lembrete(0, novo: true).Titulo + " Novo");
        linhas[1].QuerySelector(".aj-marca-novo").Should().BeNull();
    }
}
