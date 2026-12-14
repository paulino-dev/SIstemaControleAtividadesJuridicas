using AtividadesJuridicas.Web.Components.Layout;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;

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

    [Fact]
    public void Esc_e_o_botao_de_fechar_pedem_para_fechar()
    {
        var dialogo = Dialogo();

        dialogo.Find("dialog").KeyDown(new KeyboardEventArgs { Key = "Escape" });
        _pedidosDeFechar.Should().Be(1);

        dialogo.Find("dialog").KeyDown(new KeyboardEventArgs { Key = "Enter" });
        _pedidosDeFechar.Should().Be(1, "só o Esc fecha");

        dialogo.Find("button[aria-label='Fechar']").Click();
        _pedidosDeFechar.Should().Be(2);
    }

    [Fact]
    public void Ocupado_nao_fecha()
    {
        var dialogo = Dialogo(ocupado: true);

        dialogo.Find("dialog").KeyDown(new KeyboardEventArgs { Key = "Escape" });

        _pedidosDeFechar.Should().Be(0);
        dialogo.Find("button[aria-label='Fechar']").HasAttribute("disabled").Should().BeTrue();
    }
}
