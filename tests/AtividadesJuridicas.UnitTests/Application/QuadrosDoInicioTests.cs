using AtividadesJuridicas.Application.Atividades;
using AtividadesJuridicas.Application.Auditoria;
using AtividadesJuridicas.Application.Comum;
using AtividadesJuridicas.Domain.Atividades;
using AtividadesJuridicas.Domain.Cadastros;
using AtividadesJuridicas.Domain.Identidade;
using AtividadesJuridicas.Domain.Solicitacoes;

namespace AtividadesJuridicas.UnitTests.Application;

/// <summary>Os quadros-resumo da tela inicial (issue #12), com os repositórios falsos.</summary>
public class QuadrosDoInicioTests
{
    private static readonly DateTime T0 = new(2026, 10, 1, 12, 0, 0, DateTimeKind.Utc);

    private readonly Cenario _c = new();
    private readonly Usuario _pedro;
    private readonly Usuario _carla;

    public QuadrosDoInicioTests()
    {
        _pedro = _c.NovoUsuario("Pedro", "pedro@x.com", _c.PerfilProducao);
        var maria = ClientePessoaFisica.Criar(
            new DadosDoCliente("Maria Silva", null, null, Endereco.Vazio, null), Cpf.Criar("529.982.247-25"), null, null);
        _c.Clientes.Itens.Add(maria);
        _carla = _c.NovoUsuarioDeCliente("Carla Cliente", "carla@x.com", maria);
    }

    private Usuario Diana => _c.Diretor;
    private DateOnly Hoje => _c.Calendario.Hoje;

    private PessoaDaAtividade Pessoa(Usuario usuario, TipoPerfil tipo) => new(usuario.Id, tipo, true);

    /// <summary>Uma atividade no repositório: sem responsável (Criada) ou com Pedro de responsável e Diana de revisora.</summary>
    private Atividade Nova(DateOnly? entrega, bool comPedro = true, bool urgente = false)
    {
        var atividade = Atividade.Criar(
            new DadosDaAtividade("Elaborar contestação", "Prazo de 15 dias.", entrega, 1),
            VinculoDaAtividade.Avulsa, TipoAutor.Usuario, Diana.Id, T0, urgente: urgente);
        if (comPedro)
            atividade.DefinirResponsaveis(
                [new ResponsavelInformado(Pessoa(_pedro, TipoPerfil.Producao), null)], Pessoa(Diana, TipoPerfil.Diretoria),
                T0.AddMinutes(1), Diana.Id);
        _c.Atividades.Itens.Add(atividade);
        return atividade;
    }

    private void Massa()
    {
        Nova(Hoje);                                                       // prazo hoje
        Nova(Hoje.AddDays(-1));                                           // atrasada
        Nova(Hoje.AddDays(3), urgente: true);                             // urgente em aberto
        Nova(Hoje, comPedro: false);                                      // sem responsável, vence hoje
        Nova(Hoje.AddDays(-2)).Suspender("Aguardando", T0.AddHours(1), Diana.Id);
        Nova(Hoje.AddDays(-2), urgente: true).Cancelar("Desistiu", T0.AddHours(1), Diana.Id);
    }

    private Task<Resultado<QuadrosDoInicio>> Obter(Usuario? ator, bool somenteMinhas = false, ICalendarioDoEscritorio? calendario = null) =>
        new ObterQuadrosDoInicioManipulador(_c.Como(ator), _c.Atividades, _c.Solicitacoes, calendario ?? _c.Calendario)
            .ManipularAsync(new ObterQuadrosDoInicio(somenteMinhas), default);

    private async Task<int> TotalDaLista(Usuario ator, ListarAtividades consulta) =>
        (await new ListarAtividadesManipulador(_c.Como(ator), _c.Atividades, _c.Calendario)
            .ManipularAsync(consulta, default)).Valor!.Total;

    private static int Numero(QuadrosDoInicio quadros, QuadroDeAtividades quadro) => quadro switch
    {
        QuadroDeAtividades.EmAberto => quadros.EmAberto,
        QuadroDeAtividades.EmAbertoUrgentes => quadros.EmAbertoUrgentes,
        QuadroDeAtividades.PrazoHoje => quadros.PrazoHoje,
        QuadroDeAtividades.Atrasadas => quadros.Atrasadas,
        QuadroDeAtividades.PendentesDeConclusao => quadros.PendentesDeConclusao,
        _ => throw new ArgumentOutOfRangeException(nameof(quadro)),
    };

    [Fact]
    public async Task Cliente_e_sem_acesso_recebem_acesso_negado()
    {
        (await Obter(null)).Erro.Should().Be(TipoErro.AcessoNegado);
        (await Obter(_carla)).Erro.Should().Be(TipoErro.AcessoNegado);
    }

    [Fact]
    public async Task Producao_nao_recebe_solicitacoes_e_SomenteMinhas_nao_muda_nada()
    {
        Massa();
        _c.Solicitacoes.Adicionar(SolicitacaoDoCliente.Abrir(Guid.NewGuid(), _carla.Id, "Preciso de uma certidão.", UrgenciaDaSolicitacao.Alta));

        var semMinhas = (await Obter(_pedro)).Valor!;
        var comMinhas = (await Obter(_pedro, somenteMinhas: true)).Valor!;

        semMinhas.SolicitacoesPendentes.Should().BeNull();
        comMinhas.Should().Be(semMinhas);
        semMinhas.Should().Be(new QuadrosDoInicio(null, EmAberto: 3, EmAbertoUrgentes: 1, PrazoHoje: 1, Atrasadas: 1, PendentesDeConclusao: 4));
    }

    [Fact]
    public async Task Diretoria_conta_as_solicitacoes_aguardando_nos_dois_modos_e_o_Minhas_inclui_as_sem_responsavel()
    {
        Massa();
        _c.Solicitacoes.Adicionar(SolicitacaoDoCliente.Abrir(Guid.NewGuid(), _carla.Id, "Preciso de uma certidão.", UrgenciaDaSolicitacao.Alta));
        var cancelada = SolicitacaoDoCliente.Abrir(Guid.NewGuid(), _carla.Id, "Outra.", UrgenciaDaSolicitacao.Baixa);
        cancelada.Cancelar(T0);
        _c.Solicitacoes.Adicionar(cancelada);
        var davi = _c.NovoUsuario("Davi Diretor", "davi@x.com", _c.PerfilDiretor);

        var escritorio = (await Obter(Diana)).Valor!;
        var minhasDaDiana = (await Obter(Diana, somenteMinhas: true)).Valor!;
        var minhasDoDavi = (await Obter(davi, somenteMinhas: true)).Valor!;

        escritorio.Should().Be(new QuadrosDoInicio(1, EmAberto: 4, EmAbertoUrgentes: 1, PrazoHoje: 2, Atrasadas: 1, PendentesDeConclusao: 5));
        minhasDaDiana.Should().Be(escritorio, "Diana é a revisora de todas, e a sem responsável conta para ela");
        minhasDoDavi.Should().Be(new QuadrosDoInicio(1, EmAberto: 1, EmAbertoUrgentes: 0, PrazoHoje: 1, Atrasadas: 0, PendentesDeConclusao: 1));
    }

    [Fact]
    public async Task Cada_quadro_e_igual_ao_total_da_lista_do_seu_link()
    {
        Massa();

        foreach (var (ator, minhas) in new[] { (Diana, false), (Diana, true), (_pedro, false) })
        {
            var quadros = (await Obter(ator, minhas)).Valor!;
            foreach (var quadro in MapaDosQuadros.Todos)
                Numero(quadros, quadro).Should().Be(
                    await TotalDaLista(ator, MapaDosQuadros.Consulta(quadro, minhas)), $"{quadro} de {ator.Nome} (minhas: {minhas})");
        }
    }

    [Fact]
    public void Nao_e_consulta_auditavel() =>
        typeof(ObterQuadrosDoInicio).Should().NotImplement<IConsultaAuditavel>();

    [Fact]
    public async Task Le_o_hoje_uma_vez_so()
    {
        Massa();
        var calendario = new CalendarioQueConta(_c.Calendario.Hoje);

        (await Obter(Diana, calendario: calendario)).Sucesso.Should().BeTrue();

        calendario.Leituras.Should().Be(1);
    }

    [Fact]
    public void Mapa_tem_a_tabela_da_spec()
    {
        MapaDosQuadros.Todos.Should().Equal(
            QuadroDeAtividades.EmAberto, QuadroDeAtividades.EmAbertoUrgentes, QuadroDeAtividades.PrazoHoje,
            QuadroDeAtividades.Atrasadas, QuadroDeAtividades.PendentesDeConclusao);

        MapaDosQuadros.Consulta(QuadroDeAtividades.EmAberto, false).Should().Be(new ListarAtividades(Grupo: GrupoDeSituacao.EmAberto));
        MapaDosQuadros.Consulta(QuadroDeAtividades.EmAbertoUrgentes, false)
            .Should().Be(new ListarAtividades(Grupo: GrupoDeSituacao.EmAberto, SomenteUrgentes: true));
        MapaDosQuadros.Consulta(QuadroDeAtividades.PrazoHoje, false).Should().Be(new ListarAtividades(Prazo: PrazoDoFiltro.Hoje));
        MapaDosQuadros.Consulta(QuadroDeAtividades.Atrasadas, false).Should().Be(new ListarAtividades(Prazo: PrazoDoFiltro.Atrasadas));
        MapaDosQuadros.Consulta(QuadroDeAtividades.PendentesDeConclusao, false)
            .Should().Be(new ListarAtividades(Grupo: GrupoDeSituacao.NaoEncerradas));
        foreach (var quadro in MapaDosQuadros.Todos)
            MapaDosQuadros.Consulta(quadro, true).Should().Be(MapaDosQuadros.Consulta(quadro, false) with { SomenteMinhas = true });
    }

    private sealed class CalendarioQueConta(DateOnly hoje) : ICalendarioDoEscritorio
    {
        private readonly CalendarioFixo _base = new() { Hoje = hoje };

        public int Leituras { get; private set; }

        public DateOnly Hoje
        {
            get
            {
                Leituras++;
                return _base.Hoje;
            }
        }

        public DateTime ParaLocal(DateTime utc) => _base.ParaLocal(utc);

        public DateTime InicioDoDiaEmUtc(DateOnly dia) => _base.InicioDoDiaEmUtc(dia);
    }
}
