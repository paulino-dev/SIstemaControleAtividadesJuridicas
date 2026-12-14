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

    public static bool EstaEmAberto(this StatusAtividade status) => EmAberto.Contains(status);

    /// <summary>Encerrada: Concluída ou Cancelada.</summary>
    public static bool EstaEncerrada(this StatusAtividade status) => !NaoEncerradas.Contains(status);
}
