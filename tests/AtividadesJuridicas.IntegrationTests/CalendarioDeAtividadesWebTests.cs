using System.Net;
using AtividadesJuridicas.Application.Atividades;
using AtividadesJuridicas.Domain.Auditoria;
using AtividadesJuridicas.Infrastructure.Persistencia;
using AtividadesJuridicas.Web.Infra;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace AtividadesJuridicas.IntegrationTests;

/// <summary>O calendário de atividades no servidor de verdade: a página pré-renderizada, o escopo e o registro.</summary>
[Collection(ColecaoBanco.Nome)]
public class CalendarioDeAtividadesWebTests(BancoFixture banco) : IAsyncLifetime
{
    private readonly AplicacaoDeTeste _app = new(banco);
    private Guid _admin;
    private Guid _pedro;

    private static DateOnly Hoje() =>
        DateOnly.FromDateTime(new FusoDoEscritorio("America/Sao_Paulo").ParaLocal(DateTime.UtcNow));

    public async Task InitializeAsync()
    {
        _admin = await _app.IdDoUsuarioAsync(AplicacaoDeTeste.EmailDoAdmin);
        _pedro = await _app.CriarPedroAsync();

        // Entrega hoje, com o Pedro como responsável e a Diretoria (o admin) como revisora: aparece nas "Minhas" dos dois.
        var revisada = await _app.ExecutarAsync(_admin, new SalvarAtividade(
            null, "Revisar a réplica", "Conferir os documentos.", Hoje(), null, null, null, 2, false));
        revisada.Sucesso.Should().BeTrue(revisada.Mensagem);
        var direcionada = await _app.ExecutarAsync(_admin, new DefinirResponsaveisDaAtividade(
            revisada.Valor, [new ResponsavelEntrada(_pedro, "Redigir a réplica")], _admin));
        direcionada.Sucesso.Should().BeTrue(direcionada.Mensagem);

        // Sem responsável: fica fora das "Minhas" da Diretoria.
        var solta = await _app.ExecutarAsync(_admin, new SalvarAtividade(
            null, "Atividade sem dono", "Ninguém foi direcionado.", Hoje(), null, null, null, 1, false));
        solta.Sucesso.Should().BeTrue(solta.Mensagem);
    }

    public async Task DisposeAsync() => await _app.DisposeAsync();

    [Fact]
    public async Task Diretoria_abre_o_calendario()
    {
        var cliente = await _app.ClienteAutenticadoAsync();

        var resposta = await cliente.GetAsync("/atividades/calendario");

        resposta.StatusCode.Should().Be(HttpStatusCode.OK);
        var html = WebUtility.HtmlDecode(await resposta.Content.ReadAsStringAsync());
        html.Should().Contain("Calendário").And.Contain("Pessoas: Minhas · Todas as áreas · Só em aberto")
            .And.Contain("Revisar a réplica").And.Contain("<legend class=\"aj-rotulo\">Pessoas</legend>")
            .And.NotContain("Atividade sem dono").And.NotContain("Seu acesso foi encerrado");
        // O controle "Lista | Calendário" no cabeçalho e na barra do mobile.
        html.Split("aria-label=\"Como ver as atividades\"").Should().HaveCount(3);
    }

    [Fact]
    public async Task Producao_abre_sem_pessoas()
    {
        var cliente = await _app.ClienteAutenticadoAsync(AplicacaoDeTeste.EmailDoPedro, AplicacaoDeTeste.SenhaDoPedro);

        var html = WebUtility.HtmlDecode(await cliente.GetStringAsync("/atividades/calendario?visao=semana"));

        html.Should().NotContain(">Pessoas</legend>").And.Contain("Todas as áreas · Só em aberto")
            .And.Contain("Revisar a réplica").And.NotContain("Atividade sem dono");
    }

    [Fact]
    public async Task Cliente_nao_abre()
    {
        await _app.CriarCarlaAsync();
        var carla = await _app.ClienteAutenticadoAsync(UsuariosDeClienteDeTeste.EmailDaCarla, UsuariosDeClienteDeTeste.SenhaDaCarla);

        var calendario = WebUtility.HtmlDecode(await (await carla.GetAsync("/atividades/calendario")).Content.ReadAsStringAsync());
        var lista = WebUtility.HtmlDecode(await (await carla.GetAsync("/atividades")).Content.ReadAsStringAsync());

        // O mesmo tratamento da lista: o portão do cliente não deixa a página montar.
        calendario.Should().Contain("Página não encontrada").And.NotContain("Revisar a réplica");
        lista.Should().Contain("Página não encontrada");
    }

    [Fact]
    public async Task Consulta_registra_listou()
    {
        var cliente = await _app.ClienteAutenticadoAsync();

        (await cliente.GetAsync("/atividades/calendario")).EnsureSuccessStatusCode();

        var acessos = await _app.EmEscopoAsync(null, sp =>
            sp.GetRequiredService<AppDbContext>().RegistrosAcesso.AsNoTracking().ToListAsync());
        acessos.Should().Contain(a => a.TipoRecurso == "Atividade" && a.Acao == AcaoDeAcesso.Listou
            && a.UsuarioId == _admin && a.Detalhe != null && a.Detalhe.Contains("\"De\":"));
    }
}
