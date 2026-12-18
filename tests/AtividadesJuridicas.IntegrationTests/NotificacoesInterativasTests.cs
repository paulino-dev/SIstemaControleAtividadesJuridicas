using AtividadesJuridicas.Application.Comum;
using AtividadesJuridicas.Application.Lembretes;
using AtividadesJuridicas.Domain.Atividades;
using AtividadesJuridicas.Web.Components.Pages;
using AtividadesJuridicas.Web.Infra;
using Bunit;
using Microsoft.Extensions.DependencyInjection;

namespace AtividadesJuridicas.IntegrationTests;

/// <summary>A página de notificações (issue #11) com o despachante falso.</summary>
public class NotificacoesInterativasTests : TelaInterativa
{
    // Sexta, 18/12/2026.
    private static readonly DateOnly Hoje = new(2026, 12, 18);
    private static readonly Guid Vencida = Guid.Parse("0199a3f2-7c1e-7000-8000-0000000001a1");
    private static readonly Guid DeHoje = Guid.Parse("0199a3f2-7c1e-7000-8000-0000000001a2");
    private static readonly Guid Proxima = Guid.Parse("0199a3f2-7c1e-7000-8000-0000000001a3");

    private static LembreteDoDia Lembrete(
        Guid id, string titulo, DateOnly prazo, TipoDeLembrete tipo, bool novo, string? cliente = null) =>
        new(id, titulo, cliente, prazo, 2, tipo, Math.Max(0, Hoje.DayNumber - prazo.DayNumber), RazaoDoLembrete.PartePendente, novo);

    private static LembretesDoDia Lista(params LembreteDoDia[] itens) =>
        new(Hoje, itens.Length, itens.Count(l => l.Novo), itens);

    private static readonly LembretesDoDia TresGrupos = Lista(
        Lembrete(Vencida, "Contestação", Hoje.AddDays(-3), TipoDeLembrete.Vencida, novo: true, "Maria Silva"),
        Lembrete(DeHoje, "Parecer", Hoje, TipoDeLembrete.VenceHoje, novo: false),
        Lembrete(Proxima, "Recurso", Hoje.AddDays(3), TipoDeLembrete.Vespera, novo: true));

    private void Responder(LembretesDoDia lista) =>
        Despachante.Responde<ListarMeusLembretes, Resultado<LembretesDoDia>>(Resultado<LembretesDoDia>.Ok(lista));

    private IRenderedComponent<Notificacoes> Pagina() => Desenhar<Notificacoes>();

    [Fact]
    public void Tres_grupos_com_h2_e_uma_tabela_por_grupo_no_desktop()
    {
        Responder(TresGrupos);

        var pagina = Pagina();

        pagina.FindAll("section.aj-painel > h2").Select(h => h.TextContent).Should().Equal("Vencidas", "Vencem hoje", "Próximos prazos");
        pagina.FindAll(".aj-so-desktop table.aj-tabela.aj-tabela--lembretes").Should().HaveCount(3);
        pagina.FindAll(".aj-tablet-mobile .aj-linhas").Should().HaveCount(3);
        var primeira = pagina.FindAll(".aj-so-desktop table.aj-tabela tbody tr")[0];
        primeira.QuerySelector("td a")!.GetAttribute("href").Should().Be($"/atividades/{Vencida}?de=notificacoes");
        primeira.QuerySelectorAll("td").Select(td => td.TextContent.Trim()).Skip(1).Should().Equal(
            "Maria Silva", "15/12/2026", "Venceu há 3 dias", "Sua parte está pendente");
        pagina.FindAll(".aj-tablet-mobile a.aj-linha")[0].GetAttribute("href").Should().Be($"/atividades/{Vencida}?de=notificacoes");
        pagina.Find("p.aj-subtitulo").TextContent.Should().Be("3 lembretes · 2 novos");
    }

    [Fact]
    public void Grupo_vazio_nao_aparece()
    {
        Responder(Lista(Lembrete(DeHoje, "Parecer", Hoje, TipoDeLembrete.VenceHoje, novo: true)));

        Pagina().FindAll("section.aj-painel > h2").Select(h => h.TextContent).Should().Equal("Vencem hoje");
    }

    [Fact]
    public void Vencida_usa_a_classe_de_atrasada()
    {
        Responder(TresGrupos);

        var celulas = Pagina().FindAll(".aj-tabela__data--atrasada");

        celulas.Should().ContainSingle().Which.TextContent.Should().Be("Venceu há 3 dias");
    }

    [Fact]
    public void Marca_Novo_so_nos_novos()
    {
        Responder(TresGrupos);

        var pagina = Pagina();

        pagina.FindAll(".aj-so-desktop .aj-marca-novo").Should().HaveCount(2);
        pagina.FindAll(".aj-tablet-mobile .aj-marca-novo").Should().HaveCount(2);
        pagina.FindAll(".aj-so-desktop tbody tr")[1].QuerySelector(".aj-marca-novo").Should().BeNull();
        pagina.FindAll(".aj-marca-novo").Should().OnlyContain(m => m.TextContent == "Novo");
        // Um espaço de verdade entre o título e a marca: na tela e no que o leitor de tela lê.
        pagina.FindAll(".aj-so-desktop tbody tr")[0].QuerySelector("td")!.TextContent.Should().Be("Contestação Novo");
        pagina.FindAll(".aj-tablet-mobile .aj-linha__titulo")[0].TextContent.Should().Be("Contestação Novo");
    }

    [Fact]
    public void Marcar_todos()
    {
        var contador = Services.GetRequiredService<ContadorDeLembretes>();
        contador.ConhecerAtor(AtorDaProducao);
        Despachante.Responde<ContarMeusLembretesNovos, Resultado<int>>(Resultado<int>.Ok(0));
        Despachante.Responde<MarcarLembretesVistos, Resultado>(Resultado.Ok());
        Responder(TresGrupos);
        var pagina = Pagina();
        var botoes = pagina.FindAll("button").Where(b => b.TextContent == "Marcar todos como vistos").ToList();
        botoes.Should().HaveCount(2, "um no cabeçalho do desktop e do tablet, outro antes da lista no mobile");
        botoes.Should().OnlyContain(b => b.ClassList.Contains("aj-botao--secundario"));

        Responder(Lista(
            TresGrupos.Itens[0] with { Novo = false }, TresGrupos.Itens[1], TresGrupos.Itens[2] with { Novo = false }));
        botoes[0].Click();

        var marcacao = Despachante.Recebidas.OfType<MarcarLembretesVistos>().Should().ContainSingle().Subject;
        marcacao.Dia.Should().Be(Hoje);
        marcacao.Lembretes.Should().Equal(
            new LembreteMostrado(Vencida, Hoje.AddDays(-3)), new LembreteMostrado(DeHoje, Hoje), new LembreteMostrado(Proxima, Hoje.AddDays(3)));
        Despachante.Recebidas.OfType<ListarMeusLembretes>().Should().HaveCount(2);
        var aviso = pagina.Find("[role=status]");
        aviso.TextContent.Should().Contain("Os lembretes foram marcados como vistos.");
        pagina.FindAll("button").Where(b => b.TextContent == "Marcar todos como vistos").Should().BeEmpty();
        pagina.FindAll(".aj-marca-novo").Should().BeEmpty();
        ModuloDeFoco.Invocations["focarTituloVisivel"].Should().ContainSingle();
        Despachante.Recebidas.OfType<ContarMeusLembretesNovos>().Should().ContainSingle();
        pagina.Find("p.aj-subtitulo").TextContent.Should().Be("3 lembretes · nenhum novo");
    }

    // A tela ficou aberta na virada do dia: o servidor não marca a lista de ontem, e a tela não diz que marcou.
    [Fact]
    public void Marcar_a_lista_de_outro_dia_avisa_que_nada_foi_marcado()
    {
        Despachante.Responde<MarcarLembretesVistos, Resultado>(Resultado.Ok());
        Responder(TresGrupos);
        var pagina = Pagina();

        Responder(TresGrupos with { Dia = Hoje.AddDays(1) });
        pagina.FindAll("button").First(b => b.TextContent == "Marcar todos como vistos").Click();

        var aviso = pagina.Find(".aj-aviso");
        aviso.TextContent.Should().Contain("A lista era de outro dia, e nada foi marcado. Confira os lembretes de hoje.")
            .And.NotContain("foram marcados");
        aviso.ClassList.Should().NotContain("aj-aviso--sucesso");
        pagina.FindAll(".aj-marca-novo").Should().NotBeEmpty();
    }

    [Fact]
    public void Falha_ao_marcar_mostra_o_erro_e_mantem_o_botao()
    {
        Despachante.Responde<MarcarLembretesVistos, Resultado>(Resultado.Falha(TipoErro.Validacao, "Não deu."));
        Responder(TresGrupos);
        var pagina = Pagina();

        pagina.FindAll("button").First(b => b.TextContent == "Marcar todos como vistos").Click();

        pagina.Find("[role=alert]").TextContent.Should().Contain("Não deu.");
        pagina.FindAll("button").Where(b => b.TextContent == "Marcar todos como vistos").Should().NotBeEmpty();
        ModuloDeFoco.Invocations["focarTituloVisivel"].Should().BeEmpty();
    }

    [Fact]
    public void Sem_novos_nao_mostra_o_botao()
    {
        Responder(Lista(Lembrete(DeHoje, "Parecer", Hoje, TipoDeLembrete.VenceHoje, novo: false)));

        Pagina().FindAll("button").Where(b => b.TextContent == "Marcar todos como vistos").Should().BeEmpty();
    }

    [Fact]
    public void Vazio()
    {
        Responder(Lista());

        var pagina = Pagina();

        pagina.Find(".aj-estado-lista strong").TextContent.Should().Be("Nenhum prazo vencido, para hoje ou para o próximo dia útil.");
        pagina.Find("p.aj-subtitulo").TextContent.Should().Be("Nenhum lembrete");
        pagina.FindAll("section.aj-painel").Should().BeEmpty();
    }

    [Fact]
    public void Erro_nao_e_vazio()
    {
        Despachante.Responde<ListarMeusLembretes, Resultado<LembretesDoDia>>(
            Resultado<LembretesDoDia>.Falha(TipoErro.Validacao, "Não foi possível consultar as notificações."));

        var pagina = Pagina();

        pagina.Find("[role=alert]").TextContent.Should().Contain("Não foi possível consultar as notificações.");
        pagina.FindAll(".aj-estado-lista").Should().BeEmpty();
        pagina.FindAll("button").Should().Contain(b => b.TextContent == "Tentar de novo");

        Responder(TresGrupos);
        pagina.FindAll("button").First(b => b.TextContent == "Tentar de novo").Click();
        pagina.FindAll("section.aj-painel").Should().HaveCount(3);
    }

    [Fact]
    public void Acesso_negado_encerra()
    {
        Despachante.Responde<ListarMeusLembretes, Resultado<LembretesDoDia>>(
            Resultado<LembretesDoDia>.Falha(TipoErro.AcessoNegado, "Acesso negado."));

        Pagina().Find("[role=alert]").TextContent.Should().Contain("Seu acesso foi encerrado.");
    }
}
