using AngleSharp.Dom;
using AtividadesJuridicas.Application.Comum;
using AtividadesJuridicas.Application.Identidade;
using AtividadesJuridicas.Web.Components.Layout;
using AtividadesJuridicas.Web.Components.Pages;
using Bunit;
using Bunit.TestDoubles;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.Extensions.DependencyInjection;

namespace AtividadesJuridicas.IntegrationTests;

/// <summary>
/// Minha senha em diálogo (<see cref="TrocaDeSenha"/>), aberto pelo layout sobre a tela atual: as três senhas, a recusa
/// da senha atual (só ela se esvazia e recebe o foco), as outras recusas (o foco vai ao aviso) e o sucesso, que volta ao
/// login. A abertura pelos links e pelo endereço fica em <see cref="MainLayoutInterativoTests"/>.
/// </summary>
public class MinhaSenhaInterativaTests : TelaInterativa
{
    private const string Ajuda = "Depois de alterar, você entra de novo com a nova senha.";

    private int _fechou;

    private IRenderedComponent<TrocaDeSenha> Troca() =>
        Desenhar<TrocaDeSenha>(p => p.Add(t => t.AoFechar, EventCallback.Factory.Create(this, () => _fechou++)));

    private static IElement Campo(IRenderedComponent<TrocaDeSenha> tela, string rotulo) =>
        tela.FindAll("dialog label.aj-rotulo").Single(l => l.TextContent.TrimStart().StartsWith(rotulo)).QuerySelector("input")!;

    private static void Digitar(IRenderedComponent<TrocaDeSenha> tela, string rotulo, string valor) => Campo(tela, rotulo).Change(valor);

    private static void PreencherTudo(IRenderedComponent<TrocaDeSenha> tela)
    {
        Digitar(tela, "Senha atual", "senha-errada");
        Digitar(tela, "Nova senha", "nova-senha-123");
        Digitar(tela, "Confirme a nova senha", "nova-senha-123");
    }

    private static void Enviar(IRenderedComponent<TrocaDeSenha> tela) => tela.Find("form#formulario-da-senha").Submit();

    private static List<string> Rodape(IRenderedComponent<TrocaDeSenha> tela) =>
        [.. tela.FindAll("dialog .aj-dialogo__rodape button").Select(b => b.TextContent.Trim())];

    [Fact]
    public void Abre_com_titulo_ajuda_e_os_tres_campos()
    {
        var tela = Troca();

        var dialogo = tela.Find("dialog#minha-senha");
        tela.Find("#minha-senha-titulo").TextContent.Should().Be("Minha senha");
        dialogo.GetAttribute("aria-describedby").Should().Be("minha-senha-ajuda");
        var corpo = tela.Find("dialog .aj-dialogo__corpo").Children;
        corpo.Select(c => c.TagName.ToLowerInvariant()).Should().Equal("span", "form");
        corpo[0].ClassName.Should().Be("aj-ajuda");
        corpo[0].Id.Should().Be("minha-senha-ajuda");
        corpo[0].TextContent.Should().Be(Ajuda);
        corpo[1].Id.Should().Be("formulario-da-senha");
        tela.FindAll("dialog input[type=password]").Select(i => i.GetAttribute("autocomplete"))
            .Should().Equal("current-password", "new-password", "new-password");
        tela.FindAll("dialog input").Should().OnlyContain(i => i.ClassName!.StartsWith("aj-campo"));
        Rodape(tela).Should().Equal("Voltar", "Alterar senha");
        tela.Find("dialog button[type=submit]").GetAttribute("form").Should().Be("formulario-da-senha");
        tela.Find("dialog button[type=submit]").ClassName.Should().Be("aj-botao aj-botao--primario");
    }

    [Fact]
    public void Campos_vazios_mostram_as_mensagens_e_nao_enviam()
    {
        var tela = Troca();

        Enviar(tela);

        tela.Markup.Should().Contain("Informe a senha atual.").And.Contain("Informe a nova senha.");
        Digitar(tela, "Nova senha", "nova-senha-123");
        Digitar(tela, "Confirme a nova senha", "outra-senha-123");
        Enviar(tela);
        tela.Markup.Should().Contain("A confirmação não confere com a nova senha.");
        Despachante.Recebidas.OfType<AlterarMinhaSenha>().Should().BeEmpty();
    }

    [Fact]
    public void Senha_atual_recusada_esvazia_so_ela_e_leva_o_foco_a_ela()
    {
        Despachante.Responde<AlterarMinhaSenha, Resultado>(
            Resultado.Falha(TipoErro.Validacao, AlterarMinhaSenha.SenhaAtualNaoConfere));
        var tela = Troca();

        for (var tentativa = 1; tentativa <= 2; tentativa++)
        {
            PreencherTudo(tela);
            var focos = FocosDeElementoPedidos;

            Enviar(tela);

            tela.WaitForAssertion(() => tela.Find("dialog p.aj-aviso--erro").TextContent.Should().Be("A senha atual não confere."));
            Campo(tela, "Senha atual").GetAttribute("value").Should().BeNullOrEmpty();
            Campo(tela, "Nova senha").GetAttribute("value").Should().Be("nova-senha-123");
            Campo(tela, "Confirme a nova senha").GetAttribute("value").Should().Be("nova-senha-123");
            // Primeiro o aviso se revela (e é anunciado); depois o foco passa ao campo, e fica com ele. O bUnit não
            // escreve na marcação a referência de um elemento desenhado de novo: confere pelo Element do InputText.
            var senhaAtual = tela.FindComponents<InputText>()[0].Instance.Element!.Value;
            tela.WaitForAssertion(() => FocosDeElementoPedidos.Should().Be(focos + 2));
            var pedidos = JSInterop.Invocations["Blazor._internal.domWrapper.focus"];
            pedidos[^2].Arguments[0].Should().BeOfType<ElementReference>().Which.Id.Should().NotBe(senhaAtual.Id);
            pedidos[^1].Arguments[0].Should().BeOfType<ElementReference>().Which.Id.Should().Be(senhaAtual.Id);
            tela.Markup.Should().NotContain("Informe a senha atual.", "esvaziar o campo não o marca como inválido");
        }

        Despachante.Recebidas.OfType<AlterarMinhaSenha>().Should().HaveCount(2);
    }

    [Fact]
    public void Outra_recusa_mantem_os_tres_campos_e_leva_o_foco_ao_aviso()
    {
        Despachante.Responde<AlterarMinhaSenha, Resultado>(
            Resultado.Falha(TipoErro.Validacao, "A senha deve ter ao menos 8 caracteres."));
        var tela = Troca();
        PreencherTudo(tela);

        Enviar(tela);

        tela.WaitForAssertion(() => tela.Find("dialog p.aj-aviso--erro").TextContent.Should().Be("A senha deve ter ao menos 8 caracteres."));
        Campo(tela, "Senha atual").GetAttribute("value").Should().Be("senha-errada");
        UltimoFocoPedido().Arguments[0].ShouldBeElementReferenceTo(tela.Find("p.aj-aviso--erro"));
        var focos = FocosDeElementoPedidos;

        Enviar(tela);

        tela.WaitForAssertion(() => FocosDeElementoPedidos.Should().Be(focos + 1));
        UltimoFocoPedido().Arguments[0].ShouldBeElementReferenceTo(tela.Find("p.aj-aviso--erro"));
    }

    [Fact]
    public void Sucesso_vai_ao_login_com_carga_inteira_e_trava()
    {
        Despachante.Responde<AlterarMinhaSenha, Resultado>(Resultado.Ok());
        var tela = Troca();
        PreencherTudo(tela);

        Enviar(tela);

        var navegacao = Services.GetRequiredService<BunitNavigationManager>();
        tela.WaitForAssertion(() => navegacao.History.Should().NotBeEmpty());
        var destino = navegacao.History.First();
        destino.Uri.Should().Be("/conta/entrar?aviso=senha-alterada");
        destino.Options.ForceLoad.Should().BeTrue();
        tela.FindAll("dialog .aj-dialogo__rodape button").Should().OnlyContain(b => b.HasAttribute("disabled"));
        Enviar(tela);
        Despachante.Recebidas.OfType<AlterarMinhaSenha>().Should().ContainSingle()
            .Which.Should().Be(new AlterarMinhaSenha("senha-errada", "nova-senha-123"));
    }

    [Fact]
    public void Durante_o_envio_tudo_trava_e_esc_nao_fecha()
    {
        var resposta = new TaskCompletionSource<Resultado>();
        Despachante.RespondeDepois<AlterarMinhaSenha, Resultado>(resposta.Task);
        var tela = Troca();
        PreencherTudo(tela);

        Enviar(tela);

        tela.FindAll("dialog input[type=password]").Should().HaveCount(3).And.OnlyContain(i => i.HasAttribute("disabled"));
        tela.FindAll("dialog .aj-dialogo__rodape button").Should().OnlyContain(b => b.HasAttribute("disabled"));
        tela.InvokeAsync(() => tela.FindComponent<Dialogo>().Instance.PedirParaFecharAsync());
        _fechou.Should().Be(0);
        tela.InvokeAsync(() => resposta.SetResult(Resultado.Falha(TipoErro.Validacao, "Não deu.")));
        tela.WaitForAssertion(() => tela.FindAll("dialog input[type=password]").Should().OnlyContain(i => !i.HasAttribute("disabled")));
    }

    [Theory]
    [InlineData("Voltar")]
    [InlineData("Fechar")]
    [InlineData("Esc")]
    public void Voltar_fechar_e_esc_pedem_para_fechar(string como)
    {
        var tela = Troca();

        switch (como)
        {
            case "Voltar":
                tela.FindAll("dialog .aj-dialogo__rodape button").Single(b => b.TextContent == "Voltar").Click();
                break;
            case "Fechar":
                tela.Find("dialog button[aria-label='Fechar']").Click();
                break;
            default:
                tela.InvokeAsync(() => tela.FindComponent<Dialogo>().Instance.PedirParaFecharAsync());
                break;
        }

        _fechou.Should().Be(1);
        Despachante.Recebidas.OfType<AlterarMinhaSenha>().Should().BeEmpty();
    }

    [Fact]
    public void Endereco_antigo_vai_ao_inicio_com_o_pedido()
    {
        var navegacao = Services.GetRequiredService<BunitNavigationManager>();
        navegacao.NavigateTo("/minha-senha");

        Desenhar<MinhaSenha>();

        var destino = navegacao.History.First();
        destino.Uri.Should().Be("/?abrir=minha-senha");
        destino.Options.ReplaceHistoryEntry.Should().BeTrue();
        Despachante.Recebidas.Should().BeEmpty();
    }
}
