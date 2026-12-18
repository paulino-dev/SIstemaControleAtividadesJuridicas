using AtividadesJuridicas.Domain.Comum;
using AtividadesJuridicas.Domain.Identidade;

namespace AtividadesJuridicas.Domain.Atividades;

public sealed class Atividade : Entidade
{
    public const int TamanhoMaximoTitulo = 200;
    public const int TamanhoMaximoDescricao = 10000;
    public const int ComplexidadeMinima = 1;
    public const int ComplexidadeMaxima = 3;
    public const string ComplexidadeInvalida = "A complexidade deve ser 1, 2 ou 3.";

    public const string SoORevisor = "Somente o revisor da atividade pode aprová-la ou devolvê-la.";
    public const string RevisorTravado =
        "O revisor desta atividade é o seu único responsável de Diretoria e não pode ser outro.";

    public const string RevisorPrecisaSerDiretor =
        "O revisor precisa ser um usuário ativo de Diretoria. Peça à Diretoria para trocar o revisor da atividade.";

    public const string MotivoDeResponsavelRemovido = "Responsável pendente removido.";

    public const string ClienteDaSolicitacaoTravado =
        "O cliente de uma atividade criada a partir de uma solicitação não pode ser trocado.";

    public const string SolicitacaoExigeCliente =
        "Uma atividade criada a partir de uma solicitação precisa ter cliente.";

    public const string DataDeEntregaJaDefinida = "A data de entrega já está definida. Para mudá-la, use Editar.";

    private const string SoAlteraResponsaveis =
        "Os responsáveis só podem ser alterados enquanto a atividade está criada, em andamento, em correção ou reaberta.";
    private const string DataObrigatoriaComResponsaveis =
        "A data de entrega é obrigatória depois que a atividade recebe responsáveis.";
    private const string SoAguardandoRevisao =
        "A atividade só pode ser aprovada ou devolvida quando está feita ou corrigida.";

    private readonly List<AtividadeResponsavel> _responsaveis = [];
    private readonly List<AtividadeHistoricoStatus> _historico = [];

    private Atividade() { }

    public string Titulo { get; private set; } = null!;
    public string Descricao { get; private set; } = null!;

    /// <summary>Obrigatória sempre que a atividade tem responsáveis (a partir de Em andamento).</summary>
    public DateOnly? DataEntrega { get; private set; }

    /// <summary>Nível de dificuldade: de <see cref="ComplexidadeMinima"/> a <see cref="ComplexidadeMaxima"/>.</summary>
    public int Complexidade { get; private set; }

    public StatusAtividade Status { get; private set; }

    /// <summary>Preenchido ao entrar em Concluida; limpo ao reabrir.</summary>
    public DateTime? ConcluidaEm { get; private set; }

    public Guid? ClienteId { get; private set; }
    public Guid? ProcessoId { get; private set; }
    public Guid? AreaAtuacaoId { get; private set; }
    public TipoAutor TipoAutor { get; private set; }
    public Guid? AutorId { get; private set; }
    public Guid? RevisorId { get; private set; }

    /// <summary>A solicitação do cliente que originou a atividade. Definida só na criação e nunca alterada.</summary>
    public Guid? SolicitacaoId { get; private set; }

    /// <summary>
    /// A marca da Diretoria para a atividade com pressa. Nenhuma regra do fluxo depende dela, e ela fica guardada ao
    /// concluir ou cancelar; a etiqueta segue <see cref="MostraUrgente"/>.
    /// </summary>
    public bool Urgente { get; private set; }

    /// <summary>A etiqueta "Urgente" aparece: a marca está ligada e a atividade não está encerrada.</summary>
    public bool MostraUrgente => Urgente && !Status.EstaEncerrada();

    /// <summary>Versão da linha, mantida pelo banco (controle de concorrência otimista).</summary>
    [NaoAuditar]
    public uint Versao { get; private set; }

    /// <summary>
    /// Aumenta a cada mudança nos responsáveis ou nas partes. Faz essa mudança gravar também a linha da
    /// atividade, acionando a verificação de concorrência: duas conclusões simultâneas não passam as duas.
    /// </summary>
    [NaoAuditar]
    public int VersaoDasPartes { get; private set; }

    public IReadOnlyCollection<AtividadeResponsavel> Responsaveis => _responsaveis;
    public IReadOnlyCollection<AtividadeHistoricoStatus> Historico => _historico;

    public bool PodeAlterarResponsaveis => Status is
        StatusAtividade.Criada or StatusAtividade.EmAndamento or StatusAtividade.ParaCorrecao or StatusAtividade.Reaberta;

    public bool PodeTrocarRevisor => !Status.EstaEncerrada();

    private bool AguardaPartes => Status is
        StatusAtividade.EmAndamento or StatusAtividade.ParaCorrecao or StatusAtividade.Reaberta;

    private bool AguardaRevisao => Status is StatusAtividade.Feita or StatusAtividade.Corrigida;

    /// <param name="solicitacaoId">
    /// A solicitação do cliente de onde a atividade nasce; exige que o vínculo tenha cliente (o da solicitação).
    /// </param>
    public static Atividade Criar(
        DadosDaAtividade dados, VinculoDaAtividade vinculo, TipoAutor tipoAutor, Guid? autorId, DateTime agoraUtc,
        Guid? solicitacaoId = null, bool urgente = false)
    {
        ExigirUtc(agoraUtc);
        if (solicitacaoId == Guid.Empty)
            throw new ArgumentException("Solicitação inválida.", nameof(solicitacaoId));
        Validar(dados, temResponsaveis: false);
        ArgumentNullException.ThrowIfNull(vinculo);
        if (solicitacaoId is not null && vinculo.ClienteId is null)
            throw new ExcecaoDeDominio(SolicitacaoExigeCliente);
        if (!Enum.IsDefined(tipoAutor))
            throw new ExcecaoDeDominio("Tipo de autor inválido.");
        if (tipoAutor == TipoAutor.Usuario && (autorId is null || autorId == Guid.Empty))
            throw new ExcecaoDeDominio("O autor da atividade é obrigatório.");
        if (tipoAutor == TipoAutor.Sistema && autorId is not null)
            throw new ExcecaoDeDominio("Atividade criada pelo sistema não tem autor.");

        var atividade = new Atividade
        {
            TipoAutor = tipoAutor, AutorId = autorId, Status = StatusAtividade.Criada, SolicitacaoId = solicitacaoId,
            Urgente = urgente,
        };
        atividade.Aplicar(dados, vinculo);
        atividade._historico.Add(new AtividadeHistoricoStatus(
            atividade.Id, 1, null, StatusAtividade.Criada, autorId, agoraUtc, null));
        return atividade;
    }

    /// <summary>
    /// Em atividade criada a partir de uma solicitação, o cliente é o da solicitação e não pode ser trocado
    /// (nem removido); o processo escolhido tem de ser dele, pela regra do vínculo.
    /// </summary>
    public void Alterar(DadosDaAtividade dados, VinculoDaAtividade vinculo)
    {
        Validar(dados, _responsaveis.Count > 0);
        ArgumentNullException.ThrowIfNull(vinculo);
        if (SolicitacaoId is not null && vinculo.ClienteId != ClienteId)
            throw new ExcecaoDeDominio(ClienteDaSolicitacaoTravado);
        Aplicar(dados, vinculo);
    }

    /// <summary>
    /// Deixa a atividade com exatamente os responsáveis informados e reavalia o revisor. A entrada de quem
    /// permanece é preservada (com a conclusão da sua parte). Em atividade criada, o primeiro responsável a
    /// direciona; nos demais status, se todos os que ficaram já concluíram, a atividade avança.
    /// </summary>
    /// <param name="dataEntrega">
    /// A data de entrega da atividade que ainda não tem, gravada na mesma operação (só depois de tudo verificado).
    /// Recusada quando a atividade já tem data: para mudá-la, edita-se a atividade.
    /// </param>
    public AlteracaoDeResponsaveis DefinirResponsaveis(
        IReadOnlyCollection<ResponsavelInformado> responsaveis, PessoaDaAtividade? revisor, DateTime agoraUtc, Guid? atorId,
        DateOnly? dataEntrega = null)
    {
        ExigirUtc(agoraUtc);
        ArgumentNullException.ThrowIfNull(responsaveis);
        if (responsaveis.Any(r => r is null || r.Pessoa is null))
            throw new ArgumentException("A lista de responsáveis não pode conter elemento nulo.", nameof(responsaveis));
        if (responsaveis.Any(r => r.Pessoa.UsuarioId == Guid.Empty))
            throw new ExcecaoDeDominio("Usuário inválido.");

        // Tudo é verificado antes de qualquer mudança, para não deixar a atividade pela metade.
        if (!PodeAlterarResponsaveis)
            throw new ExcecaoDeDominio(SoAlteraResponsaveis);
        if (responsaveis.Select(r => r.Pessoa.UsuarioId).Distinct().Count() != responsaveis.Count)
            throw new ExcecaoDeDominio("Um usuário não pode se repetir entre os responsáveis.");
        if (responsaveis.Any(r => Texto(r.Direcionamento) is { Length: > AtividadeResponsavel.TamanhoMaximoDirecionamento }))
            throw new ExcecaoDeDominio(
                $"O direcionamento deve ter até {AtividadeResponsavel.TamanhoMaximoDirecionamento} caracteres.");

        var novos = responsaveis.Where(r => _responsaveis.All(e => e.UsuarioId != r.Pessoa.UsuarioId)).ToList();
        if (novos.Any(r => !r.Pessoa.Ativo))
            throw new ExcecaoDeDominio("Usuário inativo não pode ser incluído como responsável.");
        if (responsaveis.Any(r => r.Pessoa.Tipo == TipoPerfil.Cliente))
            throw new ExcecaoDeDominio("Usuário de cliente não pode ser responsável por atividade.");
        if (Status != StatusAtividade.Criada && responsaveis.Count == 0)
            throw new ExcecaoDeDominio("A atividade precisa de ao menos um responsável.");
        if (dataEntrega is not null && DataEntrega is not null)
            throw new ExcecaoDeDominio(DataDeEntregaJaDefinida);

        var revisorId = ResolverRevisor([.. responsaveis.Select(r => r.Pessoa)], revisor);
        if (responsaveis.Count > 0)
        {
            if (revisorId is null)
                throw new ExcecaoDeDominio("Informe o revisor da atividade.");
            if ((dataEntrega ?? DataEntrega) is null)
                throw new ExcecaoDeDominio("Informe a data de entrega antes de definir os responsáveis.");
        }

        if (dataEntrega is not null) DataEntrega = dataEntrega;

        var ids = responsaveis.Select(r => r.Pessoa.UsuarioId).ToHashSet();
        var removidos = _responsaveis.Where(e => !ids.Contains(e.UsuarioId)).ToList();
        var direcionamentoAlterado = new List<Guid>();

        foreach (var entrada in removidos) _responsaveis.Remove(entrada);
        foreach (var informado in responsaveis)
        {
            var direcionamento = Texto(informado.Direcionamento);
            var existente = _responsaveis.FirstOrDefault(e => e.UsuarioId == informado.Pessoa.UsuarioId);
            if (existente is null)
            {
                _responsaveis.Add(new AtividadeResponsavel(Id, informado.Pessoa.UsuarioId, direcionamento));
            }
            else if (existente.Direcionamento != direcionamento)
            {
                existente.AlterarDirecionamento(direcionamento);
                direcionamentoAlterado.Add(existente.UsuarioId);
            }
        }

        RevisorId = revisorId;

        var alteracao = new AlteracaoDeResponsaveis(
            [.. novos.Select(r => r.Pessoa.UsuarioId)], [.. removidos.Select(e => e.UsuarioId)], direcionamentoAlterado);
        if (alteracao.Houve) VersaoDasPartes++;

        if (Status == StatusAtividade.Criada && _responsaveis.Count > 0)
            Transicionar(StatusAtividade.EmAndamento, atorId, agoraUtc, null);
        else
            AvancarSeTodosConcluiram(
                atorId, agoraUtc,
                responsaveis.Count == 1 && responsaveis.First().Pessoa.EhDiretoriaAtiva && atorId == RevisorId,
                MotivoDeResponsavelRemovido);

        return alteracao;
    }

    /// <summary><paramref name="responsaveisAtuais"/>: os responsáveis de agora, para reavaliar o travamento.</summary>
    public void TrocarRevisor(PessoaDaAtividade revisor, IReadOnlyCollection<PessoaDaAtividade> responsaveisAtuais)
    {
        ArgumentNullException.ThrowIfNull(revisor);
        ArgumentNullException.ThrowIfNull(responsaveisAtuais);
        if (responsaveisAtuais.Any(p => p is null))
            throw new ArgumentException("A lista de responsáveis não pode conter elemento nulo.", nameof(responsaveisAtuais));
        if (responsaveisAtuais.Count != _responsaveis.Count
            || !responsaveisAtuais.Select(p => p.UsuarioId).ToHashSet().SetEquals(_responsaveis.Select(e => e.UsuarioId)))
            throw new ArgumentException("A lista informada não é a dos responsáveis atuais.", nameof(responsaveisAtuais));
        if (!PodeTrocarRevisor)
            throw new ExcecaoDeDominio("O revisor não pode ser trocado em atividade concluída ou cancelada.");

        RevisorId = ResolverRevisor(responsaveisAtuais, revisor);
    }

    public void ConcluirParte(PessoaDaAtividade quem, DateTime agoraUtc)
    {
        ArgumentNullException.ThrowIfNull(quem);
        ExigirUtc(agoraUtc);
        var usuarioId = quem.UsuarioId;
        if (!AguardaPartes)
            throw new ExcecaoDeDominio(
                "A parte só pode ser concluída enquanto a atividade está em andamento, em correção ou reaberta.");

        var parte = _responsaveis.FirstOrDefault(e => e.UsuarioId == usuarioId)
            ?? throw new ExcecaoDeDominio("Você não é responsável por esta atividade.");
        if (!parte.Pendente)
            throw new ExcecaoDeDominio("Sua parte já está concluída.");

        parte.Concluir(agoraUtc);
        VersaoDasPartes++;
        AvancarSeTodosConcluiram(usuarioId, agoraUtc, quem.EhDiretoriaAtiva, null);
    }

    public void Aprovar(PessoaDaAtividade revisor, DateTime agoraUtc)
    {
        ExigirUtc(agoraUtc);
        ExigirRevisao(revisor);
        Transicionar(StatusAtividade.Concluida, revisor.UsuarioId, agoraUtc, null);
    }

    /// <summary>Devolve para correção: só as partes dos responsáveis selecionados voltam a ficar pendentes.</summary>
    public void Devolver(PessoaDaAtividade revisor, string motivo, IReadOnlyCollection<Guid> responsaveis, DateTime agoraUtc)
    {
        ExigirUtc(agoraUtc);
        ExigirRevisao(revisor);
        var motivoValido = MotivoValido(motivo);
        ReabrirPartes(responsaveis);
        Transicionar(StatusAtividade.ParaCorrecao, revisor.UsuarioId, agoraUtc, motivoValido);
    }

    public void Reabrir(string motivo, IReadOnlyCollection<Guid> responsaveis, DateTime agoraUtc, Guid? atorId)
    {
        ExigirUtc(agoraUtc);
        if (Status != StatusAtividade.Concluida)
            throw new ExcecaoDeDominio("Só uma atividade concluída pode ser reaberta.");

        var motivoValido = MotivoValido(motivo);
        ReabrirPartes(responsaveis);
        Transicionar(StatusAtividade.Reaberta, atorId, agoraUtc, motivoValido);
    }

    /// <summary>
    /// A situação para onde a atividade suspensa ou cancelada volta: a última em aberto do histórico (a linha de maior
    /// Ordem cujo status novo está em aberto). Nula nas outras situações. Suspensa e Cancelada nunca são volta, então a
    /// cancelada enquanto suspensa volta direto ao trabalho.
    /// </summary>
    public StatusAtividade? SituacaoDeVolta =>
        Status is not (StatusAtividade.Suspensa or StatusAtividade.Cancelada)
            ? null
            : _historico.Where(h => h.StatusNovo.EstaEmAberto()).MaxBy(h => h.Ordem)?.StatusNovo
              ?? throw new InvalidOperationException("O histórico da atividade não tem nenhuma situação em aberto.");

    public void Suspender(string motivo, DateTime agoraUtc, Guid? atorId)
    {
        ExigirUtc(agoraUtc);
        if (!Status.EstaEmAberto())
            throw new ExcecaoDeDominio("Só uma atividade em aberto pode ser suspensa.");

        Transicionar(StatusAtividade.Suspensa, atorId, agoraUtc, MotivoValido(motivo));
    }

    /// <summary>Volta à <see cref="SituacaoDeVolta"/> com a data de entrega informada; o motivo é opcional.</summary>
    public void Retomar(DateOnly? dataEntrega, string? motivo, DateTime agoraUtc, Guid? atorId)
    {
        ExigirUtc(agoraUtc);
        if (Status != StatusAtividade.Suspensa)
            throw new ExcecaoDeDominio("Só uma atividade suspensa pode ser retomada.");

        var motivoValido = string.IsNullOrWhiteSpace(motivo) ? null : MotivoValido(motivo);
        Voltar(dataEntrega, motivoValido, agoraUtc, atorId);
    }

    public void Cancelar(string motivo, DateTime agoraUtc, Guid? atorId)
    {
        ExigirUtc(agoraUtc);
        if (Status.EstaEncerrada())
            throw new ExcecaoDeDominio("Só uma atividade em aberto ou suspensa pode ser cancelada.");

        Transicionar(StatusAtividade.Cancelada, atorId, agoraUtc, MotivoValido(motivo));
    }

    /// <summary>Volta à <see cref="SituacaoDeVolta"/> com a data de entrega informada e o motivo.</summary>
    public void Reativar(DateOnly? dataEntrega, string motivo, DateTime agoraUtc, Guid? atorId)
    {
        ExigirUtc(agoraUtc);
        if (Status != StatusAtividade.Cancelada)
            throw new ExcecaoDeDominio("Só uma atividade cancelada pode ser reativada.");

        Voltar(dataEntrega, MotivoValido(motivo), agoraUtc, atorId);
    }

    // Retomar e reativar: confere a data antes de mudar qualquer coisa; as partes ficam como estão.
    private void Voltar(DateOnly? dataEntrega, string? motivo, DateTime agoraUtc, Guid? atorId)
    {
        var volta = SituacaoDeVolta!.Value;
        if (_responsaveis.Count > 0 && dataEntrega is null)
            throw new ExcecaoDeDominio(DataObrigatoriaComResponsaveis);

        DataEntrega = dataEntrega;
        Transicionar(volta, atorId, agoraUtc, motivo);
    }

    /// <summary>
    /// A área de uma atividade com processo é a do processo: quando ela muda, a atividade a acompanha.
    /// Vale em qualquer status e não gera histórico nem mexe nas partes.
    /// </summary>
    public void AcompanharAreaDoProcesso(Guid areaAtuacaoId)
    {
        if (ProcessoId is null)
            throw new InvalidOperationException("Só uma atividade com processo acompanha a área dele.");
        if (areaAtuacaoId == Guid.Empty)
            throw new ArgumentException("Área de atuação inválida.", nameof(areaAtuacaoId));

        AreaAtuacaoId = areaAtuacaoId;
    }

    /// <summary>"Atrasada" não é status: é a data de entrega anterior a hoje em atividade em aberto.</summary>
    public bool EstaAtrasada(DateOnly hoje) => Status.EstaEmAberto() && DataEntrega < hoje;

    /// <summary>"Prazo hoje": em aberto e com a entrega em <paramref name="hoje"/> (a data do escritório).</summary>
    public bool VenceHoje(DateOnly hoje) => Status.EstaEmAberto() && DataEntrega == hoje;

    /// <summary>Liga ou desliga a marca Urgente, em qualquer situação, como a edição.</summary>
    public void DefinirUrgencia(bool urgente) => Urgente = urgente;

    public bool EhResponsavel(Guid usuarioId) => _responsaveis.Any(e => e.UsuarioId == usuarioId);

    // Exatamente um responsável ativo de Diretoria: ele é o revisor e não pode ser outro. Caso contrário,
    // vale o informado (que precisa ser diretor ativo) ou, sem informado, o revisor atual é mantido.
    private Guid? ResolverRevisor(IReadOnlyCollection<PessoaDaAtividade> responsaveis, PessoaDaAtividade? informado)
    {
        if (informado is not null && informado.UsuarioId == Guid.Empty)
            throw new ExcecaoDeDominio("Usuário inválido.");

        var diretores = responsaveis.Where(p => p.EhDiretoriaAtiva).ToList();
        if (diretores.Count == 1)
        {
            var travado = diretores[0].UsuarioId;
            if (informado is not null && informado.UsuarioId != travado && informado.UsuarioId != RevisorId)
                throw new ExcecaoDeDominio(RevisorTravado);
            return travado;
        }

        if (informado is null || informado.UsuarioId == RevisorId) return RevisorId;
        if (!informado.EhDiretoriaAtiva)
            throw new ExcecaoDeDominio("O revisor deve ser um usuário ativo de Diretoria.");
        return informado.UsuarioId;
    }

    private void ExigirRevisao(PessoaDaAtividade revisor)
    {
        ArgumentNullException.ThrowIfNull(revisor);
        if (!AguardaRevisao)
            throw new ExcecaoDeDominio(SoAguardandoRevisao);
        if (RevisorId != revisor.UsuarioId)
            throw new ExcecaoDeDominio(SoORevisor);
        if (!revisor.EhDiretoriaAtiva)
            throw new ExcecaoDeDominio(RevisorPrecisaSerDiretor);
    }

    private static void ExigirUtc(DateTime valor)
    {
        if (valor.Kind != DateTimeKind.Utc)
            throw new ArgumentException("O horário deve estar em UTC.", nameof(valor));
    }

    // Valida tudo antes de reabrir a primeira parte.
    private void ReabrirPartes(IReadOnlyCollection<Guid> responsaveis)
    {
        ArgumentNullException.ThrowIfNull(responsaveis);
        var selecionados = responsaveis.Distinct().ToList();
        if (selecionados.Count == 0)
            throw new ExcecaoDeDominio("Selecione ao menos um responsável.");
        if (selecionados.Any(id => _responsaveis.All(e => e.UsuarioId != id)))
            throw new ExcecaoDeDominio("Responsável selecionado não faz parte da atividade.");

        foreach (var parte in _responsaveis.Where(e => selecionados.Contains(e.UsuarioId))) parte.Reabrir();
        VersaoDasPartes++;
    }

    // unicoResponsavelEhDiretorAtivo: o atalho só vale se o único responsável é o revisor e ainda é diretor ativo
    // (ao remover responsáveis, também só se quem age é o próprio revisor).
    private void AvancarSeTodosConcluiram(Guid? usuarioId, DateTime agoraUtc, bool unicoResponsavelEhDiretorAtivo, string? motivo)
    {
        if (!AguardaPartes || _responsaveis.Count == 0 || _responsaveis.Any(e => e.Pendente)) return;

        Transicionar(
            Status == StatusAtividade.ParaCorrecao ? StatusAtividade.Corrigida : StatusAtividade.Feita,
            usuarioId, agoraUtc, motivo);

        // O revisor é o único responsável: não há a quem submeter, a atividade se conclui.
        if (unicoResponsavelEhDiretorAtivo && _responsaveis.Count == 1 && _responsaveis[0].UsuarioId == RevisorId)
            Transicionar(StatusAtividade.Concluida, usuarioId, agoraUtc, motivo);
    }

    private void Transicionar(StatusAtividade novo, Guid? usuarioId, DateTime agoraUtc, string? motivo)
    {
        _historico.Add(new AtividadeHistoricoStatus(Id, _historico.Count + 1, Status, novo, usuarioId, agoraUtc, motivo));
        Status = novo;
        ConcluidaEm = novo == StatusAtividade.Concluida ? agoraUtc : null;
    }

    private void Aplicar(DadosDaAtividade dados, VinculoDaAtividade vinculo)
    {
        Titulo = dados.Titulo.Trim();
        Descricao = dados.Descricao.Trim();
        DataEntrega = dados.DataEntrega;
        Complexidade = dados.Complexidade;
        ClienteId = vinculo.ClienteId;
        ProcessoId = vinculo.ProcessoId;
        AreaAtuacaoId = vinculo.AreaAtuacaoId;
    }

    private static void Validar(DadosDaAtividade dados, bool temResponsaveis)
    {
        ArgumentNullException.ThrowIfNull(dados);
        if (string.IsNullOrWhiteSpace(dados.Titulo))
            throw new ExcecaoDeDominio("O título da atividade é obrigatório.");
        if (dados.Titulo.Trim().Length > TamanhoMaximoTitulo)
            throw new ExcecaoDeDominio($"O título da atividade deve ter até {TamanhoMaximoTitulo} caracteres.");
        if (string.IsNullOrWhiteSpace(dados.Descricao))
            throw new ExcecaoDeDominio("A descrição da atividade é obrigatória.");
        if (dados.Descricao.Trim().Length > TamanhoMaximoDescricao)
            throw new ExcecaoDeDominio($"A descrição da atividade deve ter até {TamanhoMaximoDescricao} caracteres.");
        if (dados.Complexidade is < ComplexidadeMinima or > ComplexidadeMaxima)
            throw new ExcecaoDeDominio(ComplexidadeInvalida);
        if (temResponsaveis && dados.DataEntrega is null)
            throw new ExcecaoDeDominio(DataObrigatoriaComResponsaveis);
    }

    private static string MotivoValido(string? motivo)
    {
        if (string.IsNullOrWhiteSpace(motivo))
            throw new ExcecaoDeDominio("Informe o motivo.");
        if (motivo.Trim().Length > AtividadeHistoricoStatus.TamanhoMaximoMotivo)
            throw new ExcecaoDeDominio($"O motivo deve ter até {AtividadeHistoricoStatus.TamanhoMaximoMotivo} caracteres.");
        return motivo.Trim();
    }

    private static string? Texto(string? valor) => string.IsNullOrWhiteSpace(valor) ? null : valor.Trim();
}
