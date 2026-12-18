namespace AtividadesJuridicas.Domain.Atividades;

/// <summary>
/// Os dois conjuntos de situações que as regras e as consultas usam, cada um definido só aqui. As listas servem às
/// consultas do EF (<c>Contains</c> vira <c>IN</c>); as extensões, às regras em memória.
/// </summary>
public static class SituacoesDaAtividade
{
    /// <summary>
    /// Em aberto: a atividade está em trabalho e pode atrasar. Nunca Concluída, Suspensa ou Cancelada.
    /// </summary>
    public static IReadOnlyList<StatusAtividade> EmAberto { get; } =
    [
        StatusAtividade.Criada, StatusAtividade.EmAndamento, StatusAtividade.Feita,
        StatusAtividade.ParaCorrecao, StatusAtividade.Corrigida, StatusAtividade.Reaberta,
    ];

    /// <summary>Não encerrada: em aberto ou Suspensa (nem Concluída nem Cancelada).</summary>
    public static IReadOnlyList<StatusAtividade> NaoEncerradas { get; } = [.. EmAberto, StatusAtividade.Suspensa];

    /// <summary>Aguarda partes: os responsáveis trabalham (em andamento, em correção ou reaberta).</summary>
    public static IReadOnlyList<StatusAtividade> AguardamPartes { get; } =
        [StatusAtividade.EmAndamento, StatusAtividade.ParaCorrecao, StatusAtividade.Reaberta];

    /// <summary>Aguarda revisão: as partes foram entregues e o revisor aprova ou devolve (feita ou corrigida).</summary>
    public static IReadOnlyList<StatusAtividade> AguardamRevisao { get; } = [StatusAtividade.Feita, StatusAtividade.Corrigida];

    /// <summary>As situações do grupo.</summary>
    public static IReadOnlyList<StatusAtividade> Do(GrupoDeSituacao grupo) => grupo switch
    {
        GrupoDeSituacao.EmAberto => EmAberto,
        GrupoDeSituacao.NaoEncerradas => NaoEncerradas,
        _ => throw new ArgumentOutOfRangeException(nameof(grupo), grupo, "Grupo de situação desconhecido."),
    };

    public static bool EstaEmAberto(this StatusAtividade status) => EmAberto.Contains(status);

    /// <summary>Encerrada: Concluída ou Cancelada.</summary>
    public static bool EstaEncerrada(this StatusAtividade status) => !NaoEncerradas.Contains(status);

    public static bool AguardaPartes(this StatusAtividade status) => AguardamPartes.Contains(status);

    public static bool AguardaRevisao(this StatusAtividade status) => AguardamRevisao.Contains(status);
}

/// <summary>
/// Um conjunto de situações usado como filtro da lista, no lugar de uma situação só. Os valores ficam gravados no
/// detalhe da auditoria e não mudam.
/// </summary>
public enum GrupoDeSituacao
{
    /// <summary><see cref="SituacoesDaAtividade.EmAberto"/>.</summary>
    EmAberto = 1,

    /// <summary><see cref="SituacoesDaAtividade.NaoEncerradas"/>.</summary>
    NaoEncerradas = 2,
}
