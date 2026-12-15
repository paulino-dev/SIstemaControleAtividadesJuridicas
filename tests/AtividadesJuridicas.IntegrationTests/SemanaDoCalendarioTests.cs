using AtividadesJuridicas.Application.Atividades;
using AtividadesJuridicas.Domain.Atividades;
using AtividadesJuridicas.Web.Components.Atividades;
using Bunit;

namespace AtividadesJuridicas.IntegrationTests;

/// <summary>
/// A Semana do calendário de atividades: sete colunas no desktop e uma seção por dia no tablet e no mobile, com o título
/// do dia focável pelo "+N" do Mês. A semana de 28/12/2026 cruza o ano.
/// </summary>
public class SemanaDoCalendarioTests : TelaInterativa
{
    private static readonly DateOnly Hoje = new(2026, 12, 30);

    private IRenderedComponent<SemanaDoCalendario> Semana(IReadOnlyList<AtividadeNoCalendario> atividades) =>
        Desenhar<SemanaDoCalendario>(p => p
            .Add(c => c.Periodo, PeriodoDoCalendario.Ler("semana", "2026-12-30", Hoje))
            .Add(c => c.Atividades, atividades)
            .Add(c => c.Hoje, Hoje));

    [Fact]
    public void Sete_dias_que_cruzam_meses()
    {
        var semana = Semana([]);

        semana.FindAll("div.aj-so-desktop h2.aj-semana__cabeca .aj-semana__numero").Select(n => n.TextContent)
            .Should().Equal("28", "29", "30", "31", "01", "02", "03");
        semana.FindAll("div.aj-tablet-mobile h2.aj-secao-dia__cabeca").Should().HaveCount(7);
    }

    [Fact]
    public void Titulo_do_dia_focavel()
    {
        var semana = Semana([]);

        string[] dias = ["2026-12-28", "2026-12-29", "2026-12-30", "2026-12-31", "2027-01-01", "2027-01-02", "2027-01-03"];
        foreach (var seletor in new[] { "h2.aj-semana__cabeca", "h2.aj-secao-dia__cabeca" })
        {
            var titulos = semana.FindAll(seletor);
            titulos.Should().OnlyContain(t => t.GetAttribute("tabindex") == "-1");
            titulos.Select(t => t.GetAttribute("data-dia")).Should().Equal(dias);
        }

        SemanaDoCalendario.SeletorDoDia(new DateOnly(2026, 12, 10)).Should().Be("[data-dia=\"2026-12-10\"]");
    }

    [Fact]
    public void Dia_vazio()
    {
        var semana = Semana([MesDoCalendarioTests.Atividade("Só na quarta", Hoje)]);

        semana.FindAll("div.aj-so-desktop p.aj-semana__vazio").Should().HaveCount(6)
            .And.OnlyContain(p => p.TextContent == "Sem atividades");
        semana.FindAll("div.aj-tablet-mobile p.aj-secao-dia__vazio").Should().HaveCount(6)
            .And.OnlyContain(p => p.TextContent == "Sem atividades");
    }

    [Fact]
    public void Cartao_coluna_e_folgado()
    {
        var atividade = MesDoCalendarioTests.Atividade(
            "Contestação", Hoje, atrasada: true, somenteRevisao: true, cliente: "Maria Silva", responsaveis: ["Ana", "Pedro"]);

        var semana = Semana([atividade]);

        foreach (var (onde, forma) in new[] { ("div.aj-so-desktop", "coluna"), ("div.aj-tablet-mobile", "folgado") })
        {
            var cartao = semana.Find($"{onde} a.aj-evento");
            cartao.ClassName.Should().Be($"aj-evento aj-evento--{forma} aj-evento--situacao-atrasada");
            cartao.QuerySelector(".aj-evento__tipo")!.TextContent.Should().Be("Em andamento · atrasada");
            cartao.QuerySelector(".aj-evento__selo")!.TextContent.Should().Be("Revisão");
            cartao.QuerySelector(".aj-evento__titulo")!.TextContent.Should().Be("Contestação");
            cartao.QuerySelectorAll(".aj-evento__meta").Select(m => m.TextContent).Should().Equal("Maria Silva", "Ana, Pedro");
            cartao.QuerySelector(".aj-evento__hora").Should().BeNull();
            cartao.GetAttribute("href").Should().Be($"/atividades/{atividade.Id}?de=calendario&visao=semana&data=2026-12-30");
        }
    }

    [Fact]
    public void Situacao_sem_atraso_e_sem_cliente()
    {
        var semana = Semana([MesDoCalendarioTests.Atividade("Parecer", Hoje, StatusAtividade.Suspensa)]);

        var cartao = semana.Find("div.aj-so-desktop a.aj-evento");
        cartao.QuerySelector(".aj-evento__tipo")!.TextContent.Should().Be("Suspensa");
        cartao.QuerySelectorAll(".aj-evento__meta").Should().BeEmpty();
        cartao.QuerySelector(".aj-evento__selo").Should().BeNull();
    }
}
