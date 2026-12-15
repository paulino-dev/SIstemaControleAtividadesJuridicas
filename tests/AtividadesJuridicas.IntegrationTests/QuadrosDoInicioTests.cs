using AtividadesJuridicas.Application.Atividades;
using AtividadesJuridicas.Application.Cadastros;
using AtividadesJuridicas.Application.Comum;
using AtividadesJuridicas.Application.Identidade;
using AtividadesJuridicas.Application.Solicitacoes;
using AtividadesJuridicas.Domain.Atividades;
using AtividadesJuridicas.Domain.Identidade;
using AtividadesJuridicas.Domain.Solicitacoes;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace AtividadesJuridicas.IntegrationTests;

/// <summary>
/// Os quadros da tela inicial no Postgres (issue #12): o número de cada quadro é o total da lista que o seu link abre,
/// com o mesmo "hoje".
/// </summary>
[Collection(ColecaoBanco.Nome)]
public class QuadrosDoInicioTests(BancoFixture banco) : TesteComBanco(banco)
{
    private static readonly DateOnly Dia = new(2026, 10, 14);

    private readonly CalendarioDeTeste _calendario = new(Dia);
    private Guid _diana, _davi, _pedro, _paula;

    protected override void ConfigurarServicos(IServiceCollection servicos)
    {
        servicos.RemoveAll<ICalendarioDoEscritorio>();
        servicos.AddSingleton<ICalendarioDoEscritorio>(_calendario);
    }

    public override async Task InitializeAsync()
    {
        await base.InitializeAsync();
        _diana = await IdDoAdminAsync();
        _davi = await NovoUsuarioAsync("Davi Diretor", "davi@x.com", TipoPerfil.Diretoria);
        _pedro = await NovoUsuarioAsync("Pedro", "pedro@x.com", TipoPerfil.Producao);
        _paula = await NovoUsuarioAsync("Paula", "paula@x.com", TipoPerfil.Producao);
    }

    private async Task<Guid> NovoUsuarioAsync(string nome, string email, TipoPerfil tipo)
    {
        var perfil = await IdDoPerfilAsync(tipo);
        var criado = await ExecutarAsync(_diana, new CriarUsuario(nome, email, "senha-do-" + nome[..3].ToLowerInvariant(), perfil, null));
        criado.Sucesso.Should().BeTrue(criado.Mensagem);
        return criado.Valor;
    }

    private async Task Ok(Guid ator, IRequisicao<Resultado> requisicao)
    {
        var resultado = await ExecutarAsync(ator, requisicao);
        resultado.Sucesso.Should().BeTrue($"{requisicao}: {resultado.Mensagem}");
    }

    /// <summary>O papel de Diana na atividade.</summary>
    private enum Papel { SoResponsavel, SoRevisora, AsDuas, Nenhum }

    private (Guid Revisor, Guid[] Responsaveis) Pessoas(Papel papel) => papel switch
    {
        // Com dois diretores entre os responsáveis, o revisor pode ser o outro.
        Papel.SoResponsavel => (_davi, [_diana, _davi]),
        Papel.SoRevisora => (_diana, [_pedro]),
        Papel.AsDuas => (_diana, [_diana, _pedro]),
        _ => (_davi, [_pedro]),
    };

    private sealed record Item(Guid Id, StatusAtividade Status, DateOnly? Entrega, bool Urgente, Papel Papel)
    {
        public bool SemResponsavel => Status == StatusAtividade.Criada;
    }

    /// <summary>Leva a atividade nova à situação pedida pelos casos de uso, como a tela faria.</summary>
    private async Task<Item> NaSituacaoAsync(StatusAtividade status, Papel papel, DateOnly? entrega, bool urgente)
    {
        var criada = await ExecutarAsync(_diana, new SalvarAtividade(
            null, $"{status} {papel}", "Prazo de 15 dias.", entrega, null, null, null, 1, urgente));
        criada.Sucesso.Should().BeTrue(criada.Mensagem);
        var id = criada.Valor;
        if (status == StatusAtividade.Criada) return new Item(id, status, entrega, urgente, papel);

        var (revisor, responsaveis) = Pessoas(papel);
        await Ok(_diana, new DefinirResponsaveisDaAtividade(id, [.. responsaveis.Select(r => new ResponsavelEntrada(r, null))], revisor));

        if (status == StatusAtividade.Suspensa) await Ok(_diana, new SuspenderAtividade(id, "Aguardando o cliente"));
        if (status == StatusAtividade.Cancelada) await Ok(_diana, new CancelarAtividade(id, "O cliente desistiu"));
        if (status is not (StatusAtividade.EmAndamento or StatusAtividade.Suspensa or StatusAtividade.Cancelada))
        {
            foreach (var responsavel in responsaveis) await Ok(responsavel, new ConcluirMinhaParte(id));
            if (status is StatusAtividade.ParaCorrecao or StatusAtividade.Corrigida)
                await Ok(revisor, new DevolverAtividade(id, "Ajustar", [responsaveis[0]]));
            if (status == StatusAtividade.Corrigida) await Ok(responsaveis[0], new ConcluirMinhaParte(id));
            if (status is StatusAtividade.Concluida or StatusAtividade.Reaberta) await Ok(revisor, new AprovarAtividade(id));
            if (status == StatusAtividade.Reaberta) await Ok(_diana, new ReabrirAtividade(id, "Ajuste", [responsaveis[0]]));
        }

        (await ExecutarAsync(_diana, new ObterAtividade(id))).Valor!.Status.Should().Be(status);
        return new Item(id, status, entrega, urgente, papel);
    }

    /// <summary>
    /// As nove situações duas vezes, girando o papel de Diana, a data de entrega (ontem, hoje, amanhã, longe) e a
    /// marca; mais a suspensa urgente vencendo hoje, as concluída e cancelada urgentes vencidas e a criada urgente sem
    /// data (só a criada, sem responsável, pode ficar sem data).
    /// </summary>
    private async Task<List<Item>> MassaAsync()
    {
        DateOnly?[] entregas = [Dia.AddDays(-1), Dia, Dia.AddDays(1), Dia.AddDays(10)];
        var papeis = Enum.GetValues<Papel>();
        var situacoes = Enum.GetValues<StatusAtividade>();
        var itens = new List<Item>();
        for (var volta = 0; volta < 2; volta++)
            for (var i = 0; i < situacoes.Length; i++)
                itens.Add(await NaSituacaoAsync(
                    situacoes[i], papeis[(i + volta) % 4], entregas[(i + 2 * volta) % 4], (i + volta) % 2 == 0));

        itens.Add(await NaSituacaoAsync(StatusAtividade.Suspensa, Papel.SoRevisora, Dia, urgente: true));
        itens.Add(await NaSituacaoAsync(StatusAtividade.Concluida, Papel.AsDuas, Dia.AddDays(-3), urgente: true));
        itens.Add(await NaSituacaoAsync(StatusAtividade.Cancelada, Papel.Nenhum, Dia.AddDays(-3), urgente: true));
        itens.Add(await NaSituacaoAsync(StatusAtividade.Criada, Papel.Nenhum, null, urgente: true));
        return itens;
    }

    private static readonly StatusAtividade[] EmAberto =
    [
        StatusAtividade.Criada, StatusAtividade.EmAndamento, StatusAtividade.Feita, StatusAtividade.ParaCorrecao,
        StatusAtividade.Corrigida, StatusAtividade.Reaberta,
    ];

    /// <summary>Os números esperados, contados à mão sobre a massa, sem passar pelo repositório.</summary>
    private static QuadrosDoInicio Esperado(IEnumerable<Item> escopo, int? solicitacoes)
    {
        var lista = escopo.ToList();
        var abertas = lista.Where(i => EmAberto.Contains(i.Status)).ToList();
        return new QuadrosDoInicio(
            solicitacoes,
            EmAberto: abertas.Count,
            EmAbertoUrgentes: abertas.Count(i => i.Urgente),
            PrazoHoje: abertas.Count(i => i.Entrega == Dia),
            Atrasadas: abertas.Count(i => i.Entrega < Dia),
            PendentesDeConclusao: lista.Count(i => i.Status is not (StatusAtividade.Concluida or StatusAtividade.Cancelada)));
    }

    private async Task<QuadrosDoInicio> QuadrosAsync(Guid ator, bool minhas)
    {
        var resultado = await ExecutarAsync(ator, new ObterQuadrosDoInicio(minhas));
        resultado.Sucesso.Should().BeTrue(resultado.Mensagem);
        return resultado.Valor!;
    }

    private static int Numero(QuadrosDoInicio quadros, QuadroDeAtividades quadro) => quadro switch
    {
        QuadroDeAtividades.EmAberto => quadros.EmAberto,
        QuadroDeAtividades.EmAbertoUrgentes => quadros.EmAbertoUrgentes,
        QuadroDeAtividades.PrazoHoje => quadros.PrazoHoje,
        QuadroDeAtividades.Atrasadas => quadros.Atrasadas,
        QuadroDeAtividades.PendentesDeConclusao => quadros.PendentesDeConclusao,
        _ => throw new ArgumentOutOfRangeException(nameof(quadro)),
    };

    private async Task CadaQuadroIgualALista(Guid ator, bool minhas)
    {
        var quadros = await QuadrosAsync(ator, minhas);
        foreach (var quadro in MapaDosQuadros.Todos)
        {
            var lista = await ExecutarAsync(ator, MapaDosQuadros.Consulta(quadro, minhas));
            Numero(quadros, quadro).Should().Be(lista.Valor!.Total, $"{quadro} (minhas: {minhas})");
        }
    }

    public static TheoryData<string, bool> Escopos => new()
    {
        { "Diana", true },
        { "Diana", false },
        { "Pedro", false },
        { "Pedro", true },
    };

    [Theory]
    [MemberData(nameof(Escopos))]
    public async Task Cada_quadro_e_igual_ao_total_da_lista_do_seu_link(string quem, bool minhas)
    {
        var itens = await MassaAsync();
        var ator = quem == "Diana" ? _diana : _pedro;

        await CadaQuadroIgualALista(ator, minhas);

        var esperado = (quem, minhas) switch
        {
            ("Diana", true) => Esperado(itens.Where(i => i.Papel != Papel.Nenhum || i.SemResponsavel), 0),
            ("Diana", false) => Esperado(itens, 0),
            // Pedro é responsável quando Diana é só revisora, quando ela é as duas coisas e quando não é nada.
            _ => Esperado(itens.Where(i => !i.SemResponsavel && i.Papel != Papel.SoResponsavel), null),
        };
        (await QuadrosAsync(ator, minhas)).Should().Be(esperado);
    }

    [Fact]
    public async Task Numeros_do_Minhas_da_Diana_escritos_a_mao()
    {
        await MassaAsync();

        // Volta 0: Criada(R, ontem, U), EmAndamento(V, hoje), Feita(A, amanhã, U), ParaCorrecao(N, longe),
        // Corrigida(R, ontem, U), Concluida(V, hoje), Reaberta(A, amanhã, U), Suspensa(N, longe), Cancelada(R, ontem, U).
        // Volta 1: Criada(V, amanhã), EmAndamento(A, longe, U), Feita(N, ontem), ParaCorrecao(R, hoje, U),
        // Corrigida(V, amanhã), Concluida(A, longe, U), Reaberta(N, ontem), Suspensa(R, hoje, U), Cancelada(V, amanhã).
        // Extras: Suspensa(V, hoje, U), Concluida(A, -3, U), Cancelada(N, -3, U), Criada(sem data, U).
        // Minhas da Diana = papel diferente de N, mais as Criadas (sem responsável):
        // em aberto: Criada0, EmAndamento0, Feita0, Corrigida0, Reaberta0, Criada1, EmAndamento1, ParaCorrecao1,
        // Corrigida1 e a Criada extra = 10; urgentes: Criada0, Feita0, Corrigida0, Reaberta0, EmAndamento1,
        // ParaCorrecao1 e a Criada extra = 7; prazo hoje: EmAndamento0, ParaCorrecao1 = 2; atrasadas: Criada0,
        // Corrigida0 = 2; pendentes: as 10 em aberto + Suspensa1 e a Suspensa extra = 12.
        (await QuadrosAsync(_diana, minhas: true)).Should().Be(new QuadrosDoInicio(0, 10, 7, 2, 2, 12));
    }

    [Fact]
    public async Task Criada_sem_responsavel_conta_no_Minhas_de_dois_diretores()
    {
        (await ExecutarAsync(_diana, new SalvarAtividade(null, "Sem responsável", "x", Dia, null, null, null, 1, false))).Sucesso.Should().BeTrue();

        (await QuadrosAsync(_diana, minhas: true)).EmAberto.Should().Be(1);
        (await QuadrosAsync(_davi, minhas: true)).EmAberto.Should().Be(1);
        (await QuadrosAsync(_pedro, minhas: false)).EmAberto.Should().Be(0);
    }

    [Fact]
    public async Task Virada_do_dia_muda_prazo_hoje_e_atrasadas_igual_nos_dois()
    {
        await NaSituacaoAsync(StatusAtividade.EmAndamento, Papel.SoRevisora, Dia, urgente: false);
        await NaSituacaoAsync(StatusAtividade.EmAndamento, Papel.SoRevisora, Dia.AddDays(1), urgente: false);

        var noDia = await QuadrosAsync(_diana, minhas: false);
        await CadaQuadroIgualALista(_diana, minhas: false);
        _calendario.Hoje = Dia.AddDays(1);
        var noOutroDia = await QuadrosAsync(_diana, minhas: false);
        await CadaQuadroIgualALista(_diana, minhas: false);

        (noDia.PrazoHoje, noDia.Atrasadas).Should().Be((1, 0));
        (noOutroDia.PrazoHoje, noOutroDia.Atrasadas).Should().Be((1, 1));
    }

    [Fact]
    public async Task So_aguardando_conta_nas_solicitacoes()
    {
        var maria = (await ExecutarAsync(_diana, new SalvarClientePessoaFisica(
            null, new DadosDoClienteEntrada("Maria Silva", null, null, new EnderecoEntrada(), null), "529.982.247-25", null, null))).Valor;
        var carla = await EmEscopoAsync(_diana, sp => UsuariosDeClienteDeTeste.GravarAsync(sp, maria));

        async Task<Guid> AbertaAsync()
        {
            var aberta = await ExecutarAsync(carla, new AbrirSolicitacao("Preciso de uma certidão.", UrgenciaDaSolicitacao.Media, []));
            aberta.Sucesso.Should().BeTrue(aberta.Mensagem);
            return aberta.Valor;
        }

        await AbertaAsync();
        var cancelada = await AbertaAsync();
        var versao = (await ExecutarAsync(carla, new ObterMinhaSolicitacao(cancelada))).Valor!.Versao;
        await Ok(carla, new CancelarMinhaSolicitacao(cancelada, versao));
        var distribuida = await AbertaAsync();
        var ficha = (await ExecutarAsync(_diana, new ObterSolicitacao(distribuida))).Valor!;
        (await ExecutarAsync(_diana, new CriarAtividadeDaSolicitacao(
            distribuida, ficha.Versao, "Certidão", "x", Dia, null, null, 1, false, false, [], false))).Sucesso.Should().BeTrue();

        (await QuadrosAsync(_diana, minhas: false)).SolicitacoesPendentes.Should().Be(1);
        (await QuadrosAsync(_diana, minhas: true)).SolicitacoesPendentes.Should().Be(1, "solicitação não tem dono antes de distribuída");
        (await QuadrosAsync(_pedro, minhas: false)).SolicitacoesPendentes.Should().BeNull();
        (await ExecutarAsync(carla, new ObterQuadrosDoInicio())).Erro.Should().Be(TipoErro.AcessoNegado);
    }

    [Fact]
    public async Task Excluida_e_entrada_de_responsavel_excluida_nao_contam()
    {
        var excluida = await NaSituacaoAsync(StatusAtividade.EmAndamento, Papel.AsDuas, Dia, urgente: true);
        await Ok(_diana, new ExcluirAtividade(excluida.Id));
        var saiu = await NaSituacaoAsync(StatusAtividade.EmAndamento, Papel.SoResponsavel, Dia, urgente: false);
        // Diana sai; ficam Davi (revisor) e Paula.
        await Ok(_diana, new DefinirResponsaveisDaAtividade(saiu.Id, [new ResponsavelEntrada(_davi, null), new ResponsavelEntrada(_paula, null)], _davi));
        var doPedro = await NaSituacaoAsync(StatusAtividade.EmAndamento, Papel.Nenhum, Dia, urgente: false);
        await Ok(_diana, new DefinirResponsaveisDaAtividade(doPedro.Id, [new ResponsavelEntrada(_paula, null)], _davi));

        (await QuadrosAsync(_diana, minhas: true)).EmAberto.Should().Be(0);
        (await QuadrosAsync(_diana, minhas: false)).EmAberto.Should().Be(2);
        (await QuadrosAsync(_pedro, minhas: false)).EmAberto.Should().Be(0);
        await CadaQuadroIgualALista(_diana, minhas: true);
        await CadaQuadroIgualALista(_pedro, minhas: false);
    }

    /// <summary>O calendário do escritório com o dia trocado à mão.</summary>
    private sealed class CalendarioDeTeste(DateOnly hoje) : ICalendarioDoEscritorio
    {
        private static readonly TimeZoneInfo Fuso = TimeZoneInfo.FindSystemTimeZoneById("America/Sao_Paulo");

        public DateOnly Hoje { get; set; } = hoje;

        public DateTime ParaLocal(DateTime utc) => ConversaoDeFuso.ParaLocal(Fuso, utc);

        public DateTime InicioDoDiaEmUtc(DateOnly dia) => ConversaoDeFuso.InicioDoDiaEmUtc(Fuso, dia);
    }
}
