using AtividadesJuridicas.Application.Comum;
using AtividadesJuridicas.Application.Identidade;
using AtividadesJuridicas.Application.Lembretes;
using AtividadesJuridicas.Domain.Identidade;
using AtividadesJuridicas.Web.Infra;

namespace AtividadesJuridicas.IntegrationTests;

/// <summary>O serviço do contador de notificações (issue #11), com o despachante falso e sem tela.</summary>
public class ContadorDeLembretesTests
{
    private static readonly UsuarioAutenticado Diretora =
        new(Guid.NewGuid(), "Diana", TipoPerfil.Diretoria, Guid.NewGuid());
    private static readonly UsuarioAutenticado DeCliente =
        new(Guid.NewGuid(), "Carla", TipoPerfil.Cliente, Guid.NewGuid(), Guid.NewGuid());

    private readonly DespachanteCombinado _despachante = new();
    private readonly ContadorDeLembretes _contador;
    private int _avisos;

    public ContadorDeLembretesTests()
    {
        _contador = new ContadorDeLembretes(_despachante);
        _contador.Mudou += () => _avisos++;
    }

    private int Consultas => _despachante.Recebidas.OfType<ContarMeusLembretesNovos>().Count();

    private void Responde(Resultado<int> resultado) =>
        _despachante.Responde<ContarMeusLembretesNovos, Resultado<int>>(resultado);

    [Fact]
    public async Task Com_ator_da_equipe_consulta_e_avisa()
    {
        Responde(Resultado<int>.Ok(3));
        _contador.ConhecerAtor(Diretora);

        await _contador.AtualizarAsync();

        _contador.Novos.Should().Be(3);
        _avisos.Should().Be(1);
        Consultas.Should().Be(1);
    }

    [Fact]
    public async Task Sem_ator_ou_com_cliente_nao_consulta()
    {
        await _contador.AtualizarAsync();
        _contador.ConhecerAtor(DeCliente);
        await _contador.AtualizarAsync();

        Consultas.Should().Be(0);
        _contador.Novos.Should().BeNull();
    }

    [Fact]
    public async Task Vale_a_resposta_do_pedido_mais_recente()
    {
        var primeira = new TaskCompletionSource<Resultado<int>>();
        _despachante.RespondeDepois<ContarMeusLembretesNovos, Resultado<int>>(primeira.Task);
        _contador.ConhecerAtor(Diretora);
        var antigo = _contador.AtualizarAsync();

        Responde(Resultado<int>.Ok(5));
        await _contador.AtualizarAsync();
        primeira.SetResult(Resultado<int>.Ok(2));
        await antigo;

        _contador.Novos.Should().Be(5);
    }

    [Fact]
    public async Task Falha_esconde_o_contador_e_a_proxima_troca_tenta_de_novo()
    {
        Responde(Resultado<int>.Ok(3));
        _contador.ConhecerAtor(Diretora);
        await _contador.AtualizarAsync();

        Responde(Resultado<int>.Falha(TipoErro.Validacao, "Falhou."));
        await _contador.AtualizarAsync();
        _contador.Novos.Should().BeNull();

        _despachante.Responde<ContarMeusLembretesNovos, Resultado<int>>(_ => throw new InvalidOperationException("Banco fora."));
        await _contador.AtualizarAsync();
        _contador.Novos.Should().BeNull();

        Responde(Resultado<int>.Ok(1));
        await _contador.AtualizarAsync();
        _contador.Novos.Should().Be(1);
    }

    [Fact]
    public async Task Contador_some_e_para_com_acesso_negado()
    {
        Responde(Resultado<int>.Ok(3));
        _contador.ConhecerAtor(Diretora);
        await _contador.AtualizarAsync();

        Responde(Resultado<int>.Falha(TipoErro.AcessoNegado, "Acesso negado."));
        await _contador.AtualizarAsync();
        _contador.Novos.Should().BeNull();
        Consultas.Should().Be(2);

        Responde(Resultado<int>.Ok(3));
        await _contador.AtualizarAsync();
        await _contador.AtualizarAsync();

        Consultas.Should().Be(2, "depois do acesso negado o serviço não consulta mais");
        _contador.Novos.Should().BeNull();
    }

    [Fact]
    public async Task Sem_mudanca_nao_avisa_de_novo()
    {
        Responde(Resultado<int>.Ok(3));
        _contador.ConhecerAtor(Diretora);

        await _contador.AtualizarAsync();
        await _contador.AtualizarAsync();

        _avisos.Should().Be(1);
    }
}
