using AtividadesJuridicas.Application.Identidade;
using System.Net;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using AtividadesJuridicas.Application.Atividades;
using AtividadesJuridicas.Application.Auditoria;
using AtividadesJuridicas.Application.Cadastros;
using AtividadesJuridicas.Application.Lembretes;
using AtividadesJuridicas.Application.Solicitacoes;
using AtividadesJuridicas.Domain.Cadastros;
using AtividadesJuridicas.Domain.Solicitacoes;
using AtividadesJuridicas.Web.Components.Layout;

namespace AtividadesJuridicas.IntegrationTests;

[Collection(ColecaoBanco.Nome)]
public class AtividadeFichaWebTests(BancoFixture banco) : IAsyncLifetime
{
    private readonly AplicacaoDeTeste _app = new(banco);
    private Guid _admin, _pedro, _minuta, _interna;

    public async Task InitializeAsync()
    {
        _admin = await _app.IdDoUsuarioAsync(AplicacaoDeTeste.EmailDoAdmin);
        _pedro = await _app.CriarPedroAsync();

        var area = await _app.ExecutarAsync(_admin, new SalvarAreaAtuacao(null, "Trabalhista"));
        area.Sucesso.Should().BeTrue(area.Mensagem);
        var litoral = await _app.ExecutarAsync(_admin, new SalvarClientePessoaJuridica(
            null, new DadosDoClienteEntrada("Transportes Litoral Ltda.", null, null, new EnderecoEntrada(), null),
            "11.222.333/0001-81", null, null, null, null));
        litoral.Sucesso.Should().BeTrue(litoral.Mensagem);
        var processo = await _app.ExecutarAsync(_admin, new SalvarProcesso(
            null, new DadosDoProcessoEntrada(null, "Litoral — reclamação trabalhista", area.Valor, null, null, null, null, null, null),
            [new ClienteDoProcessoEntrada(litoral.Valor, PoloProcessual.Passivo)]));
        processo.Sucesso.Should().BeTrue(processo.Mensagem);

        var minuta = await _app.ExecutarAsync(_admin, new SalvarAtividade(
            null, "Minuta de acordo trabalhista", "Redigir a minuta com as condições da audiência.", new DateOnly(2090, 10, 9),
            litoral.Valor, processo.Valor, null, 2, false));
        minuta.Sucesso.Should().BeTrue(minuta.Mensagem);
        _minuta = minuta.Valor;
        (await _app.ExecutarAsync(_admin, new DefinirResponsaveisDaAtividade(
            _minuta, [new ResponsavelEntrada(_pedro, "Conferir os cálculos das verbas rescisórias.")], _admin))).Sucesso.Should().BeTrue();
        (await _app.ExecutarAsync(_pedro, new ConcluirMinhaParte(_minuta))).Sucesso.Should().BeTrue();

        var interna = await _app.ExecutarAsync(_admin, new SalvarAtividade(
            null, "Recurso interno", "Sem responsáveis.", new DateOnly(2020, 1, 15), null, null, null, 3, false));
        interna.Sucesso.Should().BeTrue(interna.Mensagem);
        _interna = interna.Valor;
    }

    public async Task DisposeAsync() => await _app.DisposeAsync();

    private async Task<string> PaginaAsync(string rota, bool comoPedro = false)
    {
        var cliente = comoPedro
            ? await _app.ClienteAutenticadoAsync(AplicacaoDeTeste.EmailDoPedro, AplicacaoDeTeste.SenhaDoPedro)
            : await _app.ClienteAutenticadoAsync();
        return WebUtility.HtmlDecode(await cliente.GetStringAsync(rota));
    }

    private static List<string> Grupos(string html, string padrao) =>
        [.. Regex.Matches(html, padrao).Select(m => m.Groups[1].Value)];

    [Fact]
    public async Task Diretoria_ve_o_cabecalho_os_detalhes_os_responsaveis_e_o_historico_em_cada_visao()
    {
        var html = await PaginaAsync($"/atividades/{_minuta}");

        // O voltar: link no desktop e no tablet, barra de voltar com "Atividade" no mobile.
        html.Should().Contain("<h1>Atividade</h1>").And.Contain("aria-label=\"Voltar para Atividades\"")
            .And.MatchRegex("<a href=\"/atividades\" class=\"aj-voltar\"><svg[^>]*>.*?</svg>Atividades</a>");

        BlocoDeVisao.De(html, "aj-desktop-tablet").Should().MatchRegex(
            "(?s)<header class=\"aj-painel aj-painel--principal aj-painel--cabecalho-com-faixa\">\\s*" +
            "<div class=\"aj-titulo-da-ficha aj-titulo-da-ficha--com-situacao\">\\s*" +
            "<div class=\"aj-titulo-da-ficha__situacao\">\\s*<span class=\"aj-etiqueta aj-etiqueta--feita[^\"]*\">Feita</span>\\s*" +
            "<span class=\"aj-titulo-da-ficha__entrega\">Entrega em 09/10/2090 · Trabalhista</span>\\s*</div>\\s*" +
            "<h1 class=\"aj-titulo\">Minuta de acordo trabalhista</h1>");

        // Desktop: o painel Detalhes vem primeiro no arranjo (o CSS o leva para a direita).
        html.Should().MatchRegex(
            "<div class=\"aj-lado-a-lado aj-lado-a-lado--painel-primeiro aj-lado-a-lado--ficha aj-lado-a-lado--painel-estreito\">\\s*" +
            "<div class=\"aj-so-desktop\">\\s*<aside class=\"aj-painel aj-painel--ficha aj-painel--detalhes aj-lado-a-lado__painel\" aria-label=\"Dados da atividade\">\\s*<h2>Detalhes</h2>");
        var desktop = BlocoDeVisao.De(html, "aj-so-desktop");
        desktop.Should().MatchRegex(
                "(?s)<h2>Detalhes</h2>\\s*<dl class=\"aj-detalhes\">\\s*" +
                "<div><dt>Entrega</dt><dd>09/10/2090</dd></div>\\s*" +
                "<div><dt>Cliente</dt><dd>Transportes Litoral Ltda.</dd></div>\\s*" +
                "<div><dt>Processo</dt><dd>Litoral — reclamação trabalhista</dd></div>\\s*" +
                "<div><dt>Área</dt><dd>Trabalhista</dd></div>\\s*" +
                "<div><dt>Complexidade</dt><dd>2</dd></div>\\s*" +
                "<div><dt>Autor</dt><dd>Diana Diretora</dd></div>\\s*" +
                "<div><dt>Revisor</dt><dd>Diana Diretora</dd></div>\\s*</dl>")
            .And.MatchRegex("(?s)<section class=\"aj-painel aj-painel--ficha aj-painel--descricao\">\\s*<h2>Descrição</h2>\\s*<p>Redigir a minuta com as condições da audiência.</p>");
        // O quadro Responsáveis aparece uma vez, fora dos blocos de visão: no desktop depois da Descrição; no tablet e no
        // mobile, na aba Detalhes. A data da parte concluída vem nas duas formas, uma por visão.
        html.Should().Contain($"<li class=\"aj-responsavel\"><span class=\"aj-avatar {AvatarDePessoa.Classe("Pedro Produção")}\" aria-hidden=\"true\">PP</span>" +
                "<div class=\"aj-responsavel__texto\"><div class=\"aj-responsavel__cabeca\"><strong>Pedro Produção</strong><span class=\"aj-responsavel__estado\">")
            .And.MatchRegex("<span class=\"aj-so-desktop\">Concluída em \\d{2}/\\d{2}/\\d{4} \\d{2}:\\d{2}</span>")
            .And.Contain("<span class=\"aj-responsavel__direcionamento\">Conferir os cálculos das verbas rescisórias.</span>")
            .And.MatchRegex("<span class=\"aj-tablet-mobile\">Concluída em \\d{2}/\\d{2} \\d{2}:\\d{2}</span>")
            .And.Contain("<p class=\"aj-ajuda\">Revisor: <strong>Diana Diretora</strong></p>");
        Regex.Matches(html, "aj-painel--responsaveis").Should().ContainSingle();
        // Histórico em linha do tempo, na ordem do servidor: o primeiro registro só com a situação nova; o último cheio e sem traço.
        Grupos(desktop, "<span class=\"aj-historico__mudanca\">([^<]+)</span>")
            .Should().Equal("Criada", "Criada → Em andamento", "Em andamento → Feita");
        Grupos(desktop, "<span class=\"aj-historico__autor\">([^<]+) · \\d{2}/\\d{2}/\\d{4} \\d{2}:\\d{2}</span>")
            .Should().Equal("Diana Diretora", "Diana Diretora", "Pedro Produção");
        desktop.Should().Contain("<span class=\"aj-historico__ponto\"></span><span class=\"aj-historico__linha\"></span>")
            .And.Contain("<span class=\"aj-historico__ponto aj-historico__ponto--andamento\"></span><span class=\"aj-historico__linha\"></span>")
            .And.Contain("<span class=\"aj-historico__ponto aj-historico__ponto--feita aj-historico__ponto--atual\"></span></div>");

        // Tablet e mobile: na aba Detalhes, a grade Descrição | Dados (sem Entrega e sem Área) e depois o quadro
        // Responsáveis, que fica fora do bloco de visão por aparecer uma vez só.
        html.Should().MatchRegex(
            "(?s)<div class=\"aj-aba-painel\" id=\"detalhes-da-atividade\">\\s*<div class=\"aj-tablet-mobile\">\\s*<div class=\"aj-grade\">\\s*<section class=\"aj-painel aj-painel--ficha aj-painel--descricao\">\\s*<h2>Descrição</h2>.*?</section>\\s*" +
            "<section class=\"aj-painel aj-painel--ficha aj-painel--detalhes\">\\s*<h2>Dados</h2>\\s*<dl class=\"aj-detalhes\">\\s*" +
            "<div><dt>Cliente</dt><dd>Transportes Litoral Ltda.</dd></div>\\s*" +
            "<div><dt>Processo</dt><dd>Litoral — reclamação trabalhista</dd></div>\\s*" +
            "<div><dt>Autor</dt><dd>Diana Diretora</dd></div>\\s*" +
            "<div><dt>Revisor</dt><dd>Diana Diretora</dd></div>\\s*" +
            "<div><dt>Complexidade</dt><dd>2</dd></div>\\s*</dl>\\s*</section>\\s*</div>\\s*</div>\\s*" +
            "<section class=\"aj-painel aj-painel--ficha aj-painel--responsaveis\" aria-labelledby=\"titulo-dos-responsaveis\">");
        var tabletEMobile = BlocoDeVisao.De(html, "aj-tablet-mobile");
        tabletEMobile.Should().MatchRegex("<div class=\"aj-aba-painel aj-aba-painel--oculta\" id=\"historico-da-atividade\">\\s*<section class=\"aj-painel aj-painel--ficha aj-painel--historico\">\\s*<h2>Histórico</h2>");

        // Mobile: a situação com a entrega curta e o título em h2 (o h1 é o da barra); as abas começam em Detalhes.
        BlocoDeVisao.De(html, "aj-so-mobile").Should()
            .MatchRegex(
                "(?s)<div class=\"aj-titulo-da-ficha aj-titulo-da-ficha--com-situacao\">\\s*" +
                "<div class=\"aj-titulo-da-ficha__situacao\">\\s*<span class=\"aj-etiqueta aj-etiqueta--feita[^\"]*\">Feita</span>\\s*" +
                "<span class=\"aj-titulo-da-ficha__entrega\">Entrega 09/10/2090 · Trabalhista</span>\\s*</div>\\s*" +
                "<h2 class=\"aj-titulo\">Minuta de acordo trabalhista</h2>")
            .And.MatchRegex(
                "(?s)<div class=\"aj-abas\" role=\"tablist\" aria-label=\"Seções da atividade\">.*?aria-selected=\"true\"[^>]*>Detalhes</button>" +
                ".*?>Comentários(<span class=\"aj-abas__contador\">\\d+</span>)?</button>" +
                ".*?>Documentos(<span class=\"aj-abas__contador\">\\d+</span>)?</button>.*?>Histórico</button>");

        // Comentários e documentos: um painel de cada, uma vez só (os componentes têm estado próprio).
        Regex.Matches(html, "<h2>Comentários</h2>").Count.Should().Be(1);
        Regex.Matches(html, "<h2>Documentos</h2>").Count.Should().Be(1);
    }

    [Fact]
    public async Task Producao_responsavel_ve_a_ficha_com_o_proprio_direcionamento()
    {
        var html = await PaginaAsync($"/atividades/{_minuta}", comoPedro: true);

        html.Should().Contain("<h1 class=\"aj-titulo\">Minuta de acordo trabalhista</h1>").And.Contain("<h2>Detalhes</h2>")
            .And.Contain("<span class=\"aj-responsavel__direcionamento\">Conferir os cálculos das verbas rescisórias.</span>")
            .And.Contain("<h2>Comentários</h2>").And.Contain("<h2>Documentos</h2>");
        html.Should().NotContain("Atividade não encontrada.").And.NotContain("Seu acesso foi encerrado");
    }

    [Fact]
    public async Task Producao_que_nao_e_responsavel_ve_nao_encontrada_sem_paineis_e_sem_consultar_comentarios_nem_documentos()
    {
        var antes = (await _app.EventosAsync(EventosDeSeguranca.AcessoNegado)).Count;

        var html = await PaginaAsync($"/atividades/{_interna}", comoPedro: true);

        html.Should().Contain("Atividade não encontrada.").And.MatchRegex("<a href=\"/atividades\" class=\"aj-voltar\">");
        html.Should().NotContain("Recurso interno").And.NotContain("<h2>Detalhes</h2>").And.NotContain("<h2>Comentários</h2>")
            .And.NotContain("<h2>Documentos</h2>").And.NotContain("aj-abas");
        // Só a leitura da atividade foi negada: os comentários e os documentos nem foram pedidos (cada pedido negado deixaria um registro).
        var negados = (await _app.EventosAsync(EventosDeSeguranca.AcessoNegado)).Skip(antes)
            .Select(e => (string?)JsonNode.Parse(e.Dados!)!["requisicao"]).ToList();
        negados.Should().NotBeEmpty().And.OnlyContain(r => r == nameof(ObterAtividade));
    }

    // Abrir a ficha marca o lembrete de hoje só no circuito: a pré-renderização (o GET) não grava visto. A interna,
    // vencida e sem responsáveis, é lembrete da Diretoria.
    [Fact]
    public async Task Prerenderizacao_nao_marca_o_lembrete_como_visto()
    {
        var html = await PaginaAsync($"/atividades/{_interna}");

        html.Should().Contain("<h1 class=\"aj-titulo\">Recurso interno</h1>");
        var lembretes = await _app.ExecutarAsync(_admin, new ListarMeusLembretes());
        lembretes.Sucesso.Should().BeTrue(lembretes.Mensagem);
        lembretes.Valor!.Itens.Should().ContainSingle(l => l.AtividadeId == _interna).Which.Novo.Should().BeTrue();
    }

    [Fact]
    public async Task Atividade_que_nao_existe_mostra_nao_encontrada_com_o_voltar_e_nada_mais()
    {
        var html = await PaginaAsync($"/atividades/{Guid.NewGuid()}");

        html.Should().Contain("Atividade não encontrada.").And.Contain("aria-label=\"Voltar para Atividades\"")
            .And.MatchRegex("<a href=\"/atividades\" class=\"aj-voltar\">");
        html.Should().NotContain("<h2>Detalhes</h2>").And.NotContain("<h2>Comentários</h2>").And.NotContain("<h2>Documentos</h2>")
            .And.NotContain("aj-abas");
    }

    [Fact]
    public async Task Vinda_de_produtores_volta_a_tela_do_produtor_no_mes()
    {
        var cliente = await _app.ClienteAutenticadoAsync();
        async Task<string> Pagina(string rota) => WebUtility.HtmlDecode(await cliente.GetStringAsync(rota));

        var comProdutorEMes = await Pagina($"/atividades/{_minuta}?de=produtores&produtor={_pedro}&mes=2026-10");
        var comProdutor = await Pagina($"/atividades/{_minuta}?de=produtores&produtor={_pedro}");
        var semProdutor = await Pagina($"/atividades/{_minuta}?de=produtores");
        var produtorQueNaoVale = await Pagina($"/atividades/{_minuta}?de=produtores&produtor=lixo");
        var naoEncontrada = await Pagina($"/atividades/{Guid.NewGuid()}?de=produtores&produtor={_pedro}&mes=2026-10");

        comProdutorEMes.Should().MatchRegex($"<a href=\"/produtores/{_pedro}\\?mes=2026-10\" class=\"aj-voltar\"><svg[^>]*>.*?</svg>Produtor</a>")
            .And.Contain("aria-label=\"Voltar para Produtor\"")
            .And.Contain("<h1 class=\"aj-titulo\">Minuta de acordo trabalhista</h1>");
        comProdutorEMes.Should().NotContain("<a href=\"/atividades\" class=\"aj-voltar\">");
        comProdutor.Should().MatchRegex($"<a href=\"/produtores/{_pedro}\" class=\"aj-voltar\"><svg[^>]*>.*?</svg>Produtor</a>");
        semProdutor.Should().MatchRegex("<a href=\"/produtores\" class=\"aj-voltar\"><svg[^>]*>.*?</svg>Produtores</a>")
            .And.Contain("aria-label=\"Voltar para Produtores\"");
        produtorQueNaoVale.Should().MatchRegex("<a href=\"/produtores\" class=\"aj-voltar\"><svg[^>]*>.*?</svg>Produtores</a>");
        naoEncontrada.Should().Contain("Atividade não encontrada.")
            .And.MatchRegex($"<a href=\"/produtores/{_pedro}\\?mes=2026-10\" class=\"aj-voltar\">");
    }

    [Fact]
    public async Task Atividade_sem_vinculos_nem_responsaveis_mostra_a_atrasada_e_os_vazios()
    {
        var html = await PaginaAsync($"/atividades/{_interna}");

        // A atrasada vai junto da situação, com ponto e sem ícone; sem área, a entrega fica sem a parte da área.
        BlocoDeVisao.De(html, "aj-desktop-tablet").Should().MatchRegex(
            "<div class=\"aj-titulo-da-ficha__situacao\">\\s*<span class=\"aj-etiqueta aj-etiqueta--criada[^\"]*\">Criada</span>\\s*" +
            "<span class=\"aj-etiqueta aj-etiqueta--atrasada[^\"]*\">Atrasada</span>\\s*" +
            "<span class=\"aj-titulo-da-ficha__entrega\">Entrega em 15/01/2020</span>\\s*</div>");
        var desktop = BlocoDeVisao.De(html, "aj-so-desktop");
        desktop.Should().Contain("<div><dt>Cliente</dt><dd>—</dd></div>").And.Contain("<div><dt>Processo</dt><dd>—</dd></div>")
            .And.Contain("<div><dt>Área</dt><dd>—</dd></div>").And.Contain("<div><dt>Revisor</dt><dd>—</dd></div>")
            .And.Contain("<div><dt>Complexidade</dt><dd>3</dd></div>");
        // A Diretoria escolhe os responsáveis pelo botão do vazio; o cabeçalho fica sem o "Alterar".
        html.Should().MatchRegex(
            "<div class=\"aj-painel__cabecalho\">\\s*<h2 id=\"titulo-dos-responsaveis\">Responsáveis</h2>\\s*</div>\\s*" +
            "<div class=\"aj-estado-lista\"><strong>Nenhum responsável.</strong><button type=\"button\" class=\"aj-botao aj-botao--secundario\" id=\"escolher-responsaveis\">Escolher responsáveis</button></div>\\s*" +
            "<p class=\"aj-ajuda\">Revisor: <strong>—</strong></p>");
        Grupos(desktop, "<span class=\"aj-historico__mudanca\">([^<]+)</span>").Should().Equal("Criada");
        // Um registro só: é o atual (cheio) e não tem traço para o seguinte.
        desktop.Should().Contain("<span class=\"aj-historico__ponto aj-historico__ponto--atual\"></span></div>")
            .And.NotContain("aj-historico__linha");
    }

    // ---- Ações da ficha ----

    /// <summary>Marina Couto, uma segunda diretora (para a atividade em que a Diretoria logada não é a revisora).</summary>
    private async Task<Guid> MarinaAsync()
    {
        var marina = await _app.ExecutarAsync(_admin, new CriarUsuario(
            "Marina Couto", "marina@x.com", "senha-da-marina", await _app.IdDoPerfilDiretorAsync(), null));
        marina.Sucesso.Should().BeTrue(marina.Mensagem);
        return marina.Valor;
    }

    /// <summary>"Parecer sobre o acordo", direcionada ao Pedro (parte pendente), com o revisor informado.</summary>
    private async Task<Guid> DirecionadaAoPedroAsync(Guid revisor)
    {
        var criada = await _app.ExecutarAsync(_admin, new SalvarAtividade(
            null, "Parecer sobre o acordo", "Analisar a proposta.", new DateOnly(2090, 6, 15), null, null, null, 1, false));
        criada.Sucesso.Should().BeTrue(criada.Mensagem);
        (await _app.ExecutarAsync(_admin, new DefinirResponsaveisDaAtividade(
            criada.Valor, [new ResponsavelEntrada(_pedro, null)], revisor))).Sucesso.Should().BeTrue();
        return criada.Valor;
    }

    /// <summary>Direcionada ao Pedro com a Diretoria revisora; o Pedro conclui e a Diretoria aprova.</summary>
    private async Task<Guid> ConcluidaAsync()
    {
        var id = await DirecionadaAoPedroAsync(_admin);
        (await _app.ExecutarAsync(_pedro, new ConcluirMinhaParte(id))).Sucesso.Should().BeTrue();
        (await _app.ExecutarAsync(_admin, new AprovarAtividade(id))).Sucesso.Should().BeTrue();
        return id;
    }

    /// <summary>
    /// O miolo da faixa de ações do desktop e do tablet (vazio quando a ficha não tem faixa). Com os divs do "Mais ações"
    /// do tablet dentro dela, o recorte acompanha a profundidade.
    /// </summary>
    private static string Faixa(string html) => BlocoDeVisao.De(html, "aj-painel__botoes aj-painel__botoes--faixa");

    /// <summary>A barra de voltar do mobile, que o layout desenha no encaixe da barra superior.</summary>
    private static string BarraDoMobile(string html) =>
        Regex.Match(html, "(?s)<header class=\"aj-barra-superior aj-barra-superior--voltar\">.*?</header>").Value;

    private static string MaisAcoes(string html) =>
        Regex.Match(BarraDoMobile(html), "(?s)<div class=\"aj-menu-acoes__lista\"[^>]*>(.*?)</div>").Groups[1].Value;

    private static string BarraFixa(string html) =>
        Regex.Match(BlocoDeVisao.De(html, "aj-so-mobile"), "(?s)<div class=\"aj-acoes aj-acoes--fixa\">(.*?)</div>").Groups[1].Value;

    /// <summary>O texto de cada link e botão do trecho, na ordem; o botão só de ícone não tem texto e fica de fora.</summary>
    private static List<string> Textos(string trecho) =>
        [.. Regex.Matches(trecho, ">([^<>]+)</(?:a|button)>").Select(m => m.Groups[1].Value.Trim()).Where(t => t.Length > 0)];

    [Fact]
    public async Task Caso_A_diretoria_revisora_de_atividade_feita_ve_aprovar_devolver_e_o_cadastro_sem_responsaveis()
    {
        var html = await PaginaAsync($"/atividades/{_minuta}");

        var faixa = Faixa(html);
        // Suspender e Cancelar atividade aparecem duas vezes: como botões no desktop e no "Mais ações" do tablet.
        Textos(faixa).Should().Equal(
            "Aprovar", "Devolver", "Editar", "Suspender", "Cancelar atividade", "Suspender", "Cancelar atividade", "Excluir");
        Textos(BlocoDeVisao.De(faixa, "aj-so-desktop")).Should().Equal("Suspender", "Cancelar atividade", "Excluir");
        Textos(BlocoDeVisao.De(faixa, "aj-so-tablet")).Should().Equal("Suspender", "Cancelar atividade");
        BlocoDeVisao.De(faixa, "aj-so-tablet").Should()
            .Contain("<button type=\"button\" class=\"aj-botao aj-botao--fantasma aj-botao--icone\" aria-label=\"Mais ações\" aria-expanded=\"false\"")
            .And.Contain("<button type=\"button\" class=\"aj-menu-acoes__item\">Suspender</button>")
            .And.Contain("<button type=\"button\" class=\"aj-menu-acoes__item\">Cancelar atividade</button>");
        faixa.Should()
            .MatchRegex("<button type=\"button\" class=\"aj-botao aj-botao--primario aj-botao--com-icone\"[^>]*><svg[^>]*>.*?</svg>Aprovar</button>")
            .And.MatchRegex("<button type=\"button\" class=\"aj-botao aj-botao--secundario aj-botao--com-icone\" id=\"devolver-faixa\"[^>]*><svg[^>]*>.*?</svg>Devolver</button>")
            .And.Contain("<span class=\"aj-so-desktop\"><span class=\"aj-painel__divisor\" aria-hidden=\"true\"></span></span>")
            .And.Contain($"<a href=\"/atividades/{_minuta}/editar\" class=\"aj-botao aj-botao--fantasma\">Editar</a>")
            .And.MatchRegex("<span class=\"aj-so-desktop\"><button type=\"button\" class=\"aj-botao aj-botao--perigo aj-botao--com-icone-menor aj-botao--ao-fim\"[^>]*><svg[^>]*>.*?</svg>Excluir</button></span>")
            .And.MatchRegex("<span class=\"aj-so-tablet\"><button type=\"button\" class=\"aj-botao aj-botao--perigo aj-botao--icone aj-botao--ao-fim\" aria-label=\"Excluir atividade\"[^>]*><svg[^>]*>.*?</svg></button></span>");
        faixa.Should().NotContain("Responsáveis").And.NotContain("Trocar revisor").And.NotContain("Concluir minha parte").And.NotContain("Reabrir");
        // Em Feita não se redefinem os responsáveis: o quadro só troca o revisor.
        html.Should().Contain("<button type=\"button\" class=\"aj-botao aj-botao--secundario\" id=\"alterar-responsaveis\">Trocar revisor</button>");

        BarraDoMobile(html).Should().Contain("aria-label=\"Mais ações\"").And.NotContain("aj-barra-superior__vazio");
        Textos(MaisAcoes(html)).Should().Equal("Editar", "Suspender", "Cancelar atividade", "Excluir");
        MaisAcoes(html).Should().Contain("<button type=\"button\" class=\"aj-menu-acoes__item aj-menu-acoes__item--perigo\"");
        Textos(BarraFixa(html)).Should().Equal("Devolver", "Aprovar");
        // Devolver abre um diálogo sobre a ficha: nem link para a tela antiga, nem o diálogo desenhado de antemão.
        html.Should().NotContain($"/atividades/{_minuta}/devolver").And.NotContain("<dialog class=\"aj-dialogo\"");
    }

    [Fact]
    public async Task Caso_B_diretoria_que_nao_e_revisora_ve_so_o_cadastro_com_responsaveis_e_sem_trocar_revisor()
    {
        var direcionada = await DirecionadaAoPedroAsync(await MarinaAsync());

        var html = await PaginaAsync($"/atividades/{direcionada}");

        var faixa = Faixa(html);
        Textos(faixa).Should().Equal("Editar", "Suspender", "Cancelar atividade", "Suspender", "Cancelar atividade", "Excluir");
        faixa.Should().NotContain("aj-painel__divisor").And.NotContain("Responsáveis").And.NotContain("Trocar revisor").And.NotContain("Aprovar");
        // Os responsáveis se escolhem no quadro, pelo "Alterar".
        html.Should().Contain("<button type=\"button\" class=\"aj-botao aj-botao--secundario\" id=\"alterar-responsaveis\">Alterar</button>");
        Textos(MaisAcoes(html)).Should().Equal("Editar", "Suspender", "Cancelar atividade", "Excluir");
        BlocoDeVisao.De(html, "aj-so-mobile").Should().Contain("<h2 class=\"aj-titulo\">Parecer sobre o acordo</h2>")
            .And.NotContain("aj-acoes--fixa");
    }

    [Fact]
    public async Task Caso_C_producao_com_a_parte_pendente_ve_so_concluir_minha_parte()
    {
        var direcionada = await DirecionadaAoPedroAsync(_admin);

        var html = await PaginaAsync($"/atividades/{direcionada}", comoPedro: true);

        var faixa = Faixa(html);
        Textos(faixa).Should().Equal("Concluir minha parte");
        faixa.Should().MatchRegex("<button type=\"button\" class=\"aj-botao aj-botao--primario aj-botao--com-icone\"[^>]*><svg[^>]*>.*?</svg>Concluir minha parte</button>");
        faixa.Should().NotContain("aj-painel__divisor").And.NotContain("Excluir");
        BarraDoMobile(html).Should().Contain("aria-label=\"Voltar para Atividades\"").And.Contain("aj-barra-superior__vazio")
            .And.NotContain("Mais ações");
        Textos(BarraFixa(html)).Should().Equal("Concluir minha parte");
    }

    [Fact]
    public async Task Caso_D_atividade_concluida_oferece_reabrir_e_o_cadastro()
    {
        var concluida = await ConcluidaAsync();

        var html = await PaginaAsync($"/atividades/{concluida}");

        var faixa = Faixa(html);
        Textos(faixa).Should().Equal("Reabrir", "Editar", "Excluir");
        faixa.Should().MatchRegex("<button type=\"button\" class=\"aj-botao aj-botao--secundario\" id=\"reabrir-faixa\"[^>]*>Reabrir</button>")
            .And.Contain("aj-painel__divisor");
        faixa.Should().NotContain("Trocar revisor").And.NotContain("Aprovar").And.NotContain("Devolver");
        Textos(MaisAcoes(html)).Should().Equal("Editar", "Excluir");
        Textos(BarraFixa(html)).Should().Equal("Reabrir");
        html.Should().NotContain($"/atividades/{concluida}/reabrir").And.NotContain("<dialog class=\"aj-dialogo\"");
    }

    /// <summary>
    /// "Emitir a certidão", criada pela Diretoria da solicitação da Carla (cliente Maria Silva), direcionada ao Pedro e com
    /// a Diretoria revisora.
    /// </summary>
    private async Task<(Guid Atividade, Guid Solicitacao)> DaSolicitacaoAsync()
    {
        var (carla, _) = await _app.CriarCarlaAsync();
        var aberta = await _app.ExecutarAsync(carla, new AbrirSolicitacao(
            "Preciso de uma certidão atualizada.", UrgenciaDaSolicitacao.Alta, []));
        aberta.Sucesso.Should().BeTrue(aberta.Mensagem);
        var lida = await _app.ExecutarAsync(_admin, new ObterSolicitacao(aberta.Valor));
        lida.Sucesso.Should().BeTrue(lida.Mensagem);

        var criada = await _app.ExecutarAsync(_admin, new CriarAtividadeDaSolicitacao(
            aberta.Valor, lida.Valor!.Versao, "Emitir a certidão", "Prazo de 15 dias.", new DateOnly(2090, 6, 15),
            null, null, 1, false, false, []));
        criada.Sucesso.Should().BeTrue(criada.Mensagem);
        (await _app.ExecutarAsync(_admin, new DefinirResponsaveisDaAtividade(
            criada.Valor, [new ResponsavelEntrada(_pedro, null)], _admin))).Sucesso.Should().BeTrue();
        return (criada.Valor, aberta.Valor);
    }

    // Suspender, retomar, cancelar e reativar abrem um diálogo sobre a ficha (princípio 1 de docs/principios-da-aplicacao.md):
    // as telas próprias de antes não existem mais.
    [Theory]
    [InlineData("suspender")]
    [InlineData("retomar")]
    [InlineData("cancelar")]
    [InlineData("reativar")]
    public async Task As_telas_de_mudanca_de_situacao_nao_existem_mais(string acao)
    {
        var cliente = await _app.ClienteAutenticadoAsync();

        var resposta = await cliente.GetAsync($"/atividades/{_minuta}/{acao}");

        resposta.StatusCode.Should().Be(HttpStatusCode.NotFound);
        WebUtility.HtmlDecode(await resposta.Content.ReadAsStringAsync()).Should().Contain("Página não encontrada");
    }

    [Fact]
    public async Task Atividade_da_solicitacao_leva_a_diretoria_de_volta_a_ela_e_a_producao_nao_ve_o_botao()
    {
        var (atividade, solicitacao) = await DaSolicitacaoAsync();

        var diretoria = await PaginaAsync($"/atividades/{atividade}");

        var faixa = Faixa(diretoria);
        Textos(faixa).Should().Equal(
            "Editar", "Ver solicitação", "Suspender", "Cancelar atividade", "Suspender", "Cancelar atividade", "Excluir");
        faixa.Should().Contain($"<a href=\"/solicitacoes/{solicitacao}\" class=\"aj-botao aj-botao--fantasma\">Ver solicitação</a>");
        Textos(MaisAcoes(diretoria)).Should().Equal("Editar", "Ver solicitação", "Suspender", "Cancelar atividade", "Excluir");
        MaisAcoes(diretoria).Should().Contain($"<a href=\"/solicitacoes/{solicitacao}\" class=\"aj-menu-acoes__item\">Ver solicitação</a>");

        // A Produção responsável abre a ficha, mas o servidor nem lhe entrega a solicitação de origem.
        var producao = await PaginaAsync($"/atividades/{atividade}", comoPedro: true);
        producao.Should().Contain("<h1 class=\"aj-titulo\">Emitir a certidão</h1>").And.NotContain("Atividade não encontrada.");
        producao.Should().NotContain("Ver solicitação").And.NotContain($"/solicitacoes/{solicitacao}");
    }

    [Fact]
    public async Task Atividade_sem_solicitacao_nao_mostra_ver_solicitacao()
    {
        var html = await PaginaAsync($"/atividades/{_minuta}");

        html.Should().Contain("<h1 class=\"aj-titulo\">Minuta de acordo trabalhista</h1>")
            .And.NotContain("Ver solicitação").And.NotContain("href=\"/solicitacoes/");
    }

    [Fact]
    public async Task Caso_E_producao_sem_acao_nao_tem_faixa_nem_mais_acoes_nem_barra_fixa()
    {
        var html = await PaginaAsync($"/atividades/{_minuta}", comoPedro: true);

        html.Should().Contain("<h1 class=\"aj-titulo\">Minuta de acordo trabalhista</h1>");
        BarraDoMobile(html).Should().Contain("aj-barra-superior__vazio");
        html.Should().NotContain("aj-painel__botoes--faixa").And.NotContain("Mais ações").And.NotContain("aj-acoes--fixa")
            .And.NotContain("/editar").And.NotContain("Excluir atividade");
    }
}
