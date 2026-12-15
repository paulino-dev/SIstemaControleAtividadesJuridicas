using System.Net;

namespace AtividadesJuridicas.IntegrationTests;

/// <summary>
/// O endereço antigo da tela de responsáveis leva à ficha da atividade. A proteção da rota (anônimo vai ao login, o
/// usuário de cliente é barrado) fica em <see cref="AutenticacaoWebTests"/> e <see cref="PortalDoClienteWebTests"/>.
/// </summary>
[Collection(ColecaoBanco.Nome)]
public class AtividadeResponsaveisWebTests(BancoFixture banco) : IAsyncLifetime
{
    private static readonly Guid Atividade = Guid.Parse("0199a3f2-7c1e-7000-8000-0000000000a1");
    private static readonly Guid Produtor = Guid.Parse("0199a3f2-7c1e-7000-8000-0000000000d1");

    private readonly AplicacaoDeTeste _app = new(banco);

    public Task InitializeAsync() => Task.CompletedTask;

    public async Task DisposeAsync() => await _app.DisposeAsync();

    [Fact]
    public async Task Endereco_antigo_redireciona_para_a_ficha()
    {
        var resposta = await (await _app.ClienteAutenticadoAsync()).GetAsync($"/atividades/{Atividade}/responsaveis");

        resposta.StatusCode.Should().Be(HttpStatusCode.Redirect);
        resposta.Headers.Location!.OriginalString.Should().EndWith($"/atividades/{Atividade}");
    }

    [Fact]
    public async Task Endereco_antigo_vindo_de_produtores_leva_a_origem_e_o_mes_adiante()
    {
        var resposta = await (await _app.ClienteAutenticadoAsync())
            .GetAsync($"/atividades/{Atividade}/responsaveis?de=produtores&produtor={Produtor}&mes=2026-10");

        resposta.StatusCode.Should().Be(HttpStatusCode.Redirect);
        resposta.Headers.Location!.OriginalString.Should().EndWith($"/atividades/{Atividade}?de=produtores&produtor={Produtor}&mes=2026-10");
    }

    [Fact]
    public async Task Endereco_antigo_vindo_do_calendario_leva_a_origem_e_o_periodo_adiante()
    {
        var resposta = await (await _app.ClienteAutenticadoAsync())
            .GetAsync($"/atividades/{Atividade}/responsaveis?de=calendario&visao=semana&data=2026-12-10");

        resposta.StatusCode.Should().Be(HttpStatusCode.Redirect);
        resposta.Headers.Location!.OriginalString.Should().EndWith($"/atividades/{Atividade}?de=calendario&visao=semana&data=2026-12-10");
    }
}
