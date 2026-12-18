using System.Net;
using System.Text.RegularExpressions;
using AtividadesJuridicas.Application.Atividades;
using AtividadesJuridicas.Application.Lembretes;

namespace AtividadesJuridicas.IntegrationTests;

/// <summary>A página de notificações (issue #11) pela aplicação inteira, na pré-renderização.</summary>
[Collection(ColecaoBanco.Nome)]
public class NotificacoesWebTests(BancoFixture banco) : IAsyncLifetime
{
    private readonly AplicacaoDeTeste _app = new(banco);

    public Task InitializeAsync() => Task.CompletedTask;

    public async Task DisposeAsync() => await _app.DisposeAsync();

    private static async Task<string> PaginaAsync(HttpClient cliente, string rota) =>
        WebUtility.HtmlDecode(await cliente.GetStringAsync(rota));

    [Fact]
    public async Task Cliente_em_notificacoes_cai_em_nao_encontrada()
    {
        await _app.CriarCarlaAsync();
        var carla = await _app.ClienteAutenticadoAsync(
            UsuariosDeClienteDeTeste.EmailDaCarla, UsuariosDeClienteDeTeste.SenhaDaCarla);

        var html = await PaginaAsync(carla, "/notificacoes");

        html.Should().Contain("Página não encontrada").And.NotContain("Marcar todos como vistos");
        html.Should().NotContain("href=\"/notificacoes\"");
    }

    [Fact]
    public async Task Producao_ve_a_pagina_com_os_seus_lembretes()
    {
        var pedro = await _app.CriarPedroAsync();
        var admin = await _app.IdDoUsuarioAsync(AplicacaoDeTeste.EmailDoAdmin);
        var hoje = DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(
            DateTime.UtcNow, TimeZoneInfo.FindSystemTimeZoneById("America/Sao_Paulo")));
        var id = (await _app.ExecutarAsync(admin, new SalvarAtividade(
            null, "Contestação trabalhista", "Prazo de 15 dias.", hoje.AddDays(-2), null, null, null, 1, false))).Valor;
        (await _app.ExecutarAsync(admin, new DefinirResponsaveisDaAtividade(id, [new ResponsavelEntrada(pedro, null)], admin)))
            .Sucesso.Should().BeTrue();
        var cliente = await _app.ClienteAutenticadoAsync(AplicacaoDeTeste.EmailDoPedro, AplicacaoDeTeste.SenhaDoPedro);

        var html = await PaginaAsync(cliente, "/notificacoes");

        var corpo = Regex.Match(html, "<main[^>]*>.*?</main>", RegexOptions.Singleline).Value;
        corpo.Should().Contain("<h1 class=\"aj-titulo\">Notificações</h1>")
            .And.Contain("1 lembrete · 1 novo")
            .And.Contain("<h2>Vencidas</h2>")
            .And.Contain($"href=\"/atividades/{id}?de=notificacoes\"")
            .And.Contain("Venceu há 2 dias")
            .And.Contain("Marcar todos como vistos");
        // O menu da Produção leva às notificações; o contador só aparece no circuito.
        html.Should().Contain("href=\"/notificacoes\"").And.NotContain("aj-menu__contador");
        // Abrir a página não marca nada.
        (await _app.ExecutarAsync(pedro, new ContarMeusLembretesNovos())).Valor.Should().Be(1);
    }
}
