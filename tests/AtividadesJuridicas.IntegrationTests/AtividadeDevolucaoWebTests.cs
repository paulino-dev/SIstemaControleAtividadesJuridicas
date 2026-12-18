using System.Net;
using AtividadesJuridicas.Application.Atividades;
using AtividadesJuridicas.Application.Auditoria;
using AtividadesJuridicas.Domain.Auditoria;
using AtividadesJuridicas.Infrastructure.Persistencia;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace AtividadesJuridicas.IntegrationTests;

/// <summary>
/// Os endereços antigos de devolver e reabrir: as duas ações abrem um diálogo sobre a ficha, e o endereço só leva a
/// ela, com a origem de onde se veio, para qualquer perfil interno. Quem não pode a ação cai na ficha como ela é para
/// ele (decisão C de 14/12/2026). A proteção da rota (anônimo vai ao login, o usuário de cliente é barrado) fica em
/// <see cref="AutenticacaoWebTests"/> e <see cref="PortalDoClienteWebTests"/>.
/// </summary>
[Collection(ColecaoBanco.Nome)]
public class AtividadeDevolucaoWebTests(BancoFixture banco) : IAsyncLifetime
{
    private readonly AplicacaoDeTeste _app = new(banco);
    private Guid _admin, _pedro, _feita;

    public async Task InitializeAsync()
    {
        _admin = await _app.IdDoUsuarioAsync(AplicacaoDeTeste.EmailDoAdmin);
        _pedro = await _app.CriarPedroAsync();
        _feita = await FeitaAsync("Minuta de acordo trabalhista");
    }

    public async Task DisposeAsync() => await _app.DisposeAsync();

    // Direcionada ao Pedro, com a Diana revisora, e a parte do Pedro concluída: a atividade fica Feita.
    private async Task<Guid> FeitaAsync(string titulo)
    {
        var criada = await _app.ExecutarAsync(_admin, new SalvarAtividade(
            null, titulo, "Descrição da atividade.", new DateOnly(2026, 10, 9), null, null, null, 2, false));
        criada.Sucesso.Should().BeTrue(criada.Mensagem);
        (await _app.ExecutarAsync(_admin, new DefinirResponsaveisDaAtividade(
            criada.Valor, [new ResponsavelEntrada(_pedro, "Redigir.")], _admin))).Sucesso.Should().BeTrue();
        (await _app.ExecutarAsync(_pedro, new ConcluirMinhaParte(criada.Valor))).Sucesso.Should().BeTrue();
        return criada.Valor;
    }

    private async Task<HttpResponseMessage> GetAsync(string rota, HttpClient? cliente = null) =>
        await (cliente ?? await _app.ClienteAutenticadoAsync()).GetAsync(rota);

    private Task<int> VisualizacoesDoPedroAsync(Guid atividade) => _app.EmEscopoAsync(null, sp =>
        sp.GetRequiredService<AppDbContext>().RegistrosAcesso.AsNoTracking()
            .CountAsync(r => r.UsuarioId == _pedro && r.RecursoId == atividade && r.Acao == AcaoDeAcesso.Visualizou));

    [Theory]
    [InlineData("devolver")]
    [InlineData("reabrir")]
    public async Task Endereco_antigo_redireciona_para_a_ficha(string acao)
    {
        var resposta = await GetAsync($"/atividades/{_feita}/{acao}");

        resposta.StatusCode.Should().Be(HttpStatusCode.Redirect);
        resposta.Headers.Location!.OriginalString.Should().EndWith($"/atividades/{_feita}");
    }

    [Theory]
    [InlineData("?de=produtores&produtor={pedro}&mes=2026-11", "?de=produtores&produtor={pedro}&mes=2026-11")]
    [InlineData("?de=produtores&produtor=x", "?de=produtores")]
    [InlineData("?de=calendario&visao=semana&data=2026-12-14", "?de=calendario&visao=semana&data=2026-12-14")]
    public async Task Endereco_antigo_leva_a_origem_adiante(string consulta, string esperada)
    {
        var resposta = await GetAsync($"/atividades/{_feita}/devolver{consulta.Replace("{pedro}", _pedro.ToString())}");

        resposta.StatusCode.Should().Be(HttpStatusCode.Redirect);
        resposta.Headers.Location!.OriginalString.Should().EndWith($"/atividades/{_feita}{esperada.Replace("{pedro}", _pedro.ToString())}");
    }

    [Fact]
    public async Task Producao_num_favorito_de_devolver_cai_na_ficha_com_a_consulta_registrada()
    {
        var pedro = await _app.ClienteAutenticadoAsync(AplicacaoDeTeste.EmailDoPedro, AplicacaoDeTeste.SenhaDoPedro);
        var antes = await VisualizacoesDoPedroAsync(_feita);

        var resposta = await GetAsync($"/atividades/{_feita}/devolver", pedro);

        resposta.StatusCode.Should().Be(HttpStatusCode.Redirect);
        var destino = resposta.Headers.Location!.OriginalString;
        destino.Should().EndWith($"/atividades/{_feita}");
        var html = WebUtility.HtmlDecode(await pedro.GetStringAsync(destino));
        html.Should().Contain("Minuta de acordo trabalhista").And.NotContain("id=\"devolver-faixa\"");
        (await VisualizacoesDoPedroAsync(_feita)).Should().Be(antes + 1);
    }

    [Fact]
    public async Task Producao_num_favorito_de_atividade_que_nao_ve_fica_com_o_acesso_negado()
    {
        var criada = await _app.ExecutarAsync(_admin, new SalvarAtividade(
            null, "Parecer sobre o contrato social", "Descrição da atividade.", new DateOnly(2026, 10, 9), null, null, null, 2, false));
        criada.Sucesso.Should().BeTrue(criada.Mensagem);
        var pedro = await _app.ClienteAutenticadoAsync(AplicacaoDeTeste.EmailDoPedro, AplicacaoDeTeste.SenhaDoPedro);

        var resposta = await GetAsync($"/atividades/{criada.Valor}/reabrir", pedro);

        resposta.StatusCode.Should().Be(HttpStatusCode.Redirect);
        var html = WebUtility.HtmlDecode(await pedro.GetStringAsync(resposta.Headers.Location!.OriginalString));
        html.Should().Contain("Atividade não encontrada.").And.NotContain("Parecer sobre o contrato social");
        (await _app.EventosAsync(EventosDeSeguranca.AcessoNegado)).Should()
            .Contain(e => e.EntidadeId == criada.Valor && e.UsuarioId == _pedro);
    }
}
