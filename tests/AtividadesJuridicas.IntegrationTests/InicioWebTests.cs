using System.Net;
using System.Text.RegularExpressions;
using AtividadesJuridicas.Application.Atividades;
using AtividadesJuridicas.Application.Comum;
using AtividadesJuridicas.Application.Identidade;
using AtividadesJuridicas.Application.Lembretes;
using AtividadesJuridicas.Domain.Identidade;
using AtividadesJuridicas.Web.Components.Pages;
using static AtividadesJuridicas.IntegrationTests.LayoutWebTests;

namespace AtividadesJuridicas.IntegrationTests;

/// <summary>O início de cada perfil: o cabeçalho, os atalhos e a barra superior da tela no mobile.</summary>
[Collection(ColecaoBanco.Nome)]
public class InicioWebTests(BancoFixture banco) : IAsyncLifetime
{
    private readonly AplicacaoDeTeste _app = new(banco);

    public Task InitializeAsync() => Task.CompletedTask;

    public async Task DisposeAsync() => await _app.DisposeAsync();

    private async Task<string> PaginaAsync(HttpClient cliente, string rota) =>
        WebUtility.HtmlDecode(await cliente.GetStringAsync(rota));

    private static string BarraDaTela(string html) =>
        Regex.Match(html, "<header class=\"aj-barra-superior\">.*?</header>", RegexOptions.Singleline).Value;

    [Fact]
    public async Task Inicio_da_equipe_tem_o_cabecalho_os_atalhos_e_a_barra_superior_da_tela()
    {
        var admin = await _app.ClienteAutenticadoAsync();

        var html = await PaginaAsync(admin, "/");

        var corpo = Regex.Match(html, "<main[^>]*>.*?</main>", RegexOptions.Singleline).Value;
        corpo.Should().Contain("<h1 class=\"aj-titulo\">Início</h1>")
            .And.Contain("<p class=\"aj-subtitulo\">Olá, Diana Diretora. Seu perfil é de Diretoria.</p>")
            .And.Contain("<h2 id=\"titulo-do-resumo-das-atividades\">Resumo das atividades</h2>")
            .And.NotContain("Prazos, situações e o que espera por você.")
            .And.NotContain("Agenda da semana").And.NotContain("Audiências, reuniões e prazos dos próximos dias.")
            .And.Contain("<h2>Audiências e reuniões da semana</h2>")
            .And.Contain("Abrir agenda");
        // As notificações vêm primeiro; sem lembrete no banco do teste, o bloco diz que não há e não leva a "Ver todas".
        Regex.Matches(corpo, "<h2[^>]*>([^<]*)</h2>").Select(m => m.Groups[1].Value).Should().StartWith(
            ["Notificações", "Resumo das atividades", "Audiências e reuniões da semana"]);
        corpo.Should().Contain("<h2 id=\"titulo-das-notificacoes\" tabindex=\"-1\">Notificações</h2>")
            .And.Contain("Nenhum prazo vencido, para hoje ou para o próximo dia útil.")
            .And.NotContain("href=\"/notificacoes\" class=\"aj-botao");
        // Os quadros da Diretoria, no modo "Minhas", e o bloco da semana, nessa ordem: o "Abrir agenda" e as duas
        // linhas levam a semana contada (a data depende do dia; a próxima audiência, se houver, vem depois).
        var enderecos = Regex.Matches(corpo, "href=\"([^\"]*)\"").Select(m => m.Groups[1].Value).ToList();
        enderecos.Take(6).Should().Equal(
            "/solicitacoes",
            "/atividades?situacao=em-aberto&minhas=sim",
            "/atividades?situacao=em-aberto&urgentes=sim&minhas=sim",
            "/atividades?prazo=hoje&minhas=sim",
            "/atividades?prazo=atrasadas&minhas=sim",
            "/atividades?situacao=pendentes-de-conclusao&minhas=sim");
        enderecos[6].Should().MatchRegex("^/agenda\\?visao=semana&data=\\d{4}-\\d{2}-\\d{2}$");
        enderecos[7].Should().Be($"{enderecos[6]}&tipo=audiencia");
        enderecos[8].Should().Be($"{enderecos[6]}&tipo=reuniao");
        enderecos.Should().NotContain("/agenda");

        // No mobile o título vai para a barra superior da tela, que vem antes da padrão.
        var barra = BarraDaTela(html);
        barra.Should().Contain("<h1 class=\"aj-titulo\">Início</h1>")
            .And.Contain("<span class=\"aj-subtitulo\">Olá, Diana Diretora</span>")
            .And.MatchRegex("<a href=\"/minha-senha\" class=\"aj-avatar\"[^>]*>DD</a>");
        html.IndexOf("<header class=\"aj-barra-superior\">", StringComparison.Ordinal)
            .Should().BeLessThan(html.IndexOf("aj-barra-superior--padrao", StringComparison.Ordinal));
        Acesos(Navegacao(html, "aj-nav-inferior")).Should().Equal("/");
        // A regra que esconde a barra de logo exige as duas barras lado a lado: nada entre elas.
        html.Should().MatchRegex("</header>(?:\\s|<!--.*?-->)*<header class=\"aj-barra-superior aj-barra-superior--padrao\">");
    }

    // O pedido de abrir Minha senha é atendido só no circuito: a pré-renderização não desenha o diálogo (nem campos de
    // senha), e os pontos que o abrem dizem que abrem um diálogo.
    [Fact]
    public async Task Inicio_com_o_pedido_nao_pre_renderiza_o_dialogo()
    {
        var admin = await _app.ClienteAutenticadoAsync();

        var html = await PaginaAsync(admin, "/?abrir=minha-senha");

        html.Should().NotContain("<dialog class=\"aj-dialogo\"").And.NotContain("type=\"password\"");
        BarraDaTela(html).Should().MatchRegex("<a href=\"/minha-senha\" class=\"aj-avatar\" aria-label=\"Minha conta\" aria-haspopup=\"dialog\"[^>]*>DD</a>");
        Regex.Matches(html, "<a [^>]*href=\"/minha-senha\"[^>]*>").Should().NotBeEmpty()
            .And.OnlyContain(m => m.Value.Contains("aria-haspopup=\"dialog\""));
    }

    [Fact]
    public async Task Inicio_do_cliente_nao_fala_do_perfil()
    {
        await _app.CriarCarlaAsync();
        var carla = await _app.ClienteAutenticadoAsync(
            UsuariosDeClienteDeTeste.EmailDaCarla, UsuariosDeClienteDeTeste.SenhaDaCarla);

        var html = await PaginaAsync(carla, "/");

        html.Should().Contain("<p class=\"aj-subtitulo\">Olá, Carla Cliente.</p>")
            .And.Contain("<span class=\"aj-subtitulo\">Olá, Carla Cliente</span>")
            .And.Contain("O que o escritório está fazendo por você.")
            .And.Contain("Arquivos que o escritório compartilhou com você.")
            .And.Contain("Modelos e orientações para todos os clientes.")
            .And.NotContain("Seu perfil é de");
    }

    private static readonly Resultado<LembretesDoDia> SemLembretes = Resultado<LembretesDoDia>.Ok(new(new DateOnly(2026, 12, 16), 0, 0, []));

    private static readonly UsuarioAutenticado Cliente =
        new(Guid.NewGuid(), "Carla Cliente", TipoPerfil.Cliente, Guid.NewGuid(), Guid.NewGuid());

    [Fact]
    public async Task Excecao_no_bloco_durante_o_desenho_no_servidor_mostra_o_aviso_e_mantem_a_tela()
    {
        // O primeiro desenho da tela inicial é no servidor (pré-renderização): o ErrorBoundary vale ali também.
        var despachante = new DespachanteCombinado()
            .Responde<ObterMeuAcesso, UsuarioAutenticado?>(
                new UsuarioAutenticado(Guid.NewGuid(), "Pedro Produção", TipoPerfil.Producao, Guid.NewGuid()))
            .Responde<AtividadesJuridicas.Application.Agenda.ObterResumoDaSemana, Resultado<AtividadesJuridicas.Application.Agenda.ResumoDaSemana>>(
                _ => throw new InvalidOperationException("banco fora do ar"))
            .Responde<ObterQuadrosDoInicio, Resultado<QuadrosDoInicio>>(Resultado<QuadrosDoInicio>.Ok(new(null, 4, 1, 0, 2, 5)))
            .Responde<ListarMeusLembretes, Resultado<LembretesDoDia>>(SemLembretes);

        var html = WebUtility.HtmlDecode(await TelaDeTeste.RenderizarComAsync<Home>(despachante, new()));

        html.Should().Contain("Não foi possível carregar as audiências e reuniões da semana.")
            .And.Contain("Tentar de novo").And.Contain("Resumo das atividades").And.Contain("Olá, Pedro Produção.")
            .And.NotContain("banco fora do ar");
    }

    [Fact]
    public async Task Excecao_nos_quadros_durante_o_desenho_no_servidor_e_contida_com_Tentar_de_novo()
    {
        var despachante = new DespachanteCombinado()
            .Responde<ObterMeuAcesso, UsuarioAutenticado?>(
                new UsuarioAutenticado(Guid.NewGuid(), "Pedro Produção", TipoPerfil.Producao, Guid.NewGuid()))
            .Responde<ObterQuadrosDoInicio, Resultado<QuadrosDoInicio>>(_ => throw new InvalidOperationException("banco fora do ar"))
            .Responde<AtividadesJuridicas.Application.Agenda.ObterResumoDaSemana, Resultado<AtividadesJuridicas.Application.Agenda.ResumoDaSemana>>(
                Resultado<AtividadesJuridicas.Application.Agenda.ResumoDaSemana>.Ok(new(new DateOnly(2026, 12, 14), new DateOnly(2026, 12, 16), 3, 1, null)))
            .Responde<ListarMeusLembretes, Resultado<LembretesDoDia>>(SemLembretes);

        var html = WebUtility.HtmlDecode(await TelaDeTeste.RenderizarComAsync<Home>(despachante, new()));

        html.Should().Contain("Não foi possível carregar o resumo das atividades.")
            .And.Contain("Tentar de novo").And.Contain("Audiências e reuniões da semana").And.Contain("Olá, Pedro Produção.")
            .And.NotContain("banco fora do ar");
    }

    [Fact]
    public async Task Inicio_do_cliente_nao_tem_o_bloco_da_semana()
    {
        var despachante = new DespachanteCombinado()
            .Responde<ObterMeuAcesso, UsuarioAutenticado?>(Cliente)
            .Responde<ListarMeuAndamento, Resultado<AndamentoDoCliente>>(Resultado<AndamentoDoCliente>.Ok(
                new AndamentoDoCliente(new Pagina<AtividadeDoAndamento>([], 0, 1, 20), 0, 0, 0)));

        var html = WebUtility.HtmlDecode(await TelaDeTeste.RenderizarComAsync<Home>(despachante, new()));

        html.Should().Contain("Olá, Carla Cliente.").And.NotContain("Audiências e reuniões da semana").And.NotContain("Abrir agenda")
            .And.NotContain("Resumo das atividades").And.NotContain("Notificações");
        despachante.Recebidas.OfType<ListarMeusLembretes>().Should().BeEmpty();
        despachante.Recebidas.OfType<AtividadesJuridicas.Application.Agenda.ObterResumoDaSemana>().Should().BeEmpty();
        despachante.Recebidas.OfType<ObterQuadrosDoInicio>().Should().BeEmpty();
    }

    [Fact]
    public async Task Inicio_do_cliente_com_falha_nos_totais_mostra_o_erro_e_mantem_os_atalhos()
    {
        var despachante = new DespachanteCombinado()
            .Responde<ObterMeuAcesso, UsuarioAutenticado?>(Cliente)
            .Responde<ListarMeuAndamento, Resultado<AndamentoDoCliente>>(
                Resultado<AndamentoDoCliente>.Falha(TipoErro.Validacao, "Falha de teste."));

        var html = WebUtility.HtmlDecode(await TelaDeTeste.RenderizarComAsync<Home>(despachante, new()));

        html.Should().MatchRegex("<p class=\"aj-aviso aj-aviso--erro\" role=\"alert\">[\\s\\S]*?<span>Falha de teste\\.</span></p>")
            .And.Contain("href=\"/andamento\"").And.Contain("href=\"/meus-documentos\"").And.Contain("href=\"/documentos-comuns\"")
            .And.NotContain("aj-totais").And.NotContain("Carregando");
    }

    [Fact]
    public async Task Inicio_do_cliente_com_acesso_encerrado_nao_mostra_atalho()
    {
        var despachante = new DespachanteCombinado()
            .Responde<ObterMeuAcesso, UsuarioAutenticado?>(Cliente)
            .Responde<ListarMeuAndamento, Resultado<AndamentoDoCliente>>(
                Resultado<AndamentoDoCliente>.Falha(TipoErro.AcessoNegado, "Acesso negado."));

        var html = WebUtility.HtmlDecode(await TelaDeTeste.RenderizarComAsync<Home>(despachante, new()));

        html.Should().Contain("Seu acesso foi encerrado. Entre novamente.")
            .And.NotContain("aj-cartao--atalho").And.NotContain("aj-totais").And.NotContain("Acesso negado.");
    }

    [Fact]
    public async Task Inicio_do_cliente_nao_conta_a_cancelada()
    {
        var despachante = new DespachanteCombinado()
            .Responde<ObterMeuAcesso, UsuarioAutenticado?>(Cliente)
            .Responde<ListarMeuAndamento, Resultado<AndamentoDoCliente>>(Resultado<AndamentoDoCliente>.Ok(
                new AndamentoDoCliente(new Pagina<AtividadeDoAndamento>([], 4, 1, 20), 2, 1, 1)));

        var html = WebUtility.HtmlDecode(await TelaDeTeste.RenderizarComAsync<Home>(despachante, new()));

        html.Should().MatchRegex(@"<span class=""aj-ajuda"">Em andamento</span>\s*<b>2</b>")
            .And.MatchRegex(@"<span class=""aj-ajuda"">Concluídas</span>\s*<b>1</b>")
            .And.NotContain("Cancelad");
        Regex.Matches(html, "class=\"aj-painel aj-total\"").Should().HaveCount(2);
    }
}
