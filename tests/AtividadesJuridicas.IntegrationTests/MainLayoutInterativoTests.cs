using System.Reflection;
using AtividadesJuridicas.Application.Comum;
using AtividadesJuridicas.Application.Identidade;
using AtividadesJuridicas.Application.Lembretes;
using AtividadesJuridicas.Domain.Identidade;
using AtividadesJuridicas.Web.Components.Atividades;
using AtividadesJuridicas.Web.Components.Layout;
using AtividadesJuridicas.Web.Infra;
using Bunit;
using Bunit.TestDoubles;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.JSInterop;

namespace AtividadesJuridicas.IntegrationTests;

/// <summary>
/// O layout desenhado no bUnit: o menu aberto por "Mais" (o resto inerte, o foco para dentro e de volta, Esc), o
/// "Exibir/Esconder menu" levando o foco ao par, o botão flutuante no fim do conteúdo, o ator que a
/// pré-renderização entrega ao circuito e o nome inteiro no bloco do usuário. O foco é conferido pelo pedido (a
/// chamada ao módulo de foco com o seletor); que ele chega, a contenção do Tab e a aparência ficam para o navegador.
/// </summary>
public class MainLayoutInterativoTests : TelaInterativa
{
    // O módulo do próprio layout: a vigia que fecha o menu aberto quando a janela chega ao desktop.
    private const string ModuloDoLayout = "./Components/Layout/MainLayout.razor.js";

    // A chave com que o layout grava o ator no estado que a pré-renderização entrega ao circuito.
    private const string ChaveDoAtor = "ator-do-layout";

    // Os seletores que o layout pede ao módulo de foco (o primeiro visível que casa).
    private const string PrimeiroItem = "#menu-principal .aj-menu__item";
    private const string Mais = "button[aria-controls=\"menu-principal\"]";
    private const string ExibirMenu = ".aj-exibir-menu > button, .aj-cabecalho__menu > button";
    private const string EsconderMenu = ".aj-menu__esconder";

    private readonly BunitJSModuleInterop _moduloDoLayout;
    private readonly BunitJSModuleInterop _moduloDoDialogo;
    private readonly BunitPersistentComponentState _estado;

    public MainLayoutInterativoTests()
    {
        Services.AddSingleton<AntiforgeryStateProvider>(new SemAntiforgery());
        AddAuthorization().SetAuthorized("Diana Diretora");
        _estado = AddBunitPersistentComponentState();
        _moduloDoLayout = JSInterop.SetupModule(ModuloDoLayout);
        _moduloDoDialogo = JSInterop.SetupModule("./Components/Layout/Dialogo.razor.js");
        // O ator do circuito, quando o layout consulta. O teste que precisa de outro combina antes de desenhar.
        Despachante.Responde<ObterMeuAcesso, UsuarioAutenticado?>(AtorDaDiretoria);
    }

    private static readonly RenderFragment Conteudo = b =>
        b.AddMarkupContent(0, "<section class=\"aj-painel\"><h1 class=\"aj-titulo\">Clientes</h1></section>");

    // Uma tela com cabeçalho de verdade: o "Exibir menu" da linha do título e o botão flutuante.
    private static readonly RenderFragment TelaComCabecalho = b =>
    {
        b.OpenComponent<CabecalhoDePagina>(0);
        b.AddComponentParameter(1, nameof(CabecalhoDePagina.Titulo), "Clientes");
        b.AddComponentParameter(2, nameof(CabecalhoDePagina.Acao), "Novo cliente");
        b.AddComponentParameter(3, nameof(CabecalhoDePagina.AcaoHref), "/clientes/novo");
        b.CloseComponent();
        b.AddMarkupContent(4, "<section class=\"aj-painel\"><p class=\"aj-ajuda\">A lista de clientes.</p></section>");
    };

    private NavigationManager Navegacao => Services.GetRequiredService<NavigationManager>();

    private IRenderedComponent<MainLayout> Layout(string endereco, RenderFragment? corpo = null)
    {
        Navegacao.NavigateTo(endereco);
        return Desenhar<MainLayout>(p => p.Add(l => l.Body, corpo ?? Conteudo));
    }

    private static void AbrirPeloMais(IRenderedComponent<MainLayout> tela, string barra = ".aj-trilho") =>
        tela.Find($"{barra} button[aria-controls='menu-principal']").Click();

    private static bool Inerte(IRenderedComponent<MainLayout> tela, string seletor) => tela.Find(seletor).HasAttribute("inert");

    // ---- Menu aberto por "Mais" (tablet e mobile) ----

    [Fact]
    public void Menu_fechado_nao_deixa_nada_inerte_nem_pede_foco()
    {
        var tela = Layout("/clientes");

        tela.Find("main.aj-app__conteudo h1").TextContent.Should().Be("Clientes");
        Inerte(tela, "aside.aj-menu").Should().BeFalse();
        Inerte(tela, "nav.aj-trilho").Should().BeFalse();
        Inerte(tela, "div.aj-app__coluna").Should().BeFalse();
        Inerte(tela, "nav.aj-nav-inferior").Should().BeFalse();
        SeletoresFocados.Should().BeEmpty();
    }

    [Theory]
    [InlineData(".aj-trilho")]
    [InlineData(".aj-nav-inferior")]
    public void Abrir_pelo_mais_deixa_o_resto_inerte_e_pede_o_foco_ao_primeiro_item_do_menu(string barra)
    {
        var tela = Layout("/clientes");

        AbrirPeloMais(tela, barra);

        tela.Find("div.aj-app").ClassList.Should().Contain("aj-app--menu-aberto");
        Inerte(tela, "nav.aj-trilho").Should().BeTrue();
        Inerte(tela, "div.aj-app__coluna").Should().BeTrue();
        Inerte(tela, "nav.aj-nav-inferior").Should().BeTrue();
        Inerte(tela, "aside.aj-menu").Should().BeFalse();
        // Fora das partes inertes sobra um só nav "Principal": o do menu.
        tela.FindAll("nav[aria-label='Principal']").Where(n => n.Closest("[inert]") is null)
            .Should().ContainSingle().Which.ParentElement!.Id.Should().Be("menu-principal");
        SeletoresFocados.Should().Equal(PrimeiroItem);
    }

    [Fact]
    public void Esc_no_menu_aberto_fecha_e_pede_o_foco_ao_mais()
    {
        var tela = Layout("/clientes");
        AbrirPeloMais(tela);

        tela.Find("aside.aj-menu").KeyDown(new KeyboardEventArgs { Key = "Escape" });

        tela.Find("div.aj-app").ClassList.Should().Contain("aj-app").And.NotContain("aj-app--menu-aberto");
        Inerte(tela, "nav.aj-trilho").Should().BeFalse();
        Inerte(tela, "div.aj-app__coluna").Should().BeFalse();
        Inerte(tela, "nav.aj-nav-inferior").Should().BeFalse();
        tela.Find(".aj-trilho button[aria-controls='menu-principal']").GetAttribute("aria-expanded").Should().Be("false");
        SeletoresFocados.Should().Equal(PrimeiroItem, Mais);
    }

    [Fact]
    public void Outra_tecla_no_menu_aberto_nao_fecha()
    {
        var tela = Layout("/clientes");
        AbrirPeloMais(tela);

        tela.Find("aside.aj-menu").KeyDown(new KeyboardEventArgs { Key = "Tab" });

        tela.Find("div.aj-app").ClassList.Should().Contain("aj-app--menu-aberto");
        Inerte(tela, "div.aj-app__coluna").Should().BeTrue();
        SeletoresFocados.Should().Equal(PrimeiroItem);
    }

    // No desktop o menu lateral está sempre à vista: Esc nele não fecha nada nem move o foco.
    [Fact]
    public void Esc_no_menu_lateral_fechado_nao_pede_foco()
    {
        var tela = Layout("/clientes");

        tela.Find("aside.aj-menu").KeyDown(new KeyboardEventArgs { Key = "Escape" });

        tela.Find("div.aj-app").ClassList.Should().Contain("aj-app").And.NotContain("aj-app--menu-aberto");
        SeletoresFocados.Should().BeEmpty();
    }

    [Theory]
    [InlineData("button.aj-app__veu")]
    [InlineData("button.aj-menu__fechar")]
    public void Fechar_pelo_veu_ou_pelo_botao_do_menu_pede_o_foco_ao_mais(string fechar)
    {
        var tela = Layout("/clientes");
        AbrirPeloMais(tela);

        tela.Find(fechar).Click();

        tela.Find("div.aj-app").ClassList.Should().Contain("aj-app").And.NotContain("aj-app--menu-aberto");
        Inerte(tela, "div.aj-app__coluna").Should().BeFalse();
        SeletoresFocados.Should().Equal(PrimeiroItem, Mais);
    }

    // Escolher no menu a tela em que já se está não troca de página (o FocoNoTitulo não age): o menu some e o foco
    // volta ao "Mais".
    [Fact]
    public void Escolher_no_menu_a_tela_em_que_ja_esta_fecha_e_pede_o_foco_ao_mais()
    {
        var tela = Layout("/clientes?busca=maria");
        AbrirPeloMais(tela);

        Navegacao.NavigateTo("/clientes");

        tela.WaitForAssertion(() => tela.Find("div.aj-app").ClassList.Should().NotContain("aj-app--menu-aberto"));
        SeletoresFocados.Should().Equal(PrimeiroItem, Mais);
    }

    // Outra tela: o foco vai ao título dela pelo FocoNoTitulo; o layout não pede o "Mais".
    [Fact]
    public void Escolher_outra_tela_no_menu_fecha_sem_pedir_o_foco_ao_mais()
    {
        var tela = Layout("/clientes");
        AbrirPeloMais(tela);

        Navegacao.NavigateTo("/processos");

        tela.WaitForAssertion(() => tela.Find("div.aj-app").ClassList.Should().NotContain("aj-app--menu-aberto"));
        Inerte(tela, "div.aj-app__coluna").Should().BeFalse();
        SeletoresFocados.Should().Equal(PrimeiroItem);
    }

    // ---- Menu aberto e a janela que chega ao desktop ----

    // A referência que o layout entregou à vigia do desktop (a mesma que o JavaScript usa para chamá-lo).
    private DotNetObjectReference<MainLayout> ReferenciaDaVigia() =>
        (DotNetObjectReference<MainLayout>)_moduloDoLayout.VerifyInvoke("vigiarDesktop").Arguments[0]!;

    [Fact]
    public void Primeiro_desenho_instala_a_vigia_do_desktop_uma_vez_com_o_proprio_layout()
    {
        var tela = Layout("/clientes");
        AbrirPeloMais(tela);
        tela.Find("button.aj-menu__fechar").Click();

        // Três desenhos (o primeiro, o de abrir e o de fechar), uma instalação só, com a referência ao layout.
        ReferenciaDaVigia().Value.Should().BeSameAs(tela.Instance);
        var metodo = typeof(MainLayout).GetMethod("AoChegarAoDesktop");
        metodo.Should().NotBeNull();
        metodo!.GetCustomAttribute<JSInvokableAttribute>().Should().NotBeNull();
    }

    [Fact]
    public async Task Chegar_ao_desktop_com_o_menu_aberto_fecha_e_tira_o_inert_sem_mover_o_foco()
    {
        var tela = Layout("/clientes");
        AbrirPeloMais(tela);
        Inerte(tela, "div.aj-app__coluna").Should().BeTrue();

        await TelaDeTeste.ChamarAsync(ReferenciaDaVigia().Value, "AoChegarAoDesktop");

        tela.WaitForAssertion(() => tela.Find("div.aj-app").ClassList.Should().NotContain("aj-app--menu-aberto"));
        Inerte(tela, "nav.aj-trilho").Should().BeFalse();
        Inerte(tela, "div.aj-app__coluna").Should().BeFalse();
        Inerte(tela, "nav.aj-nav-inferior").Should().BeFalse();
        tela.Find(".aj-trilho button[aria-controls='menu-principal']").GetAttribute("aria-expanded").Should().Be("false");
        // Só o foco de quando abriu: no desktop o "Mais" não está à vista, e o foco não é movido.
        SeletoresFocados.Should().Equal(PrimeiroItem);
    }

    [Fact]
    public async Task Chegar_ao_desktop_com_o_menu_fechado_nao_muda_nada()
    {
        var tela = Layout("/clientes");
        tela.Find("button.aj-menu__esconder").Click();

        await TelaDeTeste.ChamarAsync(ReferenciaDaVigia().Value, "AoChegarAoDesktop");

        tela.Find("div.aj-app").ClassList.Should().Contain("aj-app--menu-escondido").And.NotContain("aj-app--menu-aberto");
        SeletoresFocados.Should().Equal(ExibirMenu);
    }

    [Fact]
    public async Task Descartar_o_layout_libera_a_referencia_da_vigia()
    {
        Layout("/clientes");
        var referencia = ReferenciaDaVigia();
        referencia.Value.Should().BeOfType<MainLayout>();

        await DisposeComponentsAsync();

        referencia.Invoking(r => r.Value).Should().Throw<ObjectDisposedException>();
    }

    // ---- "Mais": aria-current só pela rota; aberto é aria-expanded ----

    [Fact]
    public void Com_o_menu_aberto_o_mais_fica_so_com_o_expanded_e_o_destino_da_rota_continua_marcado()
    {
        var tela = Layout("/atividades");

        AbrirPeloMais(tela);

        foreach (var barra in new[] { ".aj-trilho", ".aj-nav-inferior" })
        {
            var mais = tela.Find($"{barra} button[aria-controls='menu-principal']");
            mais.GetAttribute("aria-expanded").Should().Be("true", barra);
            mais.HasAttribute("aria-current").Should().BeFalse(barra);
            tela.Find($"{barra} a[href='/atividades']").GetAttribute("aria-current").Should().Be("page", barra);
        }
    }

    [Fact]
    public void Com_o_menu_aberto_numa_tela_do_mais_ele_continua_marcado()
    {
        var tela = Layout("/areas");

        AbrirPeloMais(tela);

        foreach (var barra in new[] { ".aj-trilho", ".aj-nav-inferior" })
        {
            var mais = tela.Find($"{barra} button[aria-controls='menu-principal']");
            mais.GetAttribute("aria-expanded").Should().Be("true", barra);
            mais.GetAttribute("aria-current").Should().Be("page", barra);
        }
    }

    // ---- "Exibir menu" e "Esconder menu" (desktop) ----

    [Fact]
    public void Esconder_menu_pede_o_foco_ao_exibir_menu_e_exibir_menu_o_devolve_ao_esconder()
    {
        var tela = Layout("/clientes");

        tela.Find("button.aj-menu__esconder").Click();

        tela.Find("div.aj-app").ClassList.Should().Contain("aj-app--menu-escondido");
        SeletoresFocados.Should().Equal(ExibirMenu);

        tela.Find(".aj-exibir-menu > button").Click();

        tela.Find("div.aj-app").ClassList.Should().Contain("aj-app").And.NotContain("aj-app--menu-escondido");
        SeletoresFocados.Should().Equal(ExibirMenu, EsconderMenu);
    }

    [Fact]
    public void Exibir_menu_do_cabecalho_da_tela_tambem_devolve_o_foco_ao_esconder_menu()
    {
        var tela = Layout("/clientes", TelaComCabecalho);
        tela.Find("button.aj-menu__esconder").Click();

        tela.Find(".aj-cabecalho__menu > button").Click();

        tela.Find("div.aj-app").ClassList.Should().Contain("aj-app").And.NotContain("aj-app--menu-escondido");
        SeletoresFocados.Should().Equal(ExibirMenu, EsconderMenu);
    }

    // ---- Botão flutuante no fim do conteúdo ----

    [Fact]
    public void Botao_flutuante_do_cabecalho_sai_no_fim_do_conteudo()
    {
        var tela = Layout("/clientes", TelaComCabecalho);

        var conteudo = tela.Find("main.aj-app__conteudo");
        conteudo.QuerySelector("section.aj-painel")!.TextContent.Should().Be("A lista de clientes.");
        var ultimo = conteudo.LastElementChild!;
        ultimo.ClassName.Should().Be("aj-fab");
        ultimo.GetAttribute("href").Should().Be("/clientes/novo");
        tela.FindAll(".aj-fab").Should().ContainSingle();
    }

    // ---- Ator da pré-renderização no circuito ----

    [Fact]
    public void Ator_gravado_na_pre_renderizacao_chega_ao_circuito_sem_nova_consulta()
    {
        _estado.Persist(ChaveDoAtor, AtorDaDiretoria);
        // Se o layout consultasse, viria outra pessoa: o nome na tela diz de onde o ator veio.
        Despachante.Responde<ObterMeuAcesso, UsuarioAutenticado?>(AtorDaProducao);

        var tela = Layout("/clientes");

        Despachante.Recebidas.OfType<ObterMeuAcesso>().Should().BeEmpty();
        tela.Find(".aj-usuario__texto b").TextContent.Should().Be("Diana Diretora");
        tela.FindAll(".aj-menu__grupo > span").Select(s => s.TextContent).Should().Contain("Administração");
    }

    [Fact]
    public void Sem_ator_gravado_o_layout_consulta_e_grava_o_ator_para_o_circuito()
    {
        var tela = Layout("/clientes");

        Despachante.Recebidas.OfType<ObterMeuAcesso>().Should().ContainSingle();
        tela.Find(".aj-usuario__texto b").TextContent.Should().Be("Diana Diretora");

        _estado.TriggerOnPersisting();

        _estado.TryTake<UsuarioAutenticado>(ChaveDoAtor, out var gravado).Should().BeTrue();
        gravado.Should().Be(AtorDaDiretoria);
    }

    // Acesso encerrado na pré-renderização: nada vai ao circuito, que consulta de novo (o comportamento de antes).
    [Fact]
    public void Acesso_encerrado_nao_grava_ator_nem_poe_o_title()
    {
        Despachante.Responde<ObterMeuAcesso, UsuarioAutenticado?>((UsuarioAutenticado?)null);

        var tela = Layout("/clientes");

        Despachante.Recebidas.OfType<ObterMeuAcesso>().Should().ContainSingle();
        tela.Find("div.aj-usuario__texto").HasAttribute("title").Should().BeFalse();

        _estado.TriggerOnPersisting();

        _estado.TryTake<UsuarioAutenticado>(ChaveDoAtor, out _).Should().BeFalse();
    }

    // ---- Nome longo ----

    [Fact]
    public void Bloco_do_usuario_leva_o_nome_inteiro_no_title()
    {
        const string nome = "Maria Aparecida dos Santos Albuquerque Cavalcanti";
        Despachante.Responde<ObterMeuAcesso, UsuarioAutenticado?>(AtorDaProducao with { Nome = nome });

        var tela = Layout("/clientes");

        tela.Find("div.aj-usuario__texto").GetAttribute("title").Should().Be(nome);
        tela.Find(".aj-usuario__texto b").TextContent.Should().Be(nome);
        // O title fica no texto, não no bloco: o botão "Sair" não ganha o nome como dica.
        tela.Find("div.aj-usuario").HasAttribute("title").Should().BeFalse();
    }

    // ---- Filtro guardado do calendário de atividades ----

    [Theory]
    [InlineData(".aj-menu")]
    [InlineData(".aj-trilho")]
    [InlineData(".aj-nav-inferior")]
    public void Clique_em_Atividades_no_menu_apaga_o_filtro_do_calendario(string navegacao)
    {
        var guardado = Services.GetRequiredService<CalendarioDeAtividadesGuardado>();
        var tela = Layout("/atividades/calendario");
        guardado.Guardar(new FiltroDoCalendarioAplicado(null, true, null, true));
        guardado.Guardar(PeriodoDoCalendario.Ler("semana", "2026-12-10", new DateOnly(2026, 12, 10)));

        tela.Find($"{navegacao} a[href='/atividades']").Click();

        guardado.Filtro.Should().BeNull();
        guardado.Periodo.Should().BeNull();
    }

    // ---- Minha senha em diálogo (#15) ----

    // Os cinco pontos que abrem o diálogo e o seletor a que o foco volta ao fechar.
    private const string SenhaNoMenu = "#menu-principal a.aj-menu__item[href=\"/minha-senha\"]";
    private const string SenhaNoUsuario = ".aj-usuario a[href=\"/minha-senha\"]";
    private const string AvatarDoTrilho = ".aj-trilho .aj-avatar";
    private const string AvatarDaBarra = ".aj-barra-superior .aj-avatar";

    private static readonly UsuarioAutenticado AtorDoCliente = new(
        Guid.Parse("0199a3f2-7c1e-7000-8000-00000000d003"), "Carla Cliente", TipoPerfil.Cliente,
        Guid.Parse("0199a3f2-7c1e-7000-8000-00000000e003"), Guid.Parse("0199a3f2-7c1e-7000-8000-00000000c003"));

    /// <summary>O layout de cada ponto, e o elemento que o abre: o menu do portal (cliente), o bloco do usuário, o avatar
    /// do trilho, o avatar da barra do layout e o da barra do cabeçalho da tela.</summary>
    private (IRenderedComponent<MainLayout> Tela, AngleSharp.Dom.IElement Link, string Volta) Ponto(string ponto)
    {
        switch (ponto)
        {
            case "menu":
                Despachante.Responde<ObterMeuAcesso, UsuarioAutenticado?>(AtorDoCliente);
                var portal = Layout("/");
                return (portal, portal.Find(SenhaNoMenu), SenhaNoMenu);
            case "usuario":
                var usuario = Layout("/clientes");
                return (usuario, usuario.Find(SenhaNoUsuario), SenhaNoUsuario);
            case "trilho":
                var trilho = Layout("/clientes");
                return (trilho, trilho.Find(AvatarDoTrilho), AvatarDoTrilho);
            case "barra":
                var barra = Layout("/clientes");
                return (barra, barra.Find("header.aj-barra-superior--padrao .aj-avatar"), AvatarDaBarra);
            default:
                var cabecalho = Layout("/clientes", TelaComCabecalho);
                return (cabecalho, cabecalho.FindAll(AvatarDaBarra).Single(a => a.Closest(".aj-barra-superior--padrao") is null), AvatarDaBarra);
        }
    }

    private static bool SenhaAberta(IRenderedComponent<MainLayout> tela) => tela.FindAll("dialog#minha-senha").Count > 0;

    private static Dialogo DialogoDaSenha(IRenderedComponent<MainLayout> tela) =>
        tela.FindComponent<TrocaDeSenha>().FindComponent<Dialogo>().Instance;

    [Theory]
    [InlineData("menu")]
    [InlineData("usuario")]
    [InlineData("trilho")]
    [InlineData("barra")]
    [InlineData("cabecalho")]
    public void Cada_ponto_abre_o_dialogo_sem_navegar(string ponto)
    {
        var (tela, link, _) = Ponto(ponto);
        var endereco = Navegacao.Uri;
        link.GetAttribute("href").Should().Be("/minha-senha");
        link.GetAttribute("aria-haspopup").Should().Be("dialog");
        SenhaAberta(tela).Should().BeFalse();

        link.Click();

        SenhaAberta(tela).Should().BeTrue();
        Navegacao.Uri.Should().Be(endereco);
        tela.Find("dialog#minha-senha").ParentElement!.ClassList.Should().Contain("aj-app", "o diálogo fica fora das partes que o menu deixa inertes");
    }

    [Theory]
    [InlineData("menu", "Voltar")]
    [InlineData("usuario", "Voltar")]
    [InlineData("trilho", "Voltar")]
    [InlineData("barra", "Voltar")]
    [InlineData("cabecalho", "Voltar")]
    [InlineData("trilho", "Esc")]
    [InlineData("trilho", "Fechar")]
    [InlineData("barra", "Voltar do aparelho")]
    public void Fechar_devolve_o_foco_a_quem_abriu(string ponto, string como)
    {
        var (tela, link, volta) = Ponto(ponto);
        var endereco = Navegacao.Uri;
        link.Click();

        switch (como)
        {
            case "Voltar":
                tela.FindAll("dialog .aj-dialogo__rodape button").Single(b => b.TextContent == "Voltar").Click();
                break;
            case "Fechar":
                tela.Find("dialog button[aria-label='Fechar']").Click();
                break;
            case "Esc":
                tela.InvokeAsync(() => DialogoDaSenha(tela).PedirParaFecharAsync());
                break;
            default:
                tela.InvokeAsync(() => DialogoDaSenha(tela).VoltouPeloHistoricoAsync());
                break;
        }

        SenhaAberta(tela).Should().BeFalse();
        tela.FindAll("input[type=password]").Should().BeEmpty();
        tela.WaitForAssertion(() => UltimoSeletorFocado().Should().Be(volta));
        Navegacao.Uri.Should().Be(endereco);
    }

    [Fact]
    public void Aberto_pelo_menu_do_mais_o_menu_continua_aberto_por_baixo()
    {
        var tela = Layout("/clientes");
        AbrirPeloMais(tela);

        tela.Find(SenhaNoUsuario).Click();

        SenhaAberta(tela).Should().BeTrue();
        tela.Find("div.aj-app").ClassList.Should().Contain("aj-app--menu-aberto");
        tela.Find("dialog#minha-senha").Closest("[inert]").Should().BeNull();

        tela.InvokeAsync(() => DialogoDaSenha(tela).PedirParaFecharAsync());

        SenhaAberta(tela).Should().BeFalse();
        tela.Find("div.aj-app").ClassList.Should().Contain("aj-app--menu-aberto", "o Esc do diálogo não fecha o menu");
        tela.WaitForAssertion(() => UltimoSeletorFocado().Should().Be(SenhaNoUsuario));
    }

    // Fechar o diálogo consome a entrada dele no histórico: pelo Voltar, o history.back() do Dialogo chega depois como
    // uma troca de endereço na mesma tela; pelo voltar do aparelho, o popstate chega antes (ou depois) do fechamento.
    // Nenhum dos dois é "escolher no menu a tela em que já se está": o menu aberto por baixo continua aberto e o foco
    // volta ao link. Uma escolha de verdade depois disso ainda fecha o menu.
    [Theory]
    [InlineData("Voltar")]
    [InlineData("Voltar do aparelho, popstate antes")]
    [InlineData("Voltar do aparelho, popstate depois")]
    public void Fechar_com_o_menu_aberto_por_baixo_nao_fecha_o_menu_pela_volta_no_historico(string como)
    {
        var tela = Layout("/clientes");
        AbrirPeloMais(tela);
        tela.Find(SenhaNoUsuario).Click();
        var endereco = Navegacao.Uri;

        switch (como)
        {
            case "Voltar":
                tela.FindAll("dialog .aj-dialogo__rodape button").Single(b => b.TextContent == "Voltar").Click();
                tela.InvokeAsync(() => Navegacao.NavigateTo(endereco));
                break;
            case "Voltar do aparelho, popstate antes":
                tela.InvokeAsync(() => Navegacao.NavigateTo(endereco));
                tela.InvokeAsync(() => DialogoDaSenha(tela).VoltouPeloHistoricoAsync());
                break;
            default:
                tela.InvokeAsync(() => DialogoDaSenha(tela).VoltouPeloHistoricoAsync());
                tela.InvokeAsync(() => Navegacao.NavigateTo(endereco));
                break;
        }

        SenhaAberta(tela).Should().BeFalse();
        tela.Find("div.aj-app").ClassList.Should().Contain("aj-app--menu-aberto");
        tela.WaitForAssertion(() => UltimoSeletorFocado().Should().Be(SenhaNoUsuario));

        tela.InvokeAsync(() => Navegacao.NavigateTo(endereco));

        tela.WaitForAssertion(() => tela.Find("div.aj-app").ClassList.Should().NotContain("aj-app--menu-aberto"));
        UltimoSeletorFocado().Should().Be(Mais);
    }

    [Fact]
    public void Mudanca_de_caminho_fecha_e_descarta()
    {
        var tela = Layout("/clientes");
        tela.Find(AvatarDoTrilho).Click();
        var focos = SeletoresFocados.Count;

        tela.InvokeAsync(() => Navegacao.NavigateTo("/agenda"));

        tela.WaitForAssertion(() => SenhaAberta(tela).Should().BeFalse());
        SeletoresFocados.Skip(focos).Should().NotContain(AvatarDoTrilho);
    }

    [Fact]
    public void Troca_so_de_consulta_nao_fecha()
    {
        var tela = Layout("/clientes");
        tela.Find(AvatarDoTrilho).Click();

        tela.InvokeAsync(() => Navegacao.NavigateTo("/clientes?busca=x"));

        SenhaAberta(tela).Should().BeTrue();
    }

    [Fact]
    public void Abrir_pelo_parametro_tira_o_parametro_e_o_dialogo_continua_aberto()
    {
        _estado.Persist(ChaveDoAtor, AtorDaDiretoria);

        var tela = Layout("/?x=1&abrir=minha-senha");

        tela.WaitForAssertion(() => SenhaAberta(tela).Should().BeTrue());
        var navegacao = Services.GetRequiredService<BunitNavigationManager>();
        navegacao.History.First().Uri.Should().Be("/?x=1");
        navegacao.History.First().Options.ReplaceHistoryEntry.Should().BeTrue();
        SenhaAberta(tela).Should().BeTrue("tirar o pedido do endereço não fecha o diálogo");
        _moduloDoDialogo.Invocations["abrir"].Should().ContainSingle();
    }

    [Fact]
    public void Pedido_pelo_parametro_espera_o_ator()
    {
        var ator = new TaskCompletionSource<UsuarioAutenticado?>();
        Despachante.RespondeDepois<ObterMeuAcesso, UsuarioAutenticado?>(ator.Task);

        var tela = Layout("/?abrir=minha-senha");

        SenhaAberta(tela).Should().BeFalse();
        tela.InvokeAsync(() => ator.SetResult(AtorDaDiretoria));
        tela.WaitForAssertion(() => SenhaAberta(tela).Should().BeTrue());
    }

    [Fact]
    public void Pedido_sem_ator_nao_abre_nem_mexe_no_endereco()
    {
        Despachante.Responde<ObterMeuAcesso, UsuarioAutenticado?>((UsuarioAutenticado?)null);
        var navegacao = Services.GetRequiredService<BunitNavigationManager>();

        var tela = Layout("/?abrir=minha-senha");
        var historico = navegacao.History.Count;
        tela.Render();

        SenhaAberta(tela).Should().BeFalse();
        navegacao.History.Should().HaveCount(historico);
        navegacao.History.First().Uri.Should().Be("/?abrir=minha-senha");
    }

    [Theory]
    [InlineData("/?abrir=outra")]
    [InlineData("/?abrir=Minha-Senha")]
    [InlineData("/atividades?abrir=minha-senha")]
    public void Pedido_com_outro_valor_ou_em_outra_tela_nao_abre(string endereco)
    {
        var tela = Layout(endereco);
        tela.Render();

        SenhaAberta(tela).Should().BeFalse();
        Navegacao.Uri.Should().EndWith(endereco);
    }

    [Fact]
    public void Cliente_do_portal_abre_pelo_parametro()
    {
        Despachante.Responde<ObterMeuAcesso, UsuarioAutenticado?>(AtorDoCliente);

        var tela = Layout("/?abrir=minha-senha");

        tela.WaitForAssertion(() => SenhaAberta(tela).Should().BeTrue());
        Navegacao.Uri.Should().EndWith("/");
    }

    [Fact]
    public void Navegacao_no_circuito_para_o_pedido_abre()
    {
        var tela = Layout("/clientes");
        SenhaAberta(tela).Should().BeFalse();

        tela.InvokeAsync(() => Navegacao.NavigateTo("/?abrir=minha-senha"));

        tela.WaitForAssertion(() => SenhaAberta(tela).Should().BeTrue());
        Navegacao.Uri.Should().NotContain("abrir=");
    }

    [Fact]
    public void Aberto_pelo_parametro_o_foco_volta_ao_titulo()
    {
        var tela = Layout("/?abrir=minha-senha");
        tela.WaitForAssertion(() => SenhaAberta(tela).Should().BeTrue());
        ModuloDeFoco.Invocations["focarTituloVisivel"].Should().BeEmpty();

        tela.FindAll("dialog .aj-dialogo__rodape button").Single(b => b.TextContent == "Voltar").Click();

        SenhaAberta(tela).Should().BeFalse();
        tela.WaitForAssertion(() => ModuloDeFoco.Invocations["focarTituloVisivel"].Should().ContainSingle());
    }

    [Fact]
    public void Fechar_descarta_as_senhas()
    {
        var tela = Layout("/clientes");
        tela.Find(AvatarDoTrilho).Click();
        for (var i = 0; i < 3; i++) tela.FindAll("dialog input[type=password]")[i].Change("segredo-123");

        tela.FindAll("dialog .aj-dialogo__rodape button").Single(b => b.TextContent == "Voltar").Click();
        tela.FindAll("input[type=password]").Should().BeEmpty();
        tela.Find(AvatarDoTrilho).Click();

        tela.FindAll("dialog input[type=password]").Should().HaveCount(3)
            .And.OnlyContain(c => string.IsNullOrEmpty(c.GetAttribute("value")));
    }

    // ---- Notificações (issue #11) ----

    private void NovasNotificacoes(int novas) =>
        Despachante.Responde<ContarMeusLembretesNovos, Resultado<int>>(Resultado<int>.Ok(novas));

    private int ConsultasDoContador => Despachante.Recebidas.OfType<ContarMeusLembretesNovos>().Count();

    private static string Texto(AngleSharp.Dom.IElement elemento) =>
        System.Text.RegularExpressions.Regex.Replace(elemento.TextContent, "\\s+", " ").Trim();

    [Fact]
    public void Menu_da_equipe_tem_Notificacoes_depois_de_Inicio_com_o_contador()
    {
        NovasNotificacoes(3);

        var tela = Layout("/clientes");

        var itens = tela.FindAll("#menu-principal .aj-menu__grupo:first-of-type .aj-menu__item");
        itens.Select(i => i.GetAttribute("href")).Take(3).Should().Equal("/", "/notificacoes", "/atividades");
        var notificacoes = itens[1];
        notificacoes.QuerySelector("svg").Should().NotBeNull();
        var pilula = notificacoes.QuerySelector(".aj-menu__contador")!;
        pilula.TextContent.Should().Be("3");
        pilula.GetAttribute("aria-hidden").Should().Be("true");
        notificacoes.QuerySelector(".aj-so-leitor")!.TextContent.Should().Be(", 3 notificações novas");
        Texto(notificacoes).Should().Be("Notificações3, 3 notificações novas");
        ConsultasDoContador.Should().Be(1);
    }

    // Sem o ator persistido, o layout consulta quem entrou e o primeiro desenho sai sem ator: o contador espera a
    // resposta e aparece quando ela chega, em vez de ficar escondido no circuito inteiro.
    [Fact]
    public void Contador_espera_o_ator_que_chega_depois_do_primeiro_desenho()
    {
        var ator = new TaskCompletionSource<UsuarioAutenticado?>();
        Despachante.RespondeDepois<ObterMeuAcesso, UsuarioAutenticado?>(ator.Task);
        NovasNotificacoes(4);

        var tela = Layout("/clientes");
        tela.FindAll(".aj-menu__contador").Should().BeEmpty();
        ConsultasDoContador.Should().Be(0);

        tela.InvokeAsync(() => ator.SetResult(AtorDaProducao));

        tela.WaitForAssertion(() => tela.Find(".aj-trilho .aj-selo").TextContent.Should().Be("4"));
        tela.Find("#menu-principal a[href='/notificacoes'] .aj-menu__contador").TextContent.Should().Be("4");
        ConsultasDoContador.Should().Be(1);
    }

    [Fact]
    public void Contador_acima_de_99()
    {
        NovasNotificacoes(120);

        var tela = Layout("/clientes");

        tela.Find("#menu-principal a[href='/notificacoes'] .aj-menu__contador").TextContent.Should().Be("99+");
        tela.Find(".aj-trilho .aj-selo").TextContent.Should().Be("99+");
        tela.Find("#menu-principal a[href='/notificacoes'] .aj-so-leitor").TextContent.Should().Be(", 120 notificações novas");
    }

    [Fact]
    public void Selo_no_Inicio_do_trilho_e_da_barra_inferior()
    {
        NovasNotificacoes(2);

        var tela = Layout("/clientes");

        var trilho = tela.Find(".aj-trilho a.aj-trilho__item[href='/']");
        var involucro = trilho.QuerySelector("span.aj-trilho__icone")!;
        involucro.QuerySelector("svg").Should().NotBeNull();
        involucro.QuerySelector(".aj-selo")!.TextContent.Should().Be("2");
        involucro.QuerySelector(".aj-selo")!.GetAttribute("aria-hidden").Should().Be("true");
        trilho.QuerySelector(":scope > .aj-so-leitor")!.TextContent.Should().Be(", 2 notificações novas");

        var barra = tela.Find(".aj-nav-inferior a.aj-nav-inferior__item[href='/']");
        barra.QuerySelector("span > .aj-selo")!.TextContent.Should().Be("2");
        Texto(barra).Should().Be("2Início, 2 notificações novas");

        // Nem o trilho nem a barra ganham item de notificações.
        tela.FindAll(".aj-trilho a[href='/notificacoes'], .aj-nav-inferior a[href='/notificacoes']").Should().BeEmpty();
    }

    [Fact]
    public void Sem_contador_quando_a_consulta_falha()
    {
        Despachante.Responde<ContarMeusLembretesNovos, Resultado<int>>(Resultado<int>.Falha(TipoErro.Validacao, "Falhou."));

        var tela = Layout("/clientes");

        tela.Find("#menu-principal a[href='/notificacoes']").TextContent.Trim().Should().Be("Notificações");
        tela.FindAll(".aj-menu__contador, .aj-selo").Should().BeEmpty();
    }

    [Fact]
    public void Sem_contador_com_zero()
    {
        NovasNotificacoes(0);

        var tela = Layout("/clientes");

        tela.FindAll(".aj-menu__contador, .aj-selo, a[href='/'] .aj-so-leitor").Should().BeEmpty();
    }

    [Fact]
    public void Mais_acende_em_notificacoes()
    {
        NovasNotificacoes(0);

        var tela = Layout("/notificacoes");

        foreach (var barra in new[] { ".aj-trilho", ".aj-nav-inferior" })
            tela.Find($"{barra} button[aria-controls='menu-principal']").GetAttribute("aria-current").Should().Be("page", barra);
    }

    [Fact]
    public void Cliente_nao_consulta_o_contador()
    {
        Despachante.Responde<ObterMeuAcesso, UsuarioAutenticado?>(AtorDoCliente);
        NovasNotificacoes(3);

        var tela = Layout("/");
        tela.InvokeAsync(() => Navegacao.NavigateTo("/andamento"));

        ConsultasDoContador.Should().Be(0);
        tela.FindAll("a[href='/notificacoes'], .aj-menu__contador, .aj-selo").Should().BeEmpty();
    }

    [Fact]
    public void Troca_so_de_consulta_nao_reconsulta()
    {
        NovasNotificacoes(3);
        var tela = Layout("/atividades");
        ConsultasDoContador.Should().Be(1);

        tela.InvokeAsync(() => Navegacao.NavigateTo("/atividades?pagina=2"));
        ConsultasDoContador.Should().Be(1);

        NovasNotificacoes(5);
        tela.InvokeAsync(() => Navegacao.NavigateTo("/agenda"));
        tela.WaitForAssertion(() => ConsultasDoContador.Should().Be(2));
        tela.WaitForAssertion(() => tela.Find(".aj-menu__contador").TextContent.Should().Be("5"));
    }

    // O formulário de sair do bloco do usuário tem o AntiforgeryToken; no teste não há token a emitir.
    private sealed class SemAntiforgery : AntiforgeryStateProvider
    {
        public override AntiforgeryRequestToken? GetAntiforgeryToken() => null;
    }
}
