using AtividadesJuridicas.Application.Comum;
using AtividadesJuridicas.Domain.Atividades;

namespace AtividadesJuridicas.Application.Atividades;

public static class AtividadesOpcoes
{
    public const int TamanhoDaPagina = 20;
}

/// <summary>O filtro de prazo da lista: as em aberto que vencem hoje, ou as em aberto já vencidas.</summary>
public enum PrazoDoFiltro
{
    Hoje = 1,
    Atrasadas = 2,
}

/// <summary>
/// <paramref name="Hoje"/>: a data de hoje no fuso do escritório, para decidir o prazo.
/// <paramref name="SomenteUrgentes"/>: só as com a marca, em qualquer situação.
/// <paramref name="MinhasDe"/>: o "Minhas" de um diretor: as atividades em que ele é responsável ou revisor, mais as
/// que não têm nenhum responsável.
/// </summary>
public sealed record FiltroDeAtividades(
    StatusAtividade? Status, Guid? ResponsavelId, Guid? RevisorId, Guid? ClienteId, Guid? ProcessoId, PrazoDoFiltro? Prazo,
    string? Busca, DateOnly Hoje, GrupoDeSituacao? Grupo, bool SomenteUrgentes = false, Guid? MinhasDe = null);

public sealed record AtividadeResumo(
    Guid Id, string Titulo, StatusAtividade Status, DateOnly? DataEntrega, bool Atrasada, string? ClienteNome,
    string? ProcessoTitulo, string? AreaNome, IReadOnlyList<string> Responsaveis, string? RevisorNome, int Complexidade,
    bool MostraUrgente);

/// <summary>
/// <paramref name="NoEscopo"/>: todas as atividades que o usuário pode listar, sem nenhum filtro (a Diretoria, o
/// escritório inteiro; os demais, as atividades em que são responsáveis). <paramref name="Atrasadas"/>: as atrasadas
/// desse mesmo escopo. São os contadores do subtítulo e dos chips da lista, que não mudam com o filtro.
/// </summary>
public sealed record PaginaDeAtividades(
    IReadOnlyList<AtividadeResumo> Itens, int Total, int Numero, int Tamanho, int NoEscopo, int Atrasadas)
    : Pagina<AtividadeResumo>(Itens, Total, Numero, Tamanho);

public sealed record ContagemDeAtividades(int Total, int Atrasadas);

/// <summary>
/// Uma atividade no dia da entrega, no calendário. <paramref name="SomenteRevisao"/>: entre as pessoas filtradas, ela
/// só aparece como revisão (alguma é a revisora e nenhuma é responsável).
/// </summary>
public sealed record AtividadeNoCalendario(
    Guid Id, string Titulo, StatusAtividade Status, DateOnly DataEntrega, bool Atrasada, bool SomenteRevisao,
    string? ClienteNome, string? AreaNome, IReadOnlyList<string> Responsaveis, string? RevisorNome);

/// <summary>
/// O período <c>[De, Ate)</c> sobre a data de entrega. <paramref name="SomenteResponsavel"/> é o escopo de quem não é
/// da Diretoria; <paramref name="PessoaIds"/> (nulo = todas) e <paramref name="SemResponsavel"/> são o filtro da
/// Diretoria. Os dois lados nunca vêm juntos. <paramref name="Hoje"/>: para decidir o que está atrasado.
/// </summary>
public sealed record FiltroDoCalendario(
    DateOnly De, DateOnly Ate, Guid? AreaAtuacaoId, bool SemArea, IReadOnlyCollection<Guid>? PessoaIds,
    bool SemResponsavel, Guid? SomenteResponsavel, bool IncluirEncerradasESuspensas, DateOnly Hoje);

/// <summary><paramref name="Direcionamento"/> só vem para a Diretoria e para o próprio responsável.</summary>
public sealed record ResponsavelDetalhe(
    Guid UsuarioId, string Nome, bool DirecionamentoVisivel, string? Direcionamento, DateTime? ConcluidoEm);

public sealed record HistoricoDetalhe(
    StatusAtividade? StatusAnterior, StatusAtividade StatusNovo, string? UsuarioNome, DateTime DataHora, string? Motivo);

/// <summary>O que o usuário pode fazer com a atividade agora.</summary>
public sealed record AcoesDaAtividade(
    bool Editar, bool DefinirResponsaveis, bool TrocarRevisor, bool ConcluirMinhaParte, bool AprovarOuDevolver,
    bool Reabrir, bool Excluir, bool Suspender, bool Retomar, bool Cancelar, bool Reativar);

/// <summary>
/// <paramref name="Versao"/>: a versão da linha, que os formulários devolvem como versão esperada.
/// <paramref name="SolicitacaoId"/>: a solicitação do cliente de onde a atividade nasceu; só a Diretoria a recebe.
/// <paramref name="SituacaoDeVolta"/>: na suspensa ou cancelada, a situação a que ela volta ao ser retomada ou reativada.
/// <paramref name="Urgente"/>: a marca guardada (o formulário a edita). <paramref name="MostraUrgente"/>: se a etiqueta
/// aparece, isto é, a marca numa atividade não encerrada.
/// </summary>
public sealed record AtividadeDetalhe(
    Guid Id, string Titulo, string Descricao, DateOnly? DataEntrega, StatusAtividade Status, bool Atrasada,
    DateTime? ConcluidaEm, Guid? ClienteId, string? ClienteNome, Guid? ProcessoId, string? ProcessoTitulo,
    Guid? AreaAtuacaoId, string? AreaNome, TipoAutor TipoAutor, string? AutorNome, Guid? RevisorId, string? RevisorNome,
    IReadOnlyList<ResponsavelDetalhe> Responsaveis, IReadOnlyList<HistoricoDetalhe> Historico, AcoesDaAtividade Acoes,
    uint Versao, int Complexidade, Guid? SolicitacaoId = null, StatusAtividade? SituacaoDeVolta = null,
    bool Urgente = false, bool MostraUrgente = false);

/// <summary>O cliente que a atividade tem agora, lido do banco sem rastreamento.</summary>
public sealed record ClienteAtualDaAtividade(Guid? ClienteId);

public static class ProdutividadeOpcoes
{
    /// <summary>O mesmo limite da agenda. A tela pede um mês por vez.</summary>
    public const int PeriodoMaximoEmDias = 92;

    public const string ProdutorNaoEncontrado = "Produtor não encontrado.";

    /// <summary>
    /// O mês mais antigo que a tela e a exportação aceitam: janeiro de 2000, o mesmo piso de ano dos eventos
    /// (<c>Evento.AnoMinimoDeInicio</c>).
    /// </summary>
    public static readonly DateOnly PrimeiroMes = new(2000, 1, 1);
}

/// <summary>
/// Uma atividade concluída em que o usuário é responsável. Cliente, processo e área excluídos continuam identificados.
/// <paramref name="ProcessoNumero"/>: o número CNJ formatado. <paramref name="DataEntrega"/>: a entrega combinada atual.
/// <paramref name="ParteConcluidaEm"/>: quando <b>este</b> responsável concluiu a parte dele (UTC).
/// </summary>
public sealed record AtividadeRealizada(Guid Id, string Titulo, int Complexidade, DateTime ConcluidaEm, string? ClienteNome,
    string? ProcessoNumero = null, string? ProcessoTitulo = null, string? AreaNome = null,
    DateOnly? DataEntrega = null, DateTime? ParteConcluidaEm = null);

/// <summary>As atividades realizadas de uma complexidade, da conclusão mais antiga para a mais recente.</summary>
public sealed record GrupoDeComplexidade(int Complexidade, IReadOnlyList<AtividadeRealizada> Atividades)
{
    public int Total => Atividades.Count;
}

/// <summary>
/// <paramref name="PerfilNome"/>, <paramref name="NumeroOab"/> e <paramref name="Ativo"/>: o produtor como está hoje,
/// para o cabeçalho da tela dele (a tela não lista os usuários).
/// <paramref name="Grupos"/>: um por complexidade, em ordem, sempre presentes mesmo vazios.
/// <paramref name="PrimeiraConclusaoEm"/>: a conclusão mais antiga entre as atividades hoje concluídas do produtor.
/// </summary>
public sealed record ProdutividadeDoProdutor(
    Guid ProdutorId, string ProdutorNome, string PerfilNome, string? NumeroOab, bool Ativo,
    IReadOnlyList<GrupoDeComplexidade> Grupos, DateTime? PrimeiraConclusaoEm)
{
    public int Total => Grupos.Sum(g => g.Total);
}

/// <summary>
/// A situação que o cliente enxerga: os nove status internos se resumem a três. <see cref="EmAndamento"/> agrupa as
/// não encerradas (Criada, EmAndamento, Feita, ParaCorrecao, Corrigida, Reaberta e Suspensa); não é a situação
/// <see cref="StatusAtividade.EmAndamento"/> da equipe.
/// </summary>
public enum SituacaoDoAndamento { EmAndamento = 1, Concluida = 2, Cancelada = 3 }

public static class Andamento
{
    public static SituacaoDoAndamento SituacaoDe(StatusAtividade status) => status switch
    {
        StatusAtividade.Concluida => SituacaoDoAndamento.Concluida,
        StatusAtividade.Cancelada => SituacaoDoAndamento.Cancelada,
        _ => SituacaoDoAndamento.EmAndamento,
    };
}

/// <summary>
/// O que o cliente lê de uma atividade sua. Sem Id, descrição, responsáveis, direcionamentos nem status interno.
/// <paramref name="Processo"/>: o número CNJ formatado ou, na falta dele, o título do processo.
/// <paramref name="ConcluidaEm"/>: só quando a situação é <see cref="SituacaoDoAndamento.Concluida"/>.
/// </summary>
public sealed record AtividadeDoAndamento(
    string Titulo, string? AreaNome, string? Processo, SituacaoDoAndamento Situacao, DateTime? ConcluidaEm);

/// <summary>
/// <paramref name="EmAndamento"/>, <paramref name="Concluidas"/> e <paramref name="Canceladas"/>: todas as atividades do
/// cliente, qualquer que seja o filtro.
/// </summary>
public sealed record AndamentoDoCliente(
    Pagina<AtividadeDoAndamento> Atividades, int EmAndamento, int Concluidas, int Canceladas);

public interface IAtividadeRepositorio
{
    /// <summary>A atividade com todos os responsáveis e todo o histórico.</summary>
    Task<Atividade?> ObterPorIdAsync(Guid id, CancellationToken ct);

    /// <summary>
    /// O cliente que a atividade tem agora, lido do banco sem devolver a instância já rastreada neste escopo
    /// (que pode estar defasada). Nulo quando a atividade não existe mais ou foi excluída.
    /// </summary>
    Task<ClienteAtualDaAtividade?> ObterClienteAtualAsync(Guid atividadeId, CancellationToken ct);

    /// <summary>
    /// Ordenada por data de entrega (sem data por último) e, depois, pelas mais recentes. A busca procura no título,
    /// sem diferenciar maiúsculas nem acentos, tratando % e _ como caracteres comuns.
    /// </summary>
    Task<Pagina<AtividadeResumo>> ListarAsync(FiltroDeAtividades filtro, int pagina, int tamanho, CancellationToken ct);

    /// <summary>
    /// Quantas atividades vivas há no escopo (todas; só aquelas em que <paramref name="responsavelId"/> é responsável;
    /// ou o "Minhas" de <paramref name="minhasDe"/>) e quantas delas estão atrasadas: em aberto, com entrega antes de
    /// <paramref name="hoje"/>. Nenhum outro filtro.
    /// </summary>
    Task<ContagemDeAtividades> ContarAsync(Guid? responsavelId, Guid? minhasDe, DateOnly hoje, CancellationToken ct);

    /// <summary>
    /// Para cada filtro, na ordem, quantas atividades vivas a lista traria com ele (o total de <see cref="ListarAsync"/>):
    /// a mesma regra, aplicada a cada filtro. Os quadros da tela inicial contam por aqui.
    /// </summary>
    Task<IReadOnlyList<int>> ContarPorFiltrosAsync(IReadOnlyList<FiltroDeAtividades> filtros, CancellationToken ct);

    /// <summary>
    /// As atividades vivas com entrega no período do filtro, sem ordem garantida (quem chama ordena). Sem a caixa de
    /// encerradas, só as em aberto. Pessoas: responsável, revisora ou, com "sem responsável", a que não tem nenhum.
    /// </summary>
    Task<IReadOnlyList<AtividadeNoCalendario>> ListarDoCalendarioAsync(FiltroDoCalendario filtro, CancellationToken ct);

    void Adicionar(Atividade atividade);

    /// <summary>Exclusão lógica da atividade e das suas filhas.</summary>
    void Remover(Atividade atividade);

    /// <summary>
    /// As atividades concluídas em <c>[deUtc, ateUtc)</c> em que o usuário é responsável, da conclusão mais antiga
    /// para a mais recente. O cliente excluído logicamente continua identificado pelo nome.
    /// </summary>
    Task<IReadOnlyList<AtividadeRealizada>> ListarRealizadasAsync(
        Guid responsavelId, DateTime deUtc, DateTime ateUtc, CancellationToken ct);

    /// <summary>
    /// A conclusão mais antiga entre as atividades hoje concluídas em que o usuário é responsável; nulo se não há
    /// nenhuma.
    /// </summary>
    Task<DateTime?> ObterPrimeiraConclusaoAsync(Guid responsavelId, CancellationToken ct);

    /// <summary>
    /// As atividades vivas do cliente, em andamento primeiro (as mais recentes) e depois as concluídas (da conclusão mais
    /// recente para a mais antiga), com os totais do cliente, que não dependem de <paramref name="situacao"/>.
    /// </summary>
    Task<AndamentoDoCliente> ListarAndamentoAsync(
        Guid clienteId, SituacaoDoAndamento? situacao, int pagina, int tamanho, CancellationToken ct);
}
