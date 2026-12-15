using AngleSharp.Dom;
using AtividadesJuridicas.Application.Comum;
using AtividadesJuridicas.Application.Relatorios;
using AtividadesJuridicas.Application.Relatorios.Cliente;
using AtividadesJuridicas.Web.Components.Clientes;
using AtividadesJuridicas.Web.Infra;
using Bunit;

namespace AtividadesJuridicas.IntegrationTests;

/// <summary>
/// O diálogo "Gerar relatório" da ficha do cliente (princípio 1 de docs/principios-da-aplicacao.md): o período, a
/// versão e o formato, o resumo do que vai no arquivo e o link do download. O diálogo em si (o showModal, o foco preso)
/// é conferido em <see cref="DialogoInterativoTests"/> e no navegador; o arquivo, em <see cref="RelatorioDoClienteWebTests"/>.
/// </summary>
public class RelatorioDoClienteInterativoTests : TelaInterativa
{
    private static readonly Guid Ana = Guid.Parse("0199a3f2-7c1e-7000-8000-0000000000c1");

    // O diálogo começa em hoje, no fuso do escritório, como a tela calcula.
    private static DateOnly Hoje => DateOnly.FromDateTime(new FusoDoEscritorio("America/Sao_Paulo").ParaLocal(DateTime.UtcNow));

    private static DateOnly InicioDoMes => new(Hoje.Year, Hoje.Month, 1);

    private bool _fechou;
    private bool _negou;

    private static Resultado<Relatorio> Resumo(int atividades = 6, int concluidas = 3, int solicitacoes = 1) =>
        Resultado<Relatorio>.Ok(new Relatorio(
            "Relatório do cliente", "relatorio", OrientacaoDoRelatorio.Paisagem, [],
            [new("Atividades", atividades), new("Concluídas no período", concluidas), new("Solicitações", solicitacoes)],
            [], new DateTime(2026, 12, 14, 10, 0, 0), null));

    private IRenderedComponent<RelatorioDoCliente> Dialogo(bool aberto = true) => Desenhar<RelatorioDoCliente>(p => p
        .Add(d => d.ClienteId, Ana)
        .Add(d => d.NomeDoCliente, "Ana Beatriz Moura")
        .Add(d => d.Aberto, aberto)
        .Add(d => d.AoFechar, () => _fechou = true)
        .Add(d => d.AoNegarAcesso, () => _negou = true));

    private List<ObterRelatorioDoCliente> Consultas => [.. Despachante.Recebidas.OfType<ObterRelatorioDoCliente>()];

    private static string Linha(IRenderedComponent<RelatorioDoCliente> tela) => tela.Find("#relatorio-do-cliente-resumo").TextContent.Trim();

    private static IElement Baixar(IRenderedComponent<RelatorioDoCliente> tela) => tela.FindAll("dialog .aj-dialogo__rodape a").Single();

    private static IElement Opcao(IRenderedComponent<RelatorioDoCliente> tela, string texto) =>
        tela.FindAll("dialog label.aj-opcao").Single(l => l.TextContent.Trim() == texto).QuerySelector("input")!;

    private static string Endereco(DateOnly de, DateOnly ate, string versao, string formato) =>
        $"/relatorios/clientes/{Ana}?de={de:yyyy-MM-dd}&ate={ate:yyyy-MM-dd}&versao={versao}&formato={formato}";

    [Fact]
    public void Abre_com_o_mes_corrente_ate_hoje_versao_do_cliente_pdf_e_o_resumo()
    {
        Despachante.Responde<ObterRelatorioDoCliente, Resultado<Relatorio>>(Resumo());

        var tela = Dialogo();

        tela.Find("dialog#relatorio-do-cliente").GetAttribute("aria-describedby").Should().Be("relatorio-do-cliente-ajuda");
        tela.Find("#relatorio-do-cliente-ajuda").TextContent.Should().Be("Atividades e solicitações de Ana Beatriz Moura num período.");
        tela.Find("#relatorio-de").GetAttribute("value").Should().Be(InicioDoMes.ToString("yyyy-MM-dd"));
        tela.Find("#relatorio-ate").GetAttribute("value").Should().Be(Hoje.ToString("yyyy-MM-dd"));
        Opcao(tela, "Para o cliente").HasAttribute("checked").Should().BeTrue();
        Opcao(tela, "Interna").HasAttribute("checked").Should().BeFalse();
        Opcao(tela, "PDF").HasAttribute("checked").Should().BeTrue();
        Opcao(tela, "Excel").HasAttribute("checked").Should().BeFalse();
        Linha(tela).Should().Be("No arquivo: Atividades 6 · Concluídas no período 3 · Solicitações 1");
        tela.Markup.Should().Contain("O arquivo é gerado na hora do download, com os dados desse momento.")
            .And.NotContain("Versão interna");
        Consultas.Should().Equal(new ObterRelatorioDoCliente(Ana, InicioDoMes, Hoje, VersaoDoRelatorioDoCliente.ParaOCliente));
    }

    [Fact]
    public void Fechado_nao_consulta()
    {
        Despachante.Responde<ObterRelatorioDoCliente, Resultado<Relatorio>>(Resumo());

        var tela = Dialogo(aberto: false);

        tela.FindAll("dialog").Should().BeEmpty();
        Consultas.Should().BeEmpty();
    }

    [Fact]
    public void Baixar_leva_o_periodo_a_versao_e_o_formato_do_resumo()
    {
        Despachante.Responde<ObterRelatorioDoCliente, Resultado<Relatorio>>(Resumo());
        var tela = Dialogo();

        var baixar = Baixar(tela);
        baixar.TextContent.Trim().Should().Be("Baixar");
        baixar.GetAttribute("class").Should().Be("aj-botao aj-botao--primario");
        baixar.HasAttribute("download").Should().BeTrue();
        baixar.GetAttribute("data-enhance-nav").Should().Be("false");
        baixar.GetAttribute("href").Should().Be(Endereco(InicioDoMes, Hoje, "cliente", "pdf"));
        baixar.HasAttribute("aria-disabled").Should().BeFalse();

        Opcao(tela, "Excel").Change("Excel");

        Baixar(tela).GetAttribute("href").Should().Be(Endereco(InicioDoMes, Hoje, "cliente", "excel"));
        Consultas.Should().HaveCount(1, "o formato não muda o resumo");
    }

    [Fact]
    public void Mudar_o_periodo_ou_a_versao_refaz_o_resumo()
    {
        Despachante.Responde<ObterRelatorioDoCliente, Resultado<Relatorio>>(Resumo());
        var tela = Dialogo();
        var de = InicioDoMes.AddMonths(-2);
        var ate = InicioDoMes.AddDays(-1);

        Despachante.Responde<ObterRelatorioDoCliente, Resultado<Relatorio>>(Resumo(atividades: 9));
        tela.Find("#relatorio-de").Change(de.ToString("yyyy-MM-dd"));
        tela.Find("#relatorio-ate").Change(ate.ToString("yyyy-MM-dd"));
        Opcao(tela, "Interna").Change("Interna");

        Consultas.Should().Equal(
            new ObterRelatorioDoCliente(Ana, InicioDoMes, Hoje, VersaoDoRelatorioDoCliente.ParaOCliente),
            new ObterRelatorioDoCliente(Ana, de, Hoje, VersaoDoRelatorioDoCliente.ParaOCliente),
            new ObterRelatorioDoCliente(Ana, de, ate, VersaoDoRelatorioDoCliente.ParaOCliente),
            new ObterRelatorioDoCliente(Ana, de, ate, VersaoDoRelatorioDoCliente.Interna));
        Linha(tela).Should().Be("No arquivo: Atividades 9 · Concluídas no período 3 · Solicitações 1");
        Baixar(tela).GetAttribute("href").Should().Be(Endereco(de, ate, "interna", "pdf"));
    }

    [Fact]
    public void Enquanto_calcula_o_baixar_fica_desligado()
    {
        var resposta = new TaskCompletionSource<Resultado<Relatorio>>();
        Despachante.RespondeDepois<ObterRelatorioDoCliente, Resultado<Relatorio>>(resposta.Task);

        var tela = Dialogo();

        Linha(tela).Should().Be("Calculando…");
        Baixar(tela).HasAttribute("href").Should().BeFalse();
        Baixar(tela).GetAttribute("aria-disabled").Should().Be("true");

        resposta.SetResult(Resumo());

        tela.WaitForAssertion(() => Linha(tela).Should().StartWith("No arquivo:"));
        Baixar(tela).GetAttribute("href").Should().Be(Endereco(InicioDoMes, Hoje, "cliente", "pdf"));
        Baixar(tela).HasAttribute("aria-disabled").Should().BeFalse();
    }

    [Fact]
    public void Resposta_atrasada_e_descartada()
    {
        var velha = new TaskCompletionSource<Resultado<Relatorio>>();
        var nova = new TaskCompletionSource<Resultado<Relatorio>>();
        Despachante.RespondeDepois<ObterRelatorioDoCliente, Resultado<Relatorio>>(velha.Task);
        var tela = Dialogo();
        Despachante.RespondeDepois<ObterRelatorioDoCliente, Resultado<Relatorio>>(nova.Task);
        Opcao(tela, "Interna").Change("Interna");

        nova.SetResult(Resumo(atividades: 12));
        velha.SetResult(Resumo(atividades: 2));

        tela.WaitForAssertion(() => Linha(tela).Should().Be("No arquivo: Atividades 12 · Concluídas no período 3 · Solicitações 1"));
        Baixar(tela).GetAttribute("href").Should().Be(Endereco(InicioDoMes, Hoje, "interna", "pdf"));
    }

    [Fact]
    public void Versao_interna_mostra_o_aviso()
    {
        Despachante.Responde<ObterRelatorioDoCliente, Resultado<Relatorio>>(Resumo());
        var tela = Dialogo();

        Opcao(tela, "Interna").Change("Interna");

        tela.Find("dialog p.aj-aviso--atencao").TextContent.Trim().Should().Be("Versão interna: contém dados que não vão para o cliente.");

        Opcao(tela, "Para o cliente").Change("Para o cliente");

        tela.FindAll("dialog p.aj-aviso--atencao").Should().BeEmpty();
    }

    [Theory]
    [InlineData(RelatorioDoClienteOpcoes.InicioDepoisDoFim)]
    [InlineData(RelatorioDoClienteOpcoes.Grande)]
    public void Erro_de_validacao_aparece_no_aviso_e_preserva_os_campos(string mensagem)
    {
        Despachante.Responde<ObterRelatorioDoCliente, Resultado<Relatorio>>(Resumo());
        var tela = Dialogo();
        var de = Hoje.AddDays(1);
        Despachante.Responde<ObterRelatorioDoCliente, Resultado<Relatorio>>(Resultado<Relatorio>.Falha(TipoErro.Validacao, mensagem));

        tela.Find("#relatorio-de").Change(de.ToString("yyyy-MM-dd"));

        tela.Find("dialog p.aj-aviso--erro").TextContent.Trim().Should().Be(mensagem);
        tela.Find("#relatorio-de").GetAttribute("value").Should().Be(de.ToString("yyyy-MM-dd"));
        tela.Find("#relatorio-ate").GetAttribute("value").Should().Be(Hoje.ToString("yyyy-MM-dd"));
        tela.FindAll("#relatorio-do-cliente-resumo").Should().BeEmpty();
        Baixar(tela).HasAttribute("href").Should().BeFalse();
        Baixar(tela).GetAttribute("aria-disabled").Should().Be("true");

        Despachante.Responde<ObterRelatorioDoCliente, Resultado<Relatorio>>(Resumo());
        tela.Find("#relatorio-de").Change(InicioDoMes.ToString("yyyy-MM-dd"));

        tela.FindAll("dialog p.aj-aviso--erro").Should().BeEmpty();
        Baixar(tela).GetAttribute("href").Should().Be(Endereco(InicioDoMes, Hoje, "cliente", "pdf"));
    }

    [Fact]
    public void Data_apagada_desliga_o_baixar_com_a_mensagem_do_servidor()
    {
        Despachante.Responde<ObterRelatorioDoCliente, Resultado<Relatorio>>(Resumo());
        var tela = Dialogo();
        Despachante.Responde<ObterRelatorioDoCliente, Resultado<Relatorio>>(
            Resultado<Relatorio>.Falha(TipoErro.Validacao, RelatorioDoClienteOpcoes.PeriodoAusente));

        tela.Find("#relatorio-ate").Change("");

        Consultas[^1].Should().Be(new ObterRelatorioDoCliente(Ana, InicioDoMes, null, VersaoDoRelatorioDoCliente.ParaOCliente));
        tela.Find("dialog p.aj-aviso--erro").TextContent.Trim().Should().Be(RelatorioDoClienteOpcoes.PeriodoAusente);
        Baixar(tela).HasAttribute("href").Should().BeFalse();
    }

    [Fact]
    public void Falha_mostra_tentar_de_novo()
    {
        Despachante.Responde<ObterRelatorioDoCliente, Resultado<Relatorio>>(Resultado<Relatorio>.Falha(TipoErro.Conflito, "Falha."));

        var tela = Dialogo();

        var aviso = tela.Find("dialog .aj-aviso--erro");
        aviso.TextContent.Should().Contain("Não foi possível calcular o resumo.");
        Baixar(tela).HasAttribute("href").Should().BeFalse();

        Despachante.Responde<ObterRelatorioDoCliente, Resultado<Relatorio>>(Resumo());
        tela.FindAll("dialog .aj-aviso--erro button").Single(b => b.TextContent == "Tentar de novo").Click();

        tela.FindAll("dialog .aj-aviso--erro").Should().BeEmpty();
        Linha(tela).Should().Be("No arquivo: Atividades 6 · Concluídas no período 3 · Solicitações 1");
        Consultas.Should().HaveCount(2);
        UltimoSeletorFocado().Should().Be("#relatorio-de", "o botão sumiu com o aviso, e o foco vai ao primeiro campo");
    }

    [Fact]
    public void Acesso_negado_encerra()
    {
        Despachante.Responde<ObterRelatorioDoCliente, Resultado<Relatorio>>(
            Resultado<Relatorio>.Falha(TipoErro.AcessoNegado, RelatorioDoClienteOpcoes.AcessoNegado));

        Dialogo();

        _negou.Should().BeTrue();
    }

    [Fact]
    public void Voltar_fecha_e_reabrir_comeca_do_zero()
    {
        Despachante.Responde<ObterRelatorioDoCliente, Resultado<Relatorio>>(Resumo());
        var tela = Dialogo();
        Opcao(tela, "Interna").Change("Interna");
        Opcao(tela, "Excel").Change("Excel");

        tela.FindAll("dialog .aj-dialogo__rodape button").Single(b => b.TextContent == "Voltar").Click();
        _fechou.Should().BeTrue();

        tela.Render(p => p.Add(d => d.Aberto, false));
        tela.Render(p => p.Add(d => d.Aberto, true));

        Opcao(tela, "Para o cliente").HasAttribute("checked").Should().BeTrue();
        Opcao(tela, "PDF").HasAttribute("checked").Should().BeTrue();
        Baixar(tela).GetAttribute("href").Should().Be(Endereco(InicioDoMes, Hoje, "cliente", "pdf"));
        Consultas.Should().HaveCount(3);
    }
}
