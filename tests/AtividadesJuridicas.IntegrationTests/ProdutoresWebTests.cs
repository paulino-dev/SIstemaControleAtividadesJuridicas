using System.Globalization;
using System.Net;
using System.Text.RegularExpressions;
using AtividadesJuridicas.Application.Atividades;
using AtividadesJuridicas.Application.Auditoria;
using AtividadesJuridicas.Application.Comum;
using AtividadesJuridicas.Application.Identidade;
using AtividadesJuridicas.Application.Relatorios;
using AtividadesJuridicas.Domain.Auditoria;
using AtividadesJuridicas.Domain.Identidade;
using AtividadesJuridicas.Infrastructure.Persistencia;
using AtividadesJuridicas.Web.Components.Produtores;
using AtividadesJuridicas.Web.Infra;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using ProdutoresPagina = AtividadesJuridicas.Web.Components.Pages.Produtores;

namespace AtividadesJuridicas.IntegrationTests;

/// <summary>Os meses que o painel oferece, o intervalo que cada um vira na consulta e os textos do painel.</summary>
public class RotulosDeProdutividadeTests
{
    private readonly FusoDoEscritorio _fuso = new("America/Sao_Paulo");

    [Fact]
    public void Lista_vai_do_mes_corrente_ate_o_mais_antigo_atravessando_a_virada_do_ano()
    {
        RotulosDeProdutividade.Lista(new DateOnly(2027, 2, 14), new DateOnly(2026, 11, 30)).Should().Equal(
            new DateOnly(2027, 2, 1), new DateOnly(2027, 1, 1), new DateOnly(2026, 12, 1), new DateOnly(2026, 11, 1));
    }

    [Fact]
    public void Lista_sem_historico_ou_com_mais_antigo_no_futuro_traz_so_o_mes_corrente()
    {
        var hoje = new DateOnly(2026, 10, 8);

        RotulosDeProdutividade.Lista(hoje, hoje).Should().Equal(new DateOnly(2026, 10, 1));
        RotulosDeProdutividade.Lista(hoje, new DateOnly(2026, 12, 1)).Should().Equal(new DateOnly(2026, 10, 1));
    }

    [Fact]
    public void Intervalo_e_o_mes_inteiro_no_fuso_do_escritorio_em_utc()
    {
        var (de, ate) = RotulosDeProdutividade.Intervalo(_fuso, new DateOnly(2026, 10, 17));

        de.Should().Be(new DateTime(2026, 10, 1, 3, 0, 0, DateTimeKind.Utc));
        ate.Should().Be(new DateTime(2026, 11, 1, 3, 0, 0, DateTimeKind.Utc));
        de.Kind.Should().Be(DateTimeKind.Utc);
        ate.Kind.Should().Be(DateTimeKind.Utc);
    }

    [Fact]
    public void Conclusao_no_fim_da_noite_do_ultimo_dia_pertence_ao_mes_que_termina()
    {
        // 30/09 23:30 em São Paulo já é 01/10 02:30 em UTC.
        var conclusao = new DateTime(2026, 10, 1, 2, 30, 0, DateTimeKind.Utc);
        var (deSetembro, ateSetembro) = RotulosDeProdutividade.Intervalo(_fuso, new DateOnly(2026, 9, 1));
        var (deOutubro, _) = RotulosDeProdutividade.Intervalo(_fuso, new DateOnly(2026, 10, 1));

        RotulosDeProdutividade.MesDe(_fuso, conclusao).Should().Be(new DateOnly(2026, 9, 1));
        (conclusao >= deSetembro && conclusao < ateSetembro).Should().BeTrue();
        (conclusao >= deOutubro).Should().BeFalse();
    }

    [Fact]
    public void Mes_com_mudanca_de_horario_tem_o_intervalo_certo_e_cabe_no_limite_da_consulta()
    {
        var novaYork = new FusoDoEscritorio("America/New_York");

        // Em Nova York o relógio volta em 01/11/2026: novembro tem uma hora a mais.
        var (de, ate) = RotulosDeProdutividade.Intervalo(novaYork, new DateOnly(2026, 11, 1));

        de.Should().Be(new DateTime(2026, 11, 1, 4, 0, 0, DateTimeKind.Utc));
        ate.Should().Be(new DateTime(2026, 12, 1, 5, 0, 0, DateTimeKind.Utc));
        (ate - de).Should().BeLessThan(TimeSpan.FromDays(ProdutividadeOpcoes.PeriodoMaximoEmDias));
    }

    [Fact]
    public void Textos_nao_dependem_da_cultura_da_thread()
    {
        var antes = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("ar-SA");   // outros algarismos e outro calendário

            RotulosDeProdutividade.Mes(new DateOnly(2026, 10, 1)).Should().Be("outubro/2026");
            RotulosDeProdutividade.Chave(new DateOnly(2026, 3, 1)).Should().Be("2026-03");
            RotulosDeProdutividade.Coluna(2).Should().Be("Complexidade 2");
            RotulosDeProdutividade.Grupo(new GrupoDeComplexidade(3, [])).Should().Be("Complexidade 3 (0)");
        }
        finally
        {
            CultureInfo.CurrentCulture = antes;
        }
    }

    [Fact]
    public void Chave_vai_e_volta_e_texto_estranho_e_recusado()
    {
        RotulosDeProdutividade.TentarLer("2026-03", out var mes).Should().BeTrue();
        mes.Should().Be(new DateOnly(2026, 3, 1));

        RotulosDeProdutividade.TentarLer("março", out _).Should().BeFalse();
        RotulosDeProdutividade.TentarLer("2026-13", out _).Should().BeFalse();
        RotulosDeProdutividade.TentarLer(null, out _).Should().BeFalse();
    }

    [Theory]
    [InlineData("2026-10", 2026, 10)]
    [InlineData("2026-12", 2026, 12)]
    [InlineData("2000-01", 2000, 1)]
    [InlineData(null, 2026, 12)]
    [InlineData("", 2026, 12)]
    [InlineData("lixo", 2026, 12)]
    [InlineData("2026-1", 2026, 12)]
    [InlineData("2026-13", 2026, 12)]
    [InlineData("2027-01", 2026, 12)]
    [InlineData("9999-12", 2026, 12)]
    [InlineData("1999-12", 2026, 12)]
    [InlineData("0001-01", 2026, 12)]
    public void Mes_do_endereco_aceita_mes_valido_ate_o_corrente(string? chave, int ano, int mes)
    {
        RotulosDeProdutividade.MesDoEndereco(chave, new DateOnly(2026, 12, 14)).Should().Be(new DateOnly(ano, mes, 1));
    }

    [Fact]
    public void Identificacao_e_contexto()
    {
        RotulosDeProdutividade.Contexto("Produção", null, true).Should().Be("Produção · sem OAB · Ativo");
        RotulosDeProdutividade.Contexto("Advogados", "AL 00001", false).Should().Be("Advogados · OAB AL 00001 · Inativo");
        RotulosDeProdutividade.Identificacao("Produção", "  ").Should().Be("Produção · sem OAB");
        RotulosDeProdutividade.Identificacao("Advogados", "AL 00001").Should().Be("Advogados · OAB AL 00001");
    }

    [Fact]
    public void Endereco_do_produtor()
    {
        var id = Guid.Parse("0199a3f2-7c1e-7000-8000-0000000000d1");

        RotulosDeProdutividade.EnderecoDoProdutor(id, null).Should().Be($"/produtores/{id}");
        RotulosDeProdutividade.EnderecoDoProdutor(id, new DateOnly(2026, 10, 1)).Should().Be($"/produtores/{id}?mes=2026-10");
    }

    [Fact]
    public void Endereco_de_exportacao()
    {
        var id = Guid.Parse("0199a3f2-7c1e-7000-8000-0000000000d1");

        RotulosDeProdutividade.EnderecoDeExportacao(id, new DateOnly(2026, 11, 1), FormatoDeRelatorio.Pdf)
            .Should().Be($"/relatorios/produtividade/{id}?mes=2026-11&formato=pdf");
        RotulosDeProdutividade.EnderecoDeExportacao(id, new DateOnly(2026, 1, 1), FormatoDeRelatorio.Excel)
            .Should().Be($"/relatorios/produtividade/{id}?mes=2026-01&formato=excel");
    }
}

[Collection(ColecaoBanco.Nome)]
public class ProdutoresWebTests(BancoFixture banco) : IAsyncLifetime
{
    private readonly AplicacaoDeTeste _app = new(banco);
    private readonly FusoDoEscritorio _fuso = new("America/Sao_Paulo");
    private Guid _admin;
    private Guid _pedro;

    public async Task InitializeAsync()
    {
        _admin = await _app.IdDoUsuarioAsync(AplicacaoDeTeste.EmailDoAdmin);
        _pedro = await _app.CriarPedroAsync();
    }

    public async Task DisposeAsync() => await _app.DisposeAsync();

    private DateOnly Hoje() => DateOnly.FromDateTime(_fuso.ParaLocal(DateTime.UtcNow));

    /// <summary>Uma atividade do Pedro concluída agora (o relógio é o real): cai no mês corrente.</summary>
    private async Task<Guid> ConcluidaAgoraAsync(string titulo, int complexidade)
    {
        var criada = await _app.ExecutarAsync(_admin, new SalvarAtividade(
            null, titulo, "Descrição.", new DateOnly(2090, 6, 15), null, null, null, complexidade, false));
        criada.Sucesso.Should().BeTrue(criada.Mensagem);
        (await _app.ExecutarAsync(_admin, new DefinirResponsaveisDaAtividade(
            criada.Valor, [new ResponsavelEntrada(_pedro, null)], _admin))).Sucesso.Should().BeTrue();
        (await _app.ExecutarAsync(_pedro, new ConcluirMinhaParte(criada.Valor))).Sucesso.Should().BeTrue();
        (await _app.ExecutarAsync(_admin, new AprovarAtividade(criada.Valor))).Sucesso.Should().BeTrue();
        return criada.Valor;
    }

    private static List<string> Textos(string html, string padrao) =>
        [.. Regex.Matches(html, padrao).Select(m => m.Groups[1].Value)];

    private static List<string> Meses(string html) => Textos(html, @"<option[^>]*>\s*([^<]*?)\s*</option>");

    // ---- Página ----

    [Fact]
    public async Task Diretor_ve_so_quem_e_de_producao_em_ordem_de_nome_com_os_inativos_marcados()
    {
        var producao = await _app.EmEscopoAsync(null, async sp =>
            (await sp.GetRequiredService<AppDbContext>().Perfis.AsNoTracking()
                .FirstAsync(p => p.Tipo == TipoPerfil.Producao && p.Ativo)).Id);
        var iara = await _app.ExecutarAsync(_admin, new CriarUsuario("Iara Inativa", "iara@x.com", "senha-da-iara", producao, null));
        iara.Sucesso.Should().BeTrue(iara.Mensagem);
        (await _app.ExecutarAsync(_admin, new DefinirAtivoUsuario(iara.Valor, false))).Sucesso.Should().BeTrue();
        var cliente = await _app.ClienteAutenticadoAsync();

        var html = WebUtility.HtmlDecode(await cliente.GetStringAsync("/produtores"));

        html.Should().Contain("<p class=\"aj-subtitulo\">2 produtores · 1 inativo</p>").And.NotContain("Acesso negado");
        html.Should().NotContain("aj-lado-a-lado").And.NotContain("Em acompanhamento").And.NotContain("<select")
            .And.NotContain("Produtividade —").And.NotContain("Escolha o produtor");
        var tabela = BlocoDeVisao.De(html, "aj-so-desktop");
        // As linhas, em ordem de nome: nome, perfil, OAB e situação. A diretora não está entre elas.
        Regex.Matches(tabela, "<tr[^>]*>\\s*<td class=\"aj-tabela__principal\">([^<]+)</td>\\s*<td>([^<]+)</td>\\s*<td class=\"aj-tabela__data\">([^<]+)</td>\\s*<td>([^<]+)</td>")
            .Select(m => $"{m.Groups[1].Value}|{m.Groups[2].Value}|{m.Groups[3].Value}|{m.Groups[4].Value}")
            .Should().Equal("Iara Inativa|Produção|—|Inativo", "Pedro Produção|Produção|—|Ativo");
        Regex.Matches(tabela, "<tr class=\"aj-tabela__linha--inativa\"").Count.Should().Be(1);
        tabela.Should().MatchRegex($"<a href=\"/produtores/{_pedro}\" class=\"aj-botao aj-botao--fantasma aj-botao--seta\" aria-label=\"Ver produtividade de Pedro Produção\">Ver produtividade\\s*<svg");
        // Tablet e celular: um cartão por produtor, que leva à tela dele.
        var cartoes = BlocoDeVisao.De(html, "aj-tablet-mobile");
        Regex.Matches(cartoes, "<a href=\"/produtores/[0-9a-f-]{36}\" class=\"aj-cartao[^\"]*\" aria-label=\"Ver produtividade de [^\"]+\">").Count.Should().Be(2);
        cartoes.Should().MatchRegex($"<a href=\"/produtores/{iara.Valor}\" class=\"aj-cartao aj-cartao--inativo\" aria-label=\"Ver produtividade de Iara Inativa\">")
            .And.Contain("<span class=\"aj-cartao__meta\">Produção · sem OAB</span>")
            .And.Contain("<span class=\"aj-cartao__nota\">Ver produtividade</span>")
            .And.Contain("<span class=\"aj-cartao__situacao\">Inativo</span>");
        // A linha de ajuda fica no desktop e no tablet; o celular fica sem ela.
        BlocoDeVisao.De(html, "aj-desktop-tablet").Should()
            .Contain("Produtividade: atividades concluídas no mês em que a pessoa é responsável, separadas por complexidade.");
    }

    [Fact]
    public async Task Producao_recebe_acesso_negado_e_nao_ve_a_lista()
    {
        var cliente = await _app.ClienteAutenticadoAsync(AplicacaoDeTeste.EmailDoPedro, AplicacaoDeTeste.SenhaDoPedro);

        var html = WebUtility.HtmlDecode(await cliente.GetStringAsync("/produtores"));

        html.Should().Contain("<h1 class=\"aj-titulo\">Produtores</h1>").And.Contain("Acesso negado").And.NotContain("Ver produtividade");
        (await _app.EventosAsync(EventosDeSeguranca.AcessoNegado)).Should().BeEmpty(
            "a página confere o perfil antes de pedir a lista de usuários");
    }

    [Fact]
    public async Task Falha_na_consulta_dos_usuarios_mostra_o_erro_com_tentar_de_novo_e_nao_acesso_negado()
    {
        var diretora = new UsuarioAutenticado(Guid.NewGuid(), "Diana Diretora", TipoPerfil.Diretoria, Guid.NewGuid(), null);
        var pedro = new UsuarioResumo(Guid.NewGuid(), "Pedro Produção", "pedro@x.com", Guid.NewGuid(), "Produção",
            TipoPerfil.Producao, null, true, null);
        var despachante = new DespachanteCombinado()
            .Responde<ObterMeuAcesso, UsuarioAutenticado?>(diretora)
            .Responde<ListarUsuarios, Resultado<IReadOnlyList<UsuarioResumo>>>(
                Resultado<IReadOnlyList<UsuarioResumo>>.Falha(TipoErro.Validacao, "Falha de teste."));

        var html = WebUtility.HtmlDecode(await TelaDeTeste.RenderizarComAsync<ProdutoresPagina>(despachante, []));

        html.Should().Contain("Falha de teste.").And.Contain(">Tentar de novo</button>").And.Contain("<h1 class=\"aj-titulo\">Produtores</h1>");
        html.Should().NotContain("Acesso negado").And.NotContain("Nenhum produtor.").And.NotContain("<table")
            .And.NotContain("aj-subtitulo\">");

        // O "Tentar de novo" refaz a consulta da lista: com a resposta certa, a lista aparece no lugar do erro.
        var depois = WebUtility.HtmlDecode(await TelaDeTeste.RenderizarEAgirAsync<ProdutoresPagina>(despachante, [], async tela =>
        {
            despachante.Responde<ListarUsuarios, Resultado<IReadOnlyList<UsuarioResumo>>>(Resultado<IReadOnlyList<UsuarioResumo>>.Ok([pedro]));
            await TelaDeTeste.ChamarAsync(tela, "TentarDeNovoAsync");
        }));

        depois.Should().Contain("<p class=\"aj-subtitulo\">1 produtor</p>").And.Contain("Pedro Produção");
        depois.Should().NotContain("Falha de teste.").And.NotContain("Tentar de novo");
    }

    private Task<int> RegistrosDeAcessoAsync() => _app.EmEscopoAsync(null, sp =>
        sp.GetRequiredService<AppDbContext>().RegistrosAcesso.AsNoTracking().CountAsync());

    [Theory]
    [InlineData("D")]
    [InlineData("N")]
    [InlineData("MAIUSCULO")]
    public async Task Endereco_antigo_com_guid_redireciona_antes_de_qualquer_consulta(string formato)
    {
        var cliente = await _app.ClienteAutenticadoAsync();
        var antes = await RegistrosDeAcessoAsync();
        var valor = formato == "MAIUSCULO" ? _pedro.ToString().ToUpperInvariant() : _pedro.ToString(formato);

        var resposta = await cliente.GetAsync($"/produtores?produtor={valor}");

        resposta.StatusCode.Should().Be(HttpStatusCode.Redirect);
        resposta.Headers.Location!.ToString().Should().EndWith($"/produtores/{_pedro}");
        (await RegistrosDeAcessoAsync()).Should().Be(antes, "o redirecionamento vem antes de qualquer consulta");
    }

    [Fact]
    public async Task Endereco_antigo_com_texto_abre_a_lista()
    {
        var cliente = await _app.ClienteAutenticadoAsync();

        var html = WebUtility.HtmlDecode(await cliente.GetStringAsync("/produtores?produtor=lixo"));

        html.Should().Contain("<p class=\"aj-subtitulo\">1 produtor</p>").And.Contain("Pedro Produção");
        var acessos = await _app.EmEscopoAsync(null, sp =>
            sp.GetRequiredService<AppDbContext>().RegistrosAcesso.AsNoTracking().CountAsync(a => a.TipoRecurso == "Produtividade"));
        acessos.Should().Be(0);
    }

    [Fact]
    public async Task Menu_mostra_produtores_so_para_a_diretoria()
    {
        var doDiretor = await _app.ClienteAutenticadoAsync();
        var doPedro = await _app.ClienteAutenticadoAsync(AplicacaoDeTeste.EmailDoPedro, AplicacaoDeTeste.SenhaDoPedro);

        (await doDiretor.GetStringAsync("/")).Should().Contain("href=\"/produtores\"");
        (await doPedro.GetStringAsync("/")).Should().NotContain("href=\"/produtores\"");
    }

    [Fact]
    public async Task Anonimo_e_redirecionado_ao_login()
    {
        var resposta = await _app.NovoCliente().GetAsync("/produtores");

        resposta.StatusCode.Should().Be(HttpStatusCode.Redirect);
        resposta.Headers.Location!.AbsolutePath.Should().Be("/conta/entrar");
    }

    // ---- Tela do produtor ----

    private string ChaveDoMesCorrente => RotulosDeProdutividade.Chave(RotulosDeProdutividade.MesDe(Hoje()));

    /// <summary>Uma atividade concluída do Pedro com a conclusão acertada para o instante informado.</summary>
    private async Task ConcluidaEmAsync(string titulo, DateTime concluidaEm)
    {
        var id = await ConcluidaAgoraAsync(titulo, 2);
        await _app.EmEscopoAsync(null, async sp =>
        {
            var db = sp.GetRequiredService<AppDbContext>();
            var atividade = await db.Atividades.SingleAsync(a => a.Id == id);
            db.Entry(atividade).Property(a => a.ConcluidaEm).CurrentValue = concluidaEm;
            return await db.SaveChangesAsync();
        });
    }

    private Task<int> AcessosDeProdutividadeAsync() => _app.EmEscopoAsync(null, sp =>
        sp.GetRequiredService<AppDbContext>().RegistrosAcesso.AsNoTracking().CountAsync(a => a.TipoRecurso == "Produtividade"));

    private async Task<string> TelaAsync(string endereco, HttpClient? cliente = null) =>
        WebUtility.HtmlDecode(await (cliente ?? await _app.ClienteAutenticadoAsync()).GetStringAsync(endereco));

    [Fact]
    public async Task Tela_do_produtor_mostra_o_cabecalho_e_o_painel()
    {
        var cliente = await _app.ClienteAutenticadoAsync();
        var listagensAntes = await _app.EmEscopoAsync(null, sp => sp.GetRequiredService<AppDbContext>().RegistrosAcesso.AsNoTracking()
            .CountAsync(a => a.TipoRecurso == "Usuario" && a.Acao == AcaoDeAcesso.Listou));

        var html = await TelaAsync($"/produtores/{_pedro}", cliente);

        html.Should().Contain("<title>Pedro Produção</title>")
            .And.Contain("<h1 class=\"aj-titulo\">Pedro Produção</h1>")
            .And.Contain("<p class=\"aj-subtitulo\">Produção · sem OAB · Ativo</p>")
            .And.MatchRegex("<a href=\"/produtores\" class=\"aj-voltar\"><svg[^>]*>.*?</svg>Produtores</a>")
            .And.Contain("<h2>Produtividade</h2>")
            .And.MatchRegex("<div class=\"aj-painel__botoes aj-painel__botoes--centralizados\">\\s*<div class=\"aj-desktop-tablet\"><label class=\"aj-campo-filtro\"><span>Mês</span><select");
        BlocoDeVisao.De(html, "aj-so-mobile").Should()
            .Contain("<div class=\"aj-linha-filtros\"><label class=\"aj-campo-filtro\"><span>Mês</span><select");
        html.Should().NotContain("style=").And.NotContain("aj-lado-a-lado").And.NotContain("Produtividade —");
        (await _app.EmEscopoAsync(null, sp => sp.GetRequiredService<AppDbContext>().RegistrosAcesso.AsNoTracking()
            .CountAsync(a => a.TipoRecurso == "Usuario" && a.Acao == AcaoDeAcesso.Listou)))
            .Should().Be(listagensAntes, "a tela do produtor não lista os usuários");
    }

    [Fact]
    public async Task Tela_do_produtor_inativo_e_com_oab()
    {
        var producao = await _app.EmEscopoAsync(null, async sp =>
            (await sp.GetRequiredService<AppDbContext>().Perfis.AsNoTracking()
                .FirstAsync(p => p.Tipo == TipoPerfil.Producao && p.Ativo)).Id);
        var iara = await _app.ExecutarAsync(_admin, new CriarUsuario("Iara Inativa", "iara@x.com", "senha-da-iara", producao, null));
        (await _app.ExecutarAsync(_admin, new DefinirAtivoUsuario(iara.Valor, false))).Sucesso.Should().BeTrue();
        var olga = await _app.ExecutarAsync(_admin, new CriarUsuario("Olga Oab", "olga@x.com", "senha-da-olga", producao, "AL 12345"));

        (await TelaAsync($"/produtores/{iara.Valor}")).Should().Contain("<p class=\"aj-subtitulo\">Produção · sem OAB · Inativo</p>");
        (await TelaAsync($"/produtores/{olga.Valor}")).Should().Contain("<p class=\"aj-subtitulo\">Produção · OAB AL 12345 · Ativo</p>");
    }

    [Theory]
    [InlineData("novo")]
    [InlineData("vazio")]
    [InlineData("admin")]
    [InlineData("portal")]
    public async Task Quem_nao_e_produtor_ve_nao_encontrado_sem_registro(string quem)
    {
        var id = quem switch
        {
            "novo" => Guid.NewGuid(),
            "vazio" => Guid.Empty,
            "admin" => _admin,
            _ => (await _app.CriarCarlaAsync()).UsuarioId,
        };

        var html = await TelaAsync($"/produtores/{id}");

        html.Should().Contain("Produtor não encontrado.").And.Contain("<h1 class=\"aj-titulo\">Produtor</h1>")
            .And.MatchRegex("<a href=\"/produtores\" class=\"aj-voltar\">")
            .And.NotContain("aj-blocos");
        (await AcessosDeProdutividadeAsync()).Should().Be(0);
    }

    [Fact]
    public async Task Producao_recebe_acesso_negado_sem_consultar()
    {
        var cliente = await _app.ClienteAutenticadoAsync(AplicacaoDeTeste.EmailDoPedro, AplicacaoDeTeste.SenhaDoPedro);

        var html = await TelaAsync($"/produtores/{_pedro}", cliente);

        html.Should().Contain("Acesso negado.").And.NotContain("aj-blocos").And.NotContain("<h1 class=\"aj-titulo\">Pedro Produção</h1>");
        (await _app.EventosAsync(EventosDeSeguranca.AcessoNegado)).Should().BeEmpty();
        (await AcessosDeProdutividadeAsync()).Should().Be(0);
    }

    [Fact]
    public async Task Anonimo_na_tela_do_produtor_vai_ao_login()
    {
        var resposta = await _app.NovoCliente().GetAsync($"/produtores/{_pedro}");

        resposta.StatusCode.Should().Be(HttpStatusCode.Redirect);
        resposta.Headers.Location!.AbsolutePath.Should().Be("/conta/entrar");
    }

    [Fact]
    public async Task Abrir_a_tela_fica_no_registro_de_consultas()
    {
        await TelaAsync($"/produtores/{_pedro}");

        // A pré-renderização e o circuito podem gravar dois: não se conta, só se confere que há.
        var acessos = await _app.EmEscopoAsync(null, sp =>
            sp.GetRequiredService<AppDbContext>().RegistrosAcesso.AsNoTracking().ToListAsync());
        acessos.Should().Contain(a => a.TipoRecurso == "Produtividade" && a.Acao == AcaoDeAcesso.Visualizou
            && a.RecursoId == _pedro && a.UsuarioId == _admin);
    }

    [Fact]
    public async Task Abre_no_mes_corrente_com_os_totais_e_as_atividades_de_cada_complexidade()
    {
        var peticao = await ConcluidaAgoraAsync("Petição simples", 1);
        await ConcluidaAgoraAsync("Parecer difícil", 3);
        await ConcluidaAgoraAsync("Recurso difícil", 3);
        var mesCorrente = RotulosDeProdutividade.Mes(RotulosDeProdutividade.MesDe(Hoje()));

        var html = await TelaAsync($"/produtores/{_pedro}");

        // Sem conclusão mais antiga, o seletor traz só o mês corrente, e ele está escolhido. O campo do desktop e do
        // tablet e o do celular trazem as mesmas opções.
        var desktop = BlocoDeVisao.De(html, "aj-desktop-tablet");
        Meses(desktop).Should().Equal(mesCorrente);
        Textos(desktop, @"<option[^>]*selected[^>]*>\s*([^<]*?)\s*</option>").Should().Equal(mesCorrente);
        Meses(BlocoDeVisao.De(html, "aj-so-mobile")).Should().Equal(Meses(desktop));

        // Totais, na ordem dos blocos: complexidade 1, 2, 3 e o total (em destaque).
        Textos(html, "<div class=\"aj-bloco[^\"]*\">\\s*<span class=\"aj-ajuda\">(Complexidade \\d|Total)</span>")
            .Should().Equal("Complexidade 1", "Complexidade 2", "Complexidade 3", "Total");
        Textos(html, "<span class=\"aj-ajuda\">(?:Complexidade \\d|Total)</span>\\s*<b>(\\d+)</b>")
            .Should().Equal("1", "0", "2", "3");
        html.Should().MatchRegex("<div class=\"aj-bloco aj-bloco--destaque\">\\s*<span class=\"aj-ajuda\">Total</span>\\s*<b>3</b>");

        Textos(html, @"<h3>\s*([^<]*?)\s*</h3>")
            .Should().Equal("Complexidade 1 (1)", "Complexidade 2 (0)", "Complexidade 3 (2)");
        BlocoDeVisao.De(html, "aj-so-desktop").Should().Contain("<td class=\"aj-tabela__principal\">Petição simples</td>");
        BlocoDeVisao.De(html, "aj-tablet-mobile").Should().Contain("<span class=\"aj-linha__titulo\">Petição simples</span>");
        // Dentro do grupo, da conclusão mais antiga para a mais recente.
        html.IndexOf("Parecer difícil", StringComparison.Ordinal).Should().BePositive()
            .And.BeLessThan(html.IndexOf("Recurso difícil", StringComparison.Ordinal));
        // Só o grupo vazio diz que está vazio.
        Regex.Matches(html, "Nenhuma atividade\\.").Count.Should().Be(1);
        // "Abrir" (desktop) e a linha (tablet e mobile) levam à ficha, que volta à tela do produtor no mesmo mês.
        var ficha = $"/atividades/{peticao}?de=produtores&produtor={_pedro}&mes={ChaveDoMesCorrente}";
        BlocoDeVisao.De(html, "aj-so-desktop").Should()
            .Contain($"<a href=\"{ficha}\" class=\"aj-botao aj-botao--fantasma aj-botao--seta\">Abrir<svg");
        BlocoDeVisao.De(html, "aj-tablet-mobile").Should()
            .Contain($"<a href=\"{ficha}\" class=\"aj-linha aj-linha--link\"><span class=\"aj-linha__texto\"><span class=\"aj-linha__titulo\">Petição simples</span>");
        html.Should().Contain("Concluída em").And.NotContain(">Tentar de novo</button>").And.NotContain("role=\"status\">Carregando");
    }

    [Fact]
    public async Task Quem_nunca_concluiu_ve_zeros_e_so_o_mes_corrente()
    {
        var html = await TelaAsync($"/produtores/{_pedro}");

        Textos(html, "<span class=\"aj-ajuda\">(?:Complexidade \\d|Total)</span>\\s*<b>(\\d+)</b>")
            .Should().Equal("0", "0", "0", "0");
        Regex.Matches(html, "Nenhuma atividade\\.").Count.Should().Be(3);
        Meses(BlocoDeVisao.De(html, "aj-desktop-tablet")).Should().Equal(RotulosDeProdutividade.Mes(RotulosDeProdutividade.MesDe(Hoje())));
    }

    [Fact]
    public async Task Oferece_os_meses_desde_a_primeira_conclusao_e_o_mes_do_endereco_escolhe()
    {
        var haTresMeses = DateTime.UtcNow.AddMonths(-3);
        await ConcluidaEmAsync("De três meses atrás", haTresMeses);
        var mesAntigo = RotulosDeProdutividade.MesDe(_fuso, haTresMeses);
        var esperados = RotulosDeProdutividade.Lista(Hoje(), mesAntigo);
        var selecionado = @"<option[^>]*selected[^>]*>\s*([^<]*?)\s*</option>";

        var corrente = await TelaAsync($"/produtores/{_pedro}");
        var doEndereco = await TelaAsync($"/produtores/{_pedro}?mes={RotulosDeProdutividade.Chave(mesAntigo)}");

        esperados.Count.Should().BeGreaterThan(1);
        var desktop = BlocoDeVisao.De(corrente, "aj-desktop-tablet");
        Meses(desktop).Should().Equal(esperados.Select(RotulosDeProdutividade.Mes));
        Meses(BlocoDeVisao.De(corrente, "aj-so-mobile")).Should().Equal(Meses(desktop));
        // Sem mês no endereço, a tela abre no mês corrente, e a atividade antiga não é dele.
        Textos(desktop, selecionado).Should().Equal(RotulosDeProdutividade.Mes(esperados[0]));
        corrente.Should().NotContain("De três meses atrás");
        // Com o mês no endereço, ele vem escolhido nos dois seletores, com a atividade dele e o link que o leva adiante.
        Textos(BlocoDeVisao.De(doEndereco, "aj-desktop-tablet"), selecionado).Should().Equal(RotulosDeProdutividade.Mes(mesAntigo));
        Textos(BlocoDeVisao.De(doEndereco, "aj-so-mobile"), selecionado).Should().Equal(RotulosDeProdutividade.Mes(mesAntigo));
        doEndereco.Should().Contain("De três meses atrás").And.Contain($"&mes={RotulosDeProdutividade.Chave(mesAntigo)}\"");
    }

    [Theory]
    [InlineData("lixo")]
    [InlineData("2026-1")]
    [InlineData("seguinte")]
    [InlineData("0001-01")]
    [InlineData("1999-12")]
    public async Task Mes_estranho_ou_futuro_no_endereco_mostra_o_corrente(string mes)
    {
        await ConcluidaEmAsync("Do mês passado", DateTime.UtcNow.AddMonths(-1));
        var valor = mes == "seguinte" ? RotulosDeProdutividade.Chave(RotulosDeProdutividade.MesDe(Hoje()).AddMonths(1)) : mes;

        var html = await TelaAsync($"/produtores/{_pedro}?mes={valor}");

        Textos(BlocoDeVisao.De(html, "aj-desktop-tablet"), @"<option[^>]*selected[^>]*>\s*([^<]*?)\s*</option>")
            .Should().Equal(RotulosDeProdutividade.Mes(RotulosDeProdutividade.MesDe(Hoje())));
        html.Should().NotContain("Do mês passado");
    }

    [Fact]
    public async Task Mes_antigo_sem_conclusao_mostra_zeros_e_estende_o_seletor()
    {
        var html = await TelaAsync($"/produtores/{_pedro}?mes=2000-01");

        Textos(html, "<span class=\"aj-ajuda\">(?:Complexidade \\d|Total)</span>\\s*<b>(\\d+)</b>")
            .Should().Equal("0", "0", "0", "0");
        Meses(BlocoDeVisao.De(html, "aj-desktop-tablet"))[^1].Should().Be("janeiro/2000");
    }
    [Fact]
    public async Task Painel_com_numeros_oferece_pdf_e_excel_do_mes_exibido()
    {
        await ConcluidaEmAsync("Do mês passado", DateTime.UtcNow.AddMonths(-1));
        var mes = RotulosDeProdutividade.Chave(RotulosDeProdutividade.MesDe(Hoje()).AddMonths(-1));

        var html = await TelaAsync($"/produtores/{_pedro}?mes={mes}");

        // Dentro do contêiner centralizado do cabeçalho, depois do Mês do desktop e do tablet, fora dele.
        html.Should().MatchRegex(
            "<div class=\"aj-painel__botoes aj-painel__botoes--centralizados\">\\s*<div class=\"aj-desktop-tablet\">.*?</select></label></div>\\s*" +
            "<div class=\"aj-painel__botoes\" role=\"group\" aria-label=\"Exportar relatório\">");
        foreach (var (formato, texto) in new[] { ("pdf", "PDF"), ("excel", "Excel") })
        {
            html.Should().MatchRegex(
                $"<a href=\"/relatorios/produtividade/{_pedro}\\?mes={mes}&formato={formato}\" download data-enhance-nav=\"false\" " +
                $"aria-label=\"Exportar em {texto}\" class=\"aj-botao aj-botao--secundario aj-botao--compacto aj-botao--com-icone\"><svg[^>]*>.*?</svg>{texto}</a>");
        }
    }
}
