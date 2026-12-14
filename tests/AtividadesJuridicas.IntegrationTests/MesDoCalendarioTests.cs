using AngleSharp.Dom;
using AtividadesJuridicas.Application.Atividades;
using AtividadesJuridicas.Domain.Atividades;
using AtividadesJuridicas.Web.Components.Atividades;
using Bunit;

namespace AtividadesJuridicas.IntegrationTests;

/// <summary>
/// O Mês do calendário de atividades: a grade das semanas inteiras do desktop e do tablet (dias de fora vazios, até três
/// atividades por dia e o "+N"), a cor por situação e, no mobile, a grade compacta e a lista do dia. Hoje é quinta-feira,
/// 10/12/2026; a grade de dezembro vai de 30/11 a 03/01.
/// </summary>
public class MesDoCalendarioTests : TelaInterativa
{
    private static readonly DateOnly Hoje = new(2026, 12, 10);

    private DateOnly? _semanaAberta;
    private DateOnly? _escolhido;

    internal static AtividadeNoCalendario Atividade(
        string titulo, DateOnly? entrega = null, StatusAtividade status = StatusAtividade.EmAndamento, bool atrasada = false,
        bool somenteRevisao = false, string? cliente = null, params string[] responsaveis) =>
        new(Guid.NewGuid(), titulo, status, entrega ?? Hoje, atrasada, somenteRevisao, cliente, null, responsaveis, null);

    private IRenderedComponent<MesDoCalendario> Mes(
        IReadOnlyList<AtividadeNoCalendario> atividades, bool carregando = false, string? data = "2026-12-10") =>
        Desenhar<MesDoCalendario>(p => p
            .Add(c => c.Periodo, PeriodoDoCalendario.Ler("mes", data, Hoje))
            .Add(c => c.Atividades, atividades)
            .Add(c => c.Hoje, Hoje)
            .Add(c => c.Carregando, carregando)
            .Add(c => c.AoAbrirSemana, (DateOnly dia) => _semanaAberta = dia)
            .Add(c => c.AoEscolherDia, (DateOnly dia) => _escolhido = dia));

    private static IReadOnlyList<IElement> Celulas(IRenderedComponent<MesDoCalendario> mes) =>
        mes.FindAll("div.aj-desktop-tablet div.aj-mes__grade > div");

    // A grade de dezembro de 2026 começa na segunda-feira, 30/11: o dia d de dezembro é a célula d.
    private static IElement DeDezembro(IRenderedComponent<MesDoCalendario> mes, int dia) => Celulas(mes)[dia];

    [Fact]
    public void Grade_das_semanas_inteiras_e_dia_de_fora_vazio()
    {
        var mes = Mes([Atividade("Fora do mês", new DateOnly(2026, 11, 30)), Atividade("No mês")]);

        var celulas = Celulas(mes);
        celulas.Should().HaveCount(35);
        celulas[0].ClassList.Should().Contain("aj-mes__celula--fora");
        celulas[0].QuerySelectorAll("a.aj-evento").Should().BeEmpty();
        DeDezembro(mes, 10).QuerySelector(".aj-mes__numero--hoje").Should().NotBeNull();
        DeDezembro(mes, 10).QuerySelector("a.aj-evento .aj-evento__titulo")!.TextContent.Should().Be("No mês");
    }

    [Fact]
    public void Tres_por_dia_e_mais_N()
    {
        var mes = Mes([.. Enumerable.Range(1, 5).Select(i => Atividade($"Atividade {i}"))]);

        var celula = DeDezembro(mes, 10);
        celula.QuerySelectorAll("a.aj-evento").Select(a => a.QuerySelector(".aj-evento__titulo")!.TextContent)
            .Should().Equal("Atividade 1", "Atividade 2", "Atividade 3");
        var mais = celula.QuerySelector("button.aj-mes__mais")!;
        mais.TextContent.Should().Be("+2");
        mais.GetAttribute("aria-label").Should().Be("Mais 2 atividades em quinta-feira, 10/12/2026");

        mais.Click();

        _semanaAberta.Should().Be(Hoje);
    }

    [Fact]
    public void Cor_por_situacao_e_atrasada_vermelha()
    {
        var mes = Mes([
            Atividade("Feita", status: StatusAtividade.Feita),
            Atividade("Atrasada", atrasada: true),
            Atividade("Concluída", status: StatusAtividade.Concluida),
        ]);

        DeDezembro(mes, 10).QuerySelectorAll("a.aj-evento").Select(a => a.ClassName).Should().Equal(
            "aj-evento aj-evento--mes aj-evento--situacao-feita",
            "aj-evento aj-evento--mes aj-evento--situacao-atrasada",
            "aj-evento aj-evento--mes aj-evento--situacao-concluida");
    }

    [Fact]
    public void Selo_e_texto_do_leitor()
    {
        var mes = Mes([Atividade("Contestação", atrasada: true, somenteRevisao: true)]);

        var cartao = DeDezembro(mes, 10).QuerySelector("a.aj-evento")!;
        cartao.QuerySelector(".aj-evento__selo")!.TextContent.Should().Be("Revisão");
        cartao.QuerySelector(".aj-so-leitor")!.TextContent.Should().Be("Em andamento, atrasada, revisão, ");
        cartao.TextContent.Should().EndWith("Contestação");
    }

    [Fact]
    public void Sem_revisao_nao_ha_selo()
    {
        var mes = Mes([Atividade("Contestação")]);

        DeDezembro(mes, 10).QuerySelector(".aj-evento__selo").Should().BeNull();
    }

    [Fact]
    public void Href_leva_a_origem()
    {
        var atividade = Atividade("Contestação");

        var mes = Mes([atividade]);

        DeDezembro(mes, 10).QuerySelector("a.aj-evento")!.GetAttribute("href")
            .Should().Be($"/atividades/{atividade.Id}?de=calendario&visao=mes&data=2026-12-10");
    }

    [Fact]
    public void Ponto_da_concluida_tem_classe_propria()
    {
        var mes = Mes([Atividade("Concluída", status: StatusAtividade.Concluida), Atividade("Atrasada", atrasada: true)]);

        var dia = mes.FindAll("div.aj-so-mobile button.aj-faixa-dias__dia")[10];
        dia.QuerySelectorAll(".aj-ponto-evento").Select(p => p.ClassName).Should().Equal(
            "aj-ponto-evento aj-ponto-evento--situacao-concluida",
            "aj-ponto-evento aj-ponto-evento--situacao-atrasada");
    }

    [Fact]
    public void Grade_compacta_escolhe_o_dia()
    {
        var mes = Mes([]);

        mes.FindAll("div.aj-so-mobile button.aj-faixa-dias__dia")[3].Click();

        _escolhido.Should().Be(new DateOnly(2026, 12, 3));
    }

    [Fact]
    public void Lista_do_dia_no_mobile()
    {
        var mes = Mes([Atividade("A", cliente: "Maria Silva"), Atividade("B"), Atividade("C"), Atividade("Outro dia", Hoje.AddDays(1))]);

        mes.Find("div.aj-so-mobile .aj-dia-escolhido__total").TextContent.Should().Be("3 atividades");
        mes.FindAll("div.aj-so-mobile a.aj-evento--folgado").Should().HaveCount(3);

        var vazio = Mes([], data: "2026-12-11");
        vazio.Find("div.aj-so-mobile .aj-dia-escolhido__total").TextContent.Should().Be("0 atividades");
        vazio.Find("div.aj-so-mobile .aj-estado-lista").TextContent.Should().Contain("Nenhuma atividade com entrega neste dia");
    }

    [Fact]
    public void Carregando()
    {
        var mes = Mes([Atividade("A")], carregando: true);

        mes.Find("div.aj-desktop-tablet p[role=status]").TextContent.Should().Be("Carregando…");
        mes.FindAll("div.aj-desktop-tablet .aj-mes").Should().BeEmpty();
        mes.FindAll("div.aj-so-mobile button.aj-faixa-dias__dia").Should().HaveCount(35);
        mes.FindAll("div.aj-so-mobile .aj-ponto-evento").Should().BeEmpty();
        mes.Find("div.aj-so-mobile p[role=status]").TextContent.Should().Be("Carregando…");
    }
}
