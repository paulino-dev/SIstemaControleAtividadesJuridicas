using AtividadesJuridicas.Application.Atividades;
using AtividadesJuridicas.Application.Comum;
using AtividadesJuridicas.Application.Identidade;
using AtividadesJuridicas.Web.Components.Pages;
using AtividadesJuridicas.Web.Components.Produtores;
using AtividadesJuridicas.Web.Infra;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;

namespace AtividadesJuridicas.IntegrationTests;

/// <summary>
/// A tela do produtor com respostas combinadas: a falha da primeira carga, a falha e o acesso retirado na troca de mês,
/// e a troca de produtor na mesma instância da página.
/// </summary>
public class ProdutorFichaInterativaTests : TelaInterativa
{
    private static readonly Guid Beatriz = Guid.Parse("0199a3f2-7c1e-7000-8000-0000000000b1");
    private static readonly Guid Otavio = Guid.Parse("0199a3f2-7c1e-7000-8000-0000000000b2");

    private static DateOnly Hoje() =>
        DateOnly.FromDateTime(new FusoDoEscritorio("America/Sao_Paulo").ParaLocal(DateTime.UtcNow));

    /// <summary>A chave do mês anterior ao corrente, que o seletor oferece (a primeira conclusão é de três meses atrás).</summary>
    private static string MesAnterior => RotulosDeProdutividade.Chave(RotulosDeProdutividade.MesDe(Hoje()).AddMonths(-1));

    private static ProdutividadeDoProdutor Produtividade(Guid id, string nome) => new(
        id, nome, "Advogados", "AL 00001", true,
        [
            new GrupoDeComplexidade(1, [new AtividadeRealizada(Guid.NewGuid(), "Petição inicial", 1, DateTime.UtcNow, "Joana Figueiredo")]),
            new GrupoDeComplexidade(2, []),
            new GrupoDeComplexidade(3, []),
        ],
        DateTime.UtcNow.AddMonths(-3));

    private static Resultado<ProdutividadeDoProdutor> Ok(Guid id, string nome) =>
        Resultado<ProdutividadeDoProdutor>.Ok(Produtividade(id, nome));

    private static Resultado<ProdutividadeDoProdutor> Falha(TipoErro erro, string mensagem) =>
        Resultado<ProdutividadeDoProdutor>.Falha(erro, mensagem);

    private void Responder(Resultado<ProdutividadeDoProdutor> resposta) => Despachante
        .Responde<ObterMeuAcesso, UsuarioAutenticado?>(AtorDaDiretoria)
        .Responde<ObterProdutividadeDoProdutor, Resultado<ProdutividadeDoProdutor>>(resposta);

    private IRenderedComponent<ProdutorFicha> Tela(Guid id) => Desenhar<ProdutorFicha>(p => p.Add(t => t.Id, id));

    [Fact]
    public void Falha_na_primeira_carga_mostra_tentar_de_novo()
    {
        Responder(Falha(TipoErro.Validacao, "Falha de teste."));

        var tela = Tela(Beatriz);

        tela.Markup.Should().Contain("Falha de teste.").And.Contain(">Tentar de novo</button>")
            .And.Contain("<h1 class=\"aj-titulo\">Produtor</h1>").And.NotContain("aj-blocos");

        Responder(Ok(Beatriz, "Beatriz Lins"));
        tela.FindAll("button").Single(b => b.TextContent == "Tentar de novo").Click();

        tela.WaitForAssertion(() => tela.Markup.Should().Contain("<h1 class=\"aj-titulo\">Beatriz Lins</h1>")
            .And.Contain("aj-blocos").And.NotContain("Falha de teste."));
    }

    [Fact]
    public void Falha_na_troca_de_mes_mantem_o_cabecalho()
    {
        Responder(Ok(Beatriz, "Beatriz Lins"));
        var tela = Tela(Beatriz);
        tela.Markup.Should().Contain("aj-blocos");

        Responder(Falha(TipoErro.Validacao, "Falha de teste."));
        tela.Find("#mes-desktop").Change(MesAnterior);

        tela.WaitForAssertion(() => tela.Markup.Should().Contain("<h1 class=\"aj-titulo\">Beatriz Lins</h1>")
            .And.Contain("Falha de teste.").And.Contain(">Tentar de novo</button>").And.NotContain("aj-blocos"));
        Services.GetRequiredService<NavigationManager>().Uri.Should().EndWith($"/produtores/{Beatriz}?mes={MesAnterior}");
    }

    [Fact]
    public void Troca_de_mes_desabilita_os_seletores_e_tira_os_numeros_ate_a_resposta()
    {
        Responder(Ok(Beatriz, "Beatriz Lins"));
        var tela = Tela(Beatriz);
        var pendente = new TaskCompletionSource<Resultado<ProdutividadeDoProdutor>>();
        Despachante.RespondeDepois<ObterProdutividadeDoProdutor, Resultado<ProdutividadeDoProdutor>>(pendente.Task);

        tela.Find("#mes-desktop").Change(MesAnterior);

        tela.Markup.Should().Contain("<h1 class=\"aj-titulo\">Beatriz Lins</h1>").And.NotContain("aj-blocos");
        tela.Find("#mes-desktop").HasAttribute("disabled").Should().BeTrue();
        tela.Find("#mes-mobile").HasAttribute("disabled").Should().BeTrue();

        pendente.SetResult(Ok(Beatriz, "Beatriz Lins"));

        tela.WaitForAssertion(() => tela.Markup.Should().Contain("aj-blocos"));
        tela.Find("#mes-desktop").HasAttribute("disabled").Should().BeFalse();
        tela.Find("#mes-desktop").GetAttribute("value").Should().Be(MesAnterior);
    }

    [Fact]
    public void Acesso_retirado_na_troca_de_mes_encerra_a_tela()
    {
        Responder(Ok(Beatriz, "Beatriz Lins"));
        var tela = Tela(Beatriz);

        Responder(Falha(TipoErro.AcessoNegado, "Acesso negado."));
        tela.Find("#mes-mobile").Change(MesAnterior);

        tela.WaitForAssertion(() => tela.Markup.Should().Contain("Acesso negado.")
            .And.NotContain("Beatriz Lins").And.NotContain("aj-blocos").And.NotContain("<select"));
    }

    [Fact]
    public void Troca_de_produtor_esquece_o_anterior_e_descarta_a_resposta_atrasada()
    {
        var daBeatriz = new TaskCompletionSource<Resultado<ProdutividadeDoProdutor>>();
        var doOtavio = new TaskCompletionSource<Resultado<ProdutividadeDoProdutor>>();
        Despachante.Responde<ObterMeuAcesso, UsuarioAutenticado?>(AtorDaDiretoria)
            .RespondeDepois<ObterProdutividadeDoProdutor, Resultado<ProdutividadeDoProdutor>>(daBeatriz.Task);
        var tela = Tela(Beatriz);
        tela.Markup.Should().Contain("Carregando…");

        Despachante.RespondeDepois<ObterProdutividadeDoProdutor, Resultado<ProdutividadeDoProdutor>>(doOtavio.Task);
        tela.Render(p => p.Add(t => t.Id, Otavio));
        doOtavio.SetResult(Ok(Otavio, "Otávio Brandão"));
        tela.WaitForAssertion(() => tela.Markup.Should().Contain("<h1 class=\"aj-titulo\">Otávio Brandão</h1>"));

        daBeatriz.SetResult(Ok(Beatriz, "Beatriz Lins"));

        tela.WaitForAssertion(() => tela.Markup.Should().Contain("<h1 class=\"aj-titulo\">Otávio Brandão</h1>")
            .And.NotContain("Beatriz Lins"));
    }

    [Fact]
    public void Troca_de_produtor_nao_mostra_o_anterior_enquanto_carrega()
    {
        Responder(Ok(Beatriz, "Beatriz Lins"));
        var tela = Tela(Beatriz);
        tela.Markup.Should().Contain("Beatriz Lins");

        var doOtavio = new TaskCompletionSource<Resultado<ProdutividadeDoProdutor>>();
        Despachante.RespondeDepois<ObterProdutividadeDoProdutor, Resultado<ProdutividadeDoProdutor>>(doOtavio.Task);
        tela.Render(p => p.Add(t => t.Id, Otavio));

        tela.Markup.Should().Contain("Carregando…").And.NotContain("Beatriz Lins").And.NotContain("aj-blocos");
        doOtavio.SetResult(Ok(Otavio, "Otávio Brandão"));
    }

    // ---- Exportar (PDF e Excel) ----

    private static string Exportacao(Guid id, string mes, string formato) =>
        $"/relatorios/produtividade/{id}?mes={mes}&amp;formato={formato}";

    [Fact]
    public void Falha_na_consulta_nao_oferece_exportar()
    {
        Responder(Falha(TipoErro.Validacao, "Falha de teste."));
        var tela = Tela(Beatriz);

        tela.Markup.Should().Contain("Falha de teste.").And.NotContain("/relatorios/").And.NotContain("Exportar relatório");

        Responder(Ok(Beatriz, "Beatriz Lins"));
        tela.FindAll("button").Single(b => b.TextContent == "Tentar de novo").Click();

        var corrente = RotulosDeProdutividade.Chave(RotulosDeProdutividade.MesDe(Hoje()));
        tela.WaitForAssertion(() => tela.Markup.Should().Contain(Exportacao(Beatriz, corrente, "pdf"))
            .And.Contain(Exportacao(Beatriz, corrente, "excel")));
    }

    [Fact]
    public void Troca_de_mes_tira_os_links_ate_a_resposta_e_leva_o_mes_novo()
    {
        Responder(Ok(Beatriz, "Beatriz Lins"));
        var tela = Tela(Beatriz);
        var pendente = new TaskCompletionSource<Resultado<ProdutividadeDoProdutor>>();
        Despachante.RespondeDepois<ObterProdutividadeDoProdutor, Resultado<ProdutividadeDoProdutor>>(pendente.Task);

        tela.Find("#mes-desktop").Change(MesAnterior);

        // Enquanto o mês novo carrega, nenhum link: o arquivo nunca é de um mês diferente do que está na tela.
        tela.Markup.Should().NotContain("/relatorios/");

        pendente.SetResult(Ok(Beatriz, "Beatriz Lins"));

        tela.WaitForAssertion(() => tela.Markup.Should().Contain(Exportacao(Beatriz, MesAnterior, "pdf"))
            .And.Contain(Exportacao(Beatriz, MesAnterior, "excel")));
    }
}
