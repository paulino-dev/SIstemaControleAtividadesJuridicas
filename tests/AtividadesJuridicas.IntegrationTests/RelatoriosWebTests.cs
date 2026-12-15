using System.Net;
using System.Text;
using AtividadesJuridicas.Application.Auditoria;
using AtividadesJuridicas.Application.Identidade;
using AtividadesJuridicas.Domain.Auditoria;
using AtividadesJuridicas.Infrastructure.Persistencia;
using AtividadesJuridicas.Web.Infra;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace AtividadesJuridicas.IntegrationTests;

/// <summary>O download dos relatórios por HTTP: anexo com nome e tipo, registro de acesso e erros sem página.</summary>
[Collection(ColecaoBanco.Nome)]
public class RelatoriosWebTests(BancoFixture banco) : IAsyncLifetime
{
    private readonly AplicacaoDeTeste _app = new(banco);
    private readonly FusoDoEscritorio _fuso = new("America/Sao_Paulo");
    private Guid _pedro;

    public async Task InitializeAsync() => _pedro = await _app.CriarPedroAsync();

    public async Task DisposeAsync() => await _app.DisposeAsync();

    private string MesCorrente() => DateOnly.FromDateTime(_fuso.ParaLocal(DateTime.UtcNow)).ToString("yyyy-MM");

    private string Endereco(Guid produtor, string? mes, string? formato) =>
        $"/relatorios/produtividade/{produtor}?mes={mes}&formato={formato}";

    private Task<List<RegistroAcesso>> AcessosAsync() => _app.EmEscopoAsync(null, sp =>
        sp.GetRequiredService<AppDbContext>().RegistrosAcesso.AsNoTracking()
            .Where(r => r.TipoRecurso == "Produtividade").OrderBy(r => r.Id).ToListAsync());

    private static async Task DeveSerVazia(HttpResponseMessage resposta, HttpStatusCode status)
    {
        resposta.StatusCode.Should().Be(status);
        var corpo = await resposta.Content.ReadAsStringAsync();
        corpo.Should().BeEmpty();
        resposta.Headers.Location.Should().BeNull();
    }

    [Theory]
    [InlineData("pdf", "application/pdf", ".pdf", "%PDF")]
    [InlineData("excel", "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", ".xlsx", "PK")]
    public async Task Diretor_baixa_pdf_e_excel_como_anexo_com_nome_e_tipo(
        string formato, string tipo, string extensao, string inicio)
    {
        var cliente = await _app.ClienteAutenticadoAsync();

        var resposta = await cliente.GetAsync(Endereco(_pedro, MesCorrente(), formato));

        resposta.StatusCode.Should().Be(HttpStatusCode.OK);
        resposta.Content.Headers.ContentType!.MediaType.Should().Be(tipo);
        resposta.Content.Headers.ContentDisposition!.DispositionType.Should().Be("attachment");
        resposta.Content.Headers.ContentDisposition.FileNameStar.Should()
            .Be($"produtividade-pedro-producao-{MesCorrente()}{extensao}");
        resposta.Headers.GetValues("X-Content-Type-Options").Should().Equal("nosniff");
        resposta.Headers.CacheControl!.NoStore.Should().BeTrue();
        var corpo = await resposta.Content.ReadAsByteArrayAsync();
        Encoding.ASCII.GetString(corpo, 0, inicio.Length).Should().Be(inicio);
    }

    [Fact]
    public async Task Download_grava_registro_de_acesso_baixou_com_mes_e_formato()
    {
        var cliente = await _app.ClienteAutenticadoAsync();
        var admin = await _app.IdDoUsuarioAsync(AplicacaoDeTeste.EmailDoAdmin);

        (await cliente.GetAsync(Endereco(_pedro, MesCorrente(), "pdf"))).StatusCode.Should().Be(HttpStatusCode.OK);

        var acesso = (await AcessosAsync()).Should().ContainSingle().Subject;
        acesso.Acao.Should().Be(AcaoDeAcesso.Baixou);
        acesso.RecursoId.Should().Be(_pedro);
        acesso.UsuarioId.Should().Be(admin);
        acesso.Detalhe.Should().Contain($"\"mes\":\"{MesCorrente()}\"").And.Contain("\"formato\":\"pdf\"");
    }

    [Fact]
    public async Task Producao_recebe_403_sem_corpo_e_o_acesso_negado_fica_registrado()
    {
        var cliente = await _app.ClienteAutenticadoAsync(AplicacaoDeTeste.EmailDoPedro, AplicacaoDeTeste.SenhaDoPedro);

        await DeveSerVazia(await cliente.GetAsync(Endereco(_pedro, MesCorrente(), "pdf")), HttpStatusCode.Forbidden);

        var negado = (await _app.EventosAsync(EventosDeSeguranca.AcessoNegado)).Should().ContainSingle().Subject;
        negado.UsuarioId.Should().Be(_pedro);
        (await AcessosAsync()).Should().BeEmpty();
    }

    [Fact]
    public async Task Produtor_inexistente_da_404_sem_corpo()
    {
        var cliente = await _app.ClienteAutenticadoAsync();

        await DeveSerVazia(await cliente.GetAsync(Endereco(Guid.CreateVersion7(), MesCorrente(), "pdf")), HttpStatusCode.NotFound);
    }

    [Theory]
    [InlineData("2026-13", "pdf")]
    [InlineData("1999-12", "pdf")]
    [InlineData("2999-01", "pdf")]
    [InlineData("", "pdf")]
    [InlineData(null, "doc")]
    public async Task Mes_ou_formato_invalidos_dao_400_sem_corpo(string? mes, string formato)
    {
        var cliente = await _app.ClienteAutenticadoAsync();

        await DeveSerVazia(await cliente.GetAsync(Endereco(_pedro, mes ?? MesCorrente(), formato)), HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Sem_sessao_da_401_sem_redirecionar()
    {
        await DeveSerVazia(
            await _app.NovoCliente().GetAsync(Endereco(_pedro, MesCorrente(), "pdf")), HttpStatusCode.Unauthorized);
        (await AcessosAsync()).Should().BeEmpty();
    }

    [Fact]
    public async Task Sessao_revogada_da_401_sem_redirecionar()
    {
        var admin = await _app.IdDoUsuarioAsync(AplicacaoDeTeste.EmailDoAdmin);
        var davi = await _app.ExecutarAsync(admin, new CriarUsuario(
            "Davi Diretor", "davi@x.com", "senha-do-davi", await _app.IdDoPerfilDiretorAsync(), null));
        davi.Sucesso.Should().BeTrue(davi.Mensagem);
        var cliente = await _app.ClienteAutenticadoAsync("davi@x.com", "senha-do-davi");
        (await cliente.GetAsync(Endereco(_pedro, MesCorrente(), "pdf"))).StatusCode.Should().Be(HttpStatusCode.OK);

        (await _app.ExecutarAsync(admin, new DefinirAtivoUsuario(davi.Valor, false))).Sucesso.Should().BeTrue();

        await DeveSerVazia(await cliente.GetAsync(Endereco(_pedro, MesCorrente(), "pdf")), HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Rota_que_nao_casa_sob_relatorios_da_404_sem_pagina()
    {
        var cliente = await _app.ClienteAutenticadoAsync();

        await DeveSerVazia(await cliente.GetAsync("/relatorios/produtividade/nao-e-um-id?mes=2026-01&formato=pdf"), HttpStatusCode.NotFound);
        await DeveSerVazia(await cliente.GetAsync("/relatorios/outro"), HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Documentos_sem_sessao_continuam_redirecionando_ao_login()
    {
        var resposta = await _app.NovoCliente().GetAsync($"/documentos/{Guid.CreateVersion7()}/baixar");

        resposta.StatusCode.Should().Be(HttpStatusCode.Redirect);
        resposta.Headers.Location!.AbsolutePath.Should().Be("/conta/entrar");
    }
}
