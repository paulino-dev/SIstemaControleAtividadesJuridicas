using System.Net;

namespace AtividadesJuridicas.IntegrationTests;

/// <summary>
/// O endereço antigo de Minha senha: a troca abre em diálogo sobre a tela atual, e o favorito leva ao Início com o
/// pedido de abrir o diálogo (<c>/?abrir=minha-senha</c>), que o layout atende já no circuito.
/// </summary>
[Collection(ColecaoBanco.Nome)]
public class MinhaSenhaWebTests(BancoFixture banco) : IAsyncLifetime
{
    private readonly AplicacaoDeTeste _app = new(banco);

    public Task InitializeAsync() => Task.CompletedTask;

    public async Task DisposeAsync() => await _app.DisposeAsync();

    [Fact]
    public async Task Endereco_antigo_redireciona_ao_inicio_com_o_pedido()
    {
        var resposta = await (await _app.ClienteAutenticadoAsync()).GetAsync("/minha-senha");

        resposta.StatusCode.Should().Be(HttpStatusCode.Redirect);
        resposta.Headers.Location!.OriginalString.Should().EndWith("/?abrir=minha-senha");
    }
}
