using System.Net;
using System.Text;
using AtividadesJuridicas.Application.Agenda;
using AtividadesJuridicas.Application.Atividades;
using AtividadesJuridicas.Application.Cadastros;
using AtividadesJuridicas.Application.Identidade;
using AtividadesJuridicas.Domain.Agenda;
using AtividadesJuridicas.Domain.Cadastros;
using AtividadesJuridicas.Domain.Identidade;
using AtividadesJuridicas.Infrastructure.Persistencia;
using AtividadesJuridicas.Web.Infra;
using ClosedXML.Excel;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace AtividadesJuridicas.IntegrationTests;

/// <summary>O download do relatório do cliente por HTTP (spec do relatório do cliente, seção 7) e o que não pode vazar.</summary>
[Collection(ColecaoBanco.Nome)]
public class RelatorioDoClienteWebTests(BancoFixture banco) : IAsyncLifetime
{
    private const string Cnj = "1234567-85.2024.8.02.0001";

    private readonly AplicacaoDeTeste _app = new(banco);
    private readonly FusoDoEscritorio _fuso = new("America/Sao_Paulo");
    private Guid _diana, _pedro, _ana;

    public async Task InitializeAsync()
    {
        _pedro = await _app.CriarPedroAsync();
        _diana = await _app.IdDoUsuarioAsync(AplicacaoDeTeste.EmailDoAdmin);
        var ana = await _app.ExecutarAsync(_diana, new SalvarClientePessoaFisica(
            null, new DadosDoClienteEntrada("Ana Beatriz Moura", null, null, new EnderecoEntrada(), null), "285.741.963-55",
            null, null));
        ana.Sucesso.Should().BeTrue(ana.Mensagem);
        _ana = ana.Valor;
    }

    public async Task DisposeAsync() => await _app.DisposeAsync();

    private DateOnly Hoje() => DateOnly.FromDateTime(_fuso.ParaLocal(DateTime.UtcNow));

    private string Endereco(Guid cliente, string? versao = "cliente", string? formato = "pdf", string? de = null, string? ate = null)
    {
        var hoje = Hoje();
        return $"/relatorios/clientes/{cliente}?de={de ?? new DateOnly(hoje.Year, hoje.Month, 1).ToString("yyyy-MM-dd")}" +
               $"&ate={ate ?? hoje.ToString("yyyy-MM-dd")}&versao={versao}&formato={formato}";
    }

    private static async Task DeveSerVazia(HttpResponseMessage resposta, HttpStatusCode status)
    {
        resposta.StatusCode.Should().Be(status);
        (await resposta.Content.ReadAsStringAsync()).Should().BeEmpty();
        resposta.Headers.Location.Should().BeNull();
    }

    private static string TextoDoExcel(byte[] bytes)
    {
        using var livro = new XLWorkbook(new MemoryStream(bytes));
        return string.Join("\n", livro.Worksheets.SelectMany(a => a.CellsUsed().Select(c => c.GetString())));
    }

    [Theory]
    [InlineData("pdf", "application/pdf", ".pdf", "%PDF")]
    [InlineData("excel", "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", ".xlsx", "PK")]
    public async Task Diretoria_baixa_pdf_e_excel_como_anexo(string formato, string tipo, string extensao, string inicio)
    {
        var cliente = await _app.ClienteAutenticadoAsync();
        var hoje = Hoje();

        var resposta = await cliente.GetAsync(Endereco(_ana, "interna", formato));

        resposta.StatusCode.Should().Be(HttpStatusCode.OK);
        resposta.Content.Headers.ContentType!.MediaType.Should().Be(tipo);
        resposta.Content.Headers.ContentDisposition!.DispositionType.Should().Be("attachment");
        resposta.Content.Headers.ContentDisposition.FileNameStar.Should().Be(
            $"relatorio-cliente-{new DateOnly(hoje.Year, hoje.Month, 1):yyyy-MM-dd}-a-{hoje:yyyy-MM-dd}-interno-ana-beatriz-moura{extensao}");
        resposta.Headers.GetValues("X-Content-Type-Options").Should().Equal("nosniff");
        resposta.Headers.CacheControl!.NoStore.Should().BeTrue();
        var corpo = await resposta.Content.ReadAsByteArrayAsync();
        Encoding.ASCII.GetString(corpo, 0, inicio.Length).Should().Be(inicio);
    }

    [Fact]
    public async Task Cliente_sem_nada_no_periodo_gera_os_dois_arquivos()
    {
        var cliente = await _app.ClienteAutenticadoAsync();

        var pdf = await cliente.GetAsync(Endereco(_ana, "cliente", "pdf"));
        var excel = await cliente.GetAsync(Endereco(_ana, "interna", "excel"));

        pdf.StatusCode.Should().Be(HttpStatusCode.OK);
        excel.StatusCode.Should().Be(HttpStatusCode.OK);
        RelatorioDeExemplo.Texto(await pdf.Content.ReadAsByteArrayAsync())
            .Should().Contain("Nenhuma atividade no período.").And.Contain("Nenhuma solicitação no período.");
        TextoDoExcel(await excel.Content.ReadAsByteArrayAsync())
            .Should().Contain("Nenhum processo.").And.Contain("Nenhum compromisso marcado.");
    }

    [Fact]
    public async Task Producao_e_usuario_de_cliente_recebem_403()
    {
        var producao = await _app.ClienteAutenticadoAsync(AplicacaoDeTeste.EmailDoPedro, AplicacaoDeTeste.SenhaDoPedro);
        await _app.CriarCarlaAsync();
        var carla = await _app.ClienteAutenticadoAsync(UsuariosDeClienteDeTeste.EmailDaCarla, UsuariosDeClienteDeTeste.SenhaDaCarla);

        await DeveSerVazia(await producao.GetAsync(Endereco(_ana)), HttpStatusCode.Forbidden);
        await DeveSerVazia(await producao.GetAsync(Endereco(_ana, "outra", "doc", "lixo")), HttpStatusCode.Forbidden);
        await DeveSerVazia(await carla.GetAsync(Endereco(_ana)), HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Cliente_inexistente_404()
    {
        var cliente = await _app.ClienteAutenticadoAsync();

        await DeveSerVazia(await cliente.GetAsync(Endereco(Guid.CreateVersion7())), HttpStatusCode.NotFound);
    }

    [Theory]
    [InlineData("cliente", "pdf", "", null)]
    [InlineData("cliente", "pdf", "2026-13-01", null)]
    [InlineData("outra", "pdf", null, null)]
    [InlineData("cliente", "doc", null, null)]
    [InlineData("cliente", "pdf", null, "2999-01-01")]
    public async Task Parametros_invalidos_400(string versao, string formato, string? de, string? ate)
    {
        var cliente = await _app.ClienteAutenticadoAsync();

        await DeveSerVazia(await cliente.GetAsync(Endereco(_ana, versao, formato, de, ate)), HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Sem_sessao_da_401_sem_redirecionar()
    {
        await DeveSerVazia(await _app.NovoCliente().GetAsync(Endereco(_ana)), HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Endereco_do_dialogo_e_o_da_rota()
    {
        var hoje = Hoje();
        var cliente = await _app.ClienteAutenticadoAsync();

        var resposta = await cliente.GetAsync(RelatoriosEndpoints.DoCliente(
            _ana, new DateOnly(hoje.Year, hoje.Month, 1), hoje, Application.Relatorios.Cliente.VersaoDoRelatorioDoCliente.ParaOCliente,
            Application.Relatorios.FormatoDeRelatorio.Excel));

        resposta.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Versao_do_cliente_nao_vaza_nos_arquivos()
    {
        var producao = await _app.EmEscopoAsync(null, async sp =>
            (await sp.GetRequiredService<AppDbContext>().Perfis.AsNoTracking()
                .SingleAsync(p => p.Tipo == TipoPerfil.Producao && p.Ativo)).Id);
        var rafael = (await _app.ExecutarAsync(_diana, new CriarUsuario(
            "Rafael Sentinela", "rafael@x.com", "senha-do-rafael", producao, null))).Valor;
        var area = (await _app.ExecutarAsync(_diana, new SalvarAreaAtuacao(null, "Trabalhista"))).Valor;
        var processo = await _app.ExecutarAsync(_diana, new SalvarProcesso(
            null, new DadosDoProcessoEntrada(Cnj, "Processo Sentinela", area, null, null, "Parte Sentinela", null, null, null),
            [new ClienteDoProcessoEntrada(_ana, PoloProcessual.Passivo)]));
        processo.Sucesso.Should().BeTrue(processo.Mensagem);

        var atividade = (await _app.ExecutarAsync(_diana, new SalvarAtividade(
            null, "Contestação", "Descrição SENTINELA-DESCRICAO", Hoje().AddDays(10), _ana, processo.Valor, area, 1, Urgente: true))).Valor;
        (await _app.ExecutarAsync(_diana, new DefinirResponsaveisDaAtividade(
            atividade, [new ResponsavelEntrada(rafael, "SENTINELA-DIRECIONAMENTO")], _diana))).Sucesso.Should().BeTrue();
        (await _app.ExecutarAsync(_diana, new CancelarAtividade(atividade, "SENTINELA-MOTIVO"))).Sucesso.Should().BeTrue();
        var inicioDaAudiencia = DateTime.UtcNow.AddDays(3);
        (await _app.ExecutarAsync(_diana, new SalvarEvento(
            null, "Audiência Sentinela", null, null, TipoEvento.Audiencia, inicioDaAudiencia, 60, _ana, null, null,
            [rafael]))).Sucesso.Should().BeTrue();
        (await _app.ExecutarAsync(_diana, new RegistrarConsultaDoProcesso(
            processo.Valor, DateTime.UtcNow.AddMinutes(-5), null, "Andamento Sentinela."))).Sucesso.Should().BeTrue();

        var cliente = await _app.ClienteAutenticadoAsync();
        // A marca Urgente (#12) também nunca chega ao relatório do cliente.
        string[] sentinelas = ["Sentinela", "SENTINELA", "Diana Diretora", "285.741.963-55", "Urgente"];

        var pdfDoCliente = RelatorioDeExemplo.Texto(await (await cliente.GetAsync(Endereco(_ana, "cliente", "pdf"))).Content.ReadAsByteArrayAsync());
        var excelDoCliente = TextoDoExcel(await (await cliente.GetAsync(Endereco(_ana, "cliente", "excel"))).Content.ReadAsByteArrayAsync());
        var pdfInterno = RelatorioDeExemplo.Texto(await (await cliente.GetAsync(Endereco(_ana, "interna", "pdf"))).Content.ReadAsByteArrayAsync());
        var excelInterno = TextoDoExcel(await (await cliente.GetAsync(Endereco(_ana, "interna", "excel"))).Content.ReadAsByteArrayAsync());

        pdfDoCliente.Should().Contain("Contestação").And.Contain(Cnj).And.Contain("Cancelada").And.Contain("***.741.963-**");
        excelDoCliente.Should().Contain("Contestação");
        foreach (var sentinela in sentinelas)
        {
            pdfDoCliente.Should().NotContain(sentinela);
            excelDoCliente.Should().NotContain(sentinela);
        }

        foreach (var texto in new[] { pdfInterno, excelInterno })
        {
            texto.Should().Contain("Rafael Sentinela").And.Contain("Parte Sentinela").And.Contain("Audiência Sentinela")
                .And.Contain("Andamento Sentinela.").And.Contain("Processo Sentinela").And.Contain("285.741.963-55");
            texto.Should().NotContain("SENTINELA-DESCRICAO").And.NotContain("SENTINELA-DIRECIONAMENTO").And.NotContain("SENTINELA-MOTIVO");
        }

        // O número do processo e as datas cabem nas colunas do PDF interno, sem quebrar no meio (a extração devolve cada
        // linha da célula separada).
        pdfInterno.Should().Contain(Cnj).And.Contain(Hoje().AddDays(10).ToString("dd/MM/yyyy", System.Globalization.CultureInfo.InvariantCulture))
            .And.Contain(_fuso.Formatar(inicioDaAudiencia)).And.NotContain("8.02.00 ");
    }
}
