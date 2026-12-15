using AtividadesJuridicas.Web.Components.Layout;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace AtividadesJuridicas.IntegrationTests;

/// <summary>
/// O diálogo do design system (<c>aj-dialogo</c>): um <c>&lt;dialog&gt;</c> aberto pelo módulo com <c>showModal()</c>,
/// que deixa o resto da página inerte e prende o foco. O bUnit não executa o JavaScript: o teste confere a marcação, o
/// pedido ao módulo e os pedidos de fechar (Esc e o botão de fechar). O foco no primeiro campo e o foco preso ficam para
/// a conferência no navegador.
/// </summary>
public class DialogoInterativoTests : TelaInterativa
{
    private const string Modulo = "./Components/Layout/Dialogo.razor.js";

    private readonly BunitJSModuleInterop _modulo;
    private int _pedidosDeFechar;

    public DialogoInterativoTests() => _modulo = JSInterop.SetupModule(Modulo);

    private IRenderedComponent<Dialogo> Dialogo(bool aberto = true, bool ocupado = false) =>
        Desenhar<Dialogo>(p => p
            .Add(d => d.Id, "suspender")
            .Add(d => d.Titulo, "Suspender atividade")
            .Add(d => d.Aberto, aberto)
            .Add(d => d.Ocupado, ocupado)
            .Add(d => d.AoFechar, EventCallback.Factory.Create(this, () => _pedidosDeFechar++))
            .AddChildContent("<label class=\"aj-rotulo\">Motivo<textarea class=\"aj-campo\"></textarea></label>")
            .Add(d => d.Rodape, (RenderFragment)(b => b.AddMarkupContent(0,
                "<button type=\"button\" class=\"aj-botao aj-botao--secundario\">Voltar</button>"))));

    [Fact]
    public void Fechado_nao_desenha_nada()
    {
        var dialogo = Dialogo(aberto: false);

        dialogo.Markup.Trim().Should().BeEmpty();
        _modulo.Invocations["abrir"].Should().BeEmpty();
    }

    [Fact]
    public void Aberto_tem_o_titulo_como_nome_e_as_tres_partes()
    {
        var dialogo = Dialogo();

        var caixa = dialogo.Find("dialog.aj-dialogo");
        caixa.Id.Should().Be("suspender");
        caixa.GetAttribute("aria-modal").Should().Be("true");
        caixa.GetAttribute("aria-labelledby").Should().Be("suspender-titulo");
        dialogo.Find(".aj-dialogo__cabeca h2.aj-dialogo__titulo#suspender-titulo").TextContent.Should().Be("Suspender atividade");
        dialogo.Find(".aj-dialogo__cabeca button[aria-label='Fechar']").ClassName.Should().Be("aj-botao aj-botao--fantasma aj-botao--icone");
        dialogo.Find(".aj-dialogo__corpo textarea").Should().NotBeNull();
        dialogo.Find(".aj-dialogo__rodape button").TextContent.Should().Be("Voltar");
    }

    [Fact]
    public void Sem_descricao_nao_tem_aria_describedby()
    {
        var dialogo = Dialogo();

        dialogo.Find("dialog").HasAttribute("aria-describedby").Should().BeFalse();
    }

    [Fact]
    public void DescritoPor_aponta_a_descricao_do_dialogo()
    {
        var dialogo = Desenhar<Dialogo>(p => p
            .Add(d => d.Id, "suspender")
            .Add(d => d.Titulo, "Suspender atividade")
            .Add(d => d.Aberto, true)
            .Add(d => d.DescritoPor, "suspender-ajuda")
            .AddChildContent("<span class=\"aj-ajuda\" id=\"suspender-ajuda\">Petição inicial</span>"));

        dialogo.Find("dialog").GetAttribute("aria-describedby").Should().Be("suspender-ajuda");
    }

    [Fact]
    public void Abrir_pede_ao_modulo_uma_vez()
    {
        var dialogo = Dialogo();

        _modulo.Invocations["abrir"].Should().ContainSingle()
            .Which.Arguments[0].ShouldBeElementReferenceTo(dialogo.Find("dialog"));

        dialogo.Render();

        _modulo.Invocations["abrir"].Should().ContainSingle("desenhar de novo com o diálogo aberto não o abre outra vez");
    }

    [Fact]
    public void Fechar_e_abrir_de_novo_pede_ao_modulo_outra_vez()
    {
        var dialogo = Dialogo();

        dialogo.Render(p => p.Add(d => d.Aberto, false));
        dialogo.FindAll("dialog").Should().BeEmpty();
        dialogo.Render(p => p.Add(d => d.Aberto, true));

        _modulo.Invocations["abrir"].Should().HaveCount(2);
    }

    // O Esc (e o voltar do Android) chega ao componente pelo cancel do <dialog>, que o módulo recusa e repassa ao .NET
    // (PedirParaFechar), com o foco em qualquer lugar da caixa ou fora dela. O bUnit não dispara o cancel: o teste chama
    // o que o módulo chamaria.
    [Fact]
    public void O_cancel_do_navegador_e_o_botao_de_fechar_pedem_para_fechar()
    {
        var dialogo = Dialogo();

        dialogo.InvokeAsync(() => dialogo.Instance.PedirParaFecharAsync());
        _pedidosDeFechar.Should().Be(1);

        dialogo.Find("button[aria-label='Fechar']").Click();
        _pedidosDeFechar.Should().Be(2);
    }

    [Fact]
    public void O_modulo_recebe_o_componente_para_avisar_o_cancel_e_o_close()
    {
        Dialogo();

        _modulo.Invocations["abrir"].Should().ContainSingle()
            .Which.Arguments[1].Should().BeOfType<DotNetObjectReference<Dialogo>>();
    }

    [Fact]
    public void Ocupado_nao_fecha()
    {
        var dialogo = Dialogo(ocupado: true);

        dialogo.InvokeAsync(() => dialogo.Instance.PedirParaFecharAsync());

        _pedidosDeFechar.Should().Be(0);
        dialogo.Find("button[aria-label='Fechar']").HasAttribute("disabled").Should().BeTrue();
    }

    // O navegador fechou a caixa sozinho (o Esc repetido sem outro gesto no meio, que ele não deixa recusar). O cancel
    // que vem antes já pediu para fechar, e quem usa fechou se podia: se o diálogo ainda está aberto (uma ação em curso,
    // ou quem usa recusou fechar), a caixa volta a abrir. Nunca fica "aberto" sem aparecer.
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Fechado_pelo_navegador_ainda_aberto_volta_a_abrir(bool ocupado)
    {
        var dialogo = Dialogo(ocupado: ocupado);

        dialogo.InvokeAsync(() => dialogo.Instance.FechouPeloNavegadorAsync());

        _pedidosDeFechar.Should().Be(0);
        _modulo.Invocations["reabrir"].Should().ContainSingle()
            .Which.Arguments[0].ShouldBeElementReferenceTo(dialogo.Find("dialog"));
    }

    [Fact]
    public void Fechado_pelo_navegador_depois_de_fechar_nao_faz_nada()
    {
        var dialogo = Dialogo();
        dialogo.Render(p => p.Add(d => d.Aberto, false));

        dialogo.InvokeAsync(() => dialogo.Instance.FechouPeloNavegadorAsync());

        _pedidosDeFechar.Should().Be(0);
        _modulo.Invocations["reabrir"].Should().BeEmpty();
    }

    // O "voltar" do aparelho ou do navegador fecha só o diálogo: ao abrir, o módulo empilha uma entrada no histórico
    // (mesma URL); o voltar a consome e o módulo pergunta ao .NET se fechou (VoltouPeloHistorico). Fechado de outro jeito
    // (Voltar, Esc, gravou), o .NET pede ao módulo para tirar a entrada (soltar), sem sair da tela.
    [Fact]
    public async Task O_voltar_do_historico_fecha_o_dialogo()
    {
        var dialogo = Dialogo();

        var fechou = await dialogo.InvokeAsync(() => dialogo.Instance.VoltouPeloHistoricoAsync());

        fechou.Should().BeTrue();
        _pedidosDeFechar.Should().Be(1);
    }

    [Fact]
    public async Task O_voltar_do_historico_com_acao_em_curso_nao_fecha_e_a_entrada_volta()
    {
        var dialogo = Dialogo(ocupado: true);

        var fechou = await dialogo.InvokeAsync(() => dialogo.Instance.VoltouPeloHistoricoAsync());

        fechou.Should().BeFalse("o módulo repõe a entrada do histórico");
        _pedidosDeFechar.Should().Be(0);
    }

    [Fact]
    public async Task O_voltar_do_historico_depois_de_fechar_nao_faz_nada()
    {
        var dialogo = Dialogo();
        dialogo.Render(p => p.Add(d => d.Aberto, false));

        var fechou = await dialogo.InvokeAsync(() => dialogo.Instance.VoltouPeloHistoricoAsync());

        fechou.Should().BeTrue("não há entrada a repor");
        _pedidosDeFechar.Should().Be(0);
    }

    [Fact]
    public void Fechar_pede_ao_modulo_para_tirar_a_entrada_do_historico()
    {
        var dialogo = Dialogo();
        _modulo.Invocations["soltar"].Should().BeEmpty();

        dialogo.Render(p => p.Add(d => d.Aberto, false));
        dialogo.Render();

        _modulo.Invocations["soltar"].Should().ContainSingle("só na passagem de aberto para fechado");
    }

    // Cada abertura leva uma marca própria, e o soltar leva a marca de quem abriu: com dois diálogos na tela, fechar um
    // não mexe na entrada do outro.
    [Fact]
    public void Soltar_leva_a_marca_da_abertura()
    {
        var dialogo = Dialogo();
        dialogo.Render(p => p.Add(d => d.Aberto, false));
        dialogo.Render(p => p.Add(d => d.Aberto, true));
        dialogo.Render(p => p.Add(d => d.Aberto, false));

        var marcas = _modulo.Invocations["abrir"].Select(i => i.Arguments[2]).ToList();
        marcas.Should().HaveCount(2).And.OnlyHaveUniqueItems().And.AllBeOfType<string>();
        _modulo.Invocations["soltar"].Select(i => i.Arguments[0]).Should().Equal(marcas);
    }

    // Com uma ação em curso, o módulo repõe a entrada do histórico na hora, sem esperar o .NET: dois toques rápidos no
    // voltar não tiram a pessoa da tela. Para isso ele sabe do Ocupado desde a abertura e a cada mudança.
    [Fact]
    public void O_modulo_sabe_da_acao_em_curso()
    {
        var dialogo = Dialogo();
        var abertura = _modulo.Invocations["abrir"].Single();
        abertura.Arguments[3].Should().Be(false);

        dialogo.Render(p => p.Add(d => d.Ocupado, true));
        dialogo.Render(p => p.Add(d => d.Ocupado, true));
        dialogo.Render(p => p.Add(d => d.Ocupado, false));

        _modulo.Invocations["ocupar"].Select(i => (i.Arguments[0], i.Arguments[1])).Should().Equal(
            (abertura.Arguments[2], true), (abertura.Arguments[2], false));
    }

    [Fact]
    public void Aberto_ja_ocupado_avisa_na_abertura()
    {
        Dialogo(ocupado: true);

        _modulo.Invocations["abrir"].Single().Arguments[3].Should().Be(true);
        _modulo.Invocations["ocupar"].Should().BeEmpty();
    }

    [Fact]
    public async Task Descartado_aberto_tira_a_entrada_do_historico()
    {
        Dialogo();

        await DisposeComponentsAsync();

        _modulo.Invocations["soltar"].Should().ContainSingle()
            .Which.Arguments[0].Should().Be(_modulo.Invocations["abrir"].Single().Arguments[2]);
    }

    [Fact]
    public async Task Descartado_fechado_nao_mexe_no_historico()
    {
        Dialogo(aberto: false);

        await DisposeComponentsAsync();

        _modulo.Invocations["soltar"].Should().BeEmpty();
    }

    [Fact]
    public void Teclar_no_dialogo_nao_vai_ao_circuito()
    {
        var dialogo = Dialogo();

        dialogo.Find("dialog").HasAttribute("blazor:onkeydown").Should().BeFalse();
    }
}
