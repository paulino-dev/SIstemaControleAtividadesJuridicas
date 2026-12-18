using AtividadesJuridicas.Application.Comum;
using AtividadesJuridicas.Application.Identidade;
using AtividadesJuridicas.Application.Lembretes;
using AtividadesJuridicas.Domain.Atividades;
using AtividadesJuridicas.Domain.Comum;
using AtividadesJuridicas.Domain.Identidade;

namespace AtividadesJuridicas.UnitTests.Application;

/// <summary>Os casos de uso dos lembretes de prazo (issue #11), com a porta falsa.</summary>
public class LembretesTests
{
    // Sexta-feira, 9/10/2026. A segunda, 12/10, é feriado nacional: o próximo dia útil é a terça, 13/10.
    private static readonly DateOnly Sexta = new(2026, 10, 9);
    private static readonly DateOnly Terca = new(2026, 10, 13);

    private static readonly UsuarioAutenticado Diretor =
        new(Guid.NewGuid(), "Diana", TipoPerfil.Diretoria, Guid.NewGuid());
    private static readonly UsuarioAutenticado Produtor =
        new(Guid.NewGuid(), "Pedro", TipoPerfil.Producao, Guid.NewGuid());
    private static readonly UsuarioAutenticado DeCliente =
        new(Guid.NewGuid(), "Carla", TipoPerfil.Cliente, Guid.NewGuid(), Guid.NewGuid());

    private readonly LembretesDePrazoFalsos _porta = new();
    private readonly CalendarioFixo _calendario = new() { Hoje = Sexta };
    private readonly DiasUteis _diasUteis = new(null);

    private static LembreteDoDia Lembrete(
        string titulo, DateOnly prazo, TipoDeLembrete tipo, bool novo = true, Guid? id = null) =>
        new(id ?? Guid.NewGuid(), titulo, null, prazo, 1, tipo, Math.Max(0, Sexta.DayNumber - prazo.DayNumber),
            RazaoDoLembrete.PartePendente, novo);

    private Task<Resultado<LembretesDoDia>> Listar(UsuarioAutenticado? ator) =>
        new ListarMeusLembretesManipulador(new ContextoDeAcessoFixo(ator), _porta, _calendario, _diasUteis)
            .ManipularAsync(new ListarMeusLembretes(), default);

    private Task<Resultado<int>> Contar(UsuarioAutenticado? ator) =>
        new ContarMeusLembretesNovosManipulador(new ContextoDeAcessoFixo(ator), _porta, _calendario, _diasUteis)
            .ManipularAsync(new ContarMeusLembretesNovos(), default);

    [Fact]
    public void Ordenar_poe_vencidas_da_mais_atrasada_depois_hoje_depois_vespera_e_titulo_dentro_do_grupo()
    {
        var itens = new[]
        {
            Lembrete("Recurso", Terca, TipoDeLembrete.Vespera),
            Lembrete("Petição", Sexta, TipoDeLembrete.VenceHoje),
            Lembrete("Contestação", Sexta.AddDays(-1), TipoDeLembrete.Vencida),
            Lembrete("Agravo", Sexta, TipoDeLembrete.VenceHoje),
            Lembrete("Embargos", Sexta.AddDays(-5), TipoDeLembrete.Vencida),
            Lembrete("Apelação", Sexta.AddDays(1), TipoDeLembrete.Vespera),
            Lembrete("Ação", Sexta.AddDays(-1), TipoDeLembrete.Vencida),
        };

        LembretesDoDia.Ordenar(itens).Select(l => l.Titulo).Should().Equal(
            "Embargos", "Ação", "Contestação", "Agravo", "Petição", "Apelação", "Recurso");
    }

    [Fact]
    public async Task Listar_passa_a_porta_hoje_do_escritorio_e_o_proximo_dia_util()
    {
        await Listar(Produtor);

        _porta.Pedidos.Should().ContainSingle().Which.Should().Be((Produtor.Id, Sexta, Terca));
    }

    [Fact]
    public async Task Listar_devolve_o_dia_os_totais_e_os_itens_em_ordem()
    {
        _porta.Itens.AddRange(
        [
            Lembrete("Petição", Sexta, TipoDeLembrete.VenceHoje, novo: false),
            Lembrete("Contestação", Sexta.AddDays(-2), TipoDeLembrete.Vencida),
            Lembrete("Recurso", Terca, TipoDeLembrete.Vespera),
        ]);

        var lista = (await Listar(Diretor)).Valor!;

        lista.Dia.Should().Be(Sexta);
        lista.Total.Should().Be(3);
        lista.Novos.Should().Be(2);
        lista.Itens.Select(l => l.Titulo).Should().Equal("Contestação", "Petição", "Recurso");
    }

    [Fact]
    public async Task Contar_passa_a_porta_hoje_e_o_proximo_dia_util_e_devolve_os_novos()
    {
        _porta.NovosContados = 7;

        (await Contar(Diretor)).Valor.Should().Be(7);
        _porta.Pedidos.Should().ContainSingle().Which.Should().Be((Diretor.Id, Sexta, Terca));
    }

    [Fact]
    public async Task Sem_ator_ou_cliente_recebe_acesso_negado_sem_consultar()
    {
        (await Listar(null)).Erro.Should().Be(TipoErro.AcessoNegado);
        (await Listar(DeCliente)).Erro.Should().Be(TipoErro.AcessoNegado);
        (await Contar(null)).Erro.Should().Be(TipoErro.AcessoNegado);
        (await Contar(DeCliente)).Mensagem.Should().Be("Acesso negado.");
        _porta.Pedidos.Should().BeEmpty();
    }

    [Fact]
    public void Nenhuma_requisicao_dos_lembretes_e_aberta_ao_cliente_ou_auditavel()
    {
        var tipos = typeof(ListarMeusLembretes).Assembly.GetTypes()
            .Where(t => t.Namespace == typeof(ListarMeusLembretes).Namespace && t.Name.EndsWith("Manipulador") is false)
            .Where(t => t.GetInterfaces().Any(i => i.IsGenericType && i.GetGenericTypeDefinition() == typeof(IRequisicao<>)))
            .ToList();

        tipos.Should().NotBeEmpty();
        tipos.Should().AllSatisfy(t =>
        {
            typeof(IRequisicaoAbertaAoCliente).IsAssignableFrom(t).Should().BeFalse(t.Name);
            typeof(AtividadesJuridicas.Application.Auditoria.IConsultaAuditavel).IsAssignableFrom(t).Should().BeFalse(t.Name);
        });
    }

    private sealed class LembretesDePrazoFalsos : ILembretesDePrazo
    {
        public List<LembreteDoDia> Itens { get; } = [];
        public int NovosContados { get; set; }
        public List<(Guid UsuarioId, DateOnly Hoje, DateOnly Limite)> Pedidos { get; } = [];

        public Task<IReadOnlyList<LembreteDoDia>> ListarAsync(Guid usuarioId, DateOnly hoje, DateOnly limite, CancellationToken ct)
        {
            Pedidos.Add((usuarioId, hoje, limite));
            return Task.FromResult<IReadOnlyList<LembreteDoDia>>([.. Itens]);
        }

        public Task<int> ContarNovosAsync(Guid usuarioId, DateOnly hoje, DateOnly limite, CancellationToken ct)
        {
            Pedidos.Add((usuarioId, hoje, limite));
            return Task.FromResult(NovosContados);
        }
    }
}
