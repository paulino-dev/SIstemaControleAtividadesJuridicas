using AtividadesJuridicas.Domain.Atividades;

namespace AtividadesJuridicas.Application.Relatorios.Cliente;

/// <summary>Uma transição do histórico da atividade, só com o que as regras de tempo usam.</summary>
public sealed record TransicaoLida(DateTime DataHora, int Ordem, StatusAtividade StatusNovo);

/// <summary>
/// O que o relatório sabe de uma atividade no período. <paramref name="CriadaEm"/>: a primeira transição.
/// <paramref name="ConcluidaEm"/>: a última conclusão antes do fim, só quando a situação no fim é Concluída.
/// </summary>
public sealed record SituacaoNoPeriodo(
    bool Entra, StatusAtividade? SituacaoNoFim, DateTime CriadaEm, DateTime? ConcluidaEm, bool ConcluidaNoPeriodo);

/// <summary>
/// As regras de tempo da atividade no relatório do cliente (spec do relatório do cliente, seção 4). O período é
/// <c>[inicio, fim)</c>, em UTC; as transições valem pela ordem de <c>DataHora</c> e, no empate, de <c>Ordem</c>.
/// </summary>
public static class AtividadeNoPeriodo
{
    /// <summary>Nem Concluída nem Cancelada. Inclui a Suspensa (não é a regra "em aberto" da #7).</summary>
    public static bool NaoEncerrada(StatusAtividade status) => !status.EstaEncerrada();

    /// <summary>A situação da última transição antes do instante (exclusivo); nula se a atividade ainda não existia.</summary>
    public static StatusAtividade? SituacaoEm(IReadOnlyList<TransicaoLida> transicoes, DateTime instante)
    {
        ArgumentNullException.ThrowIfNull(transicoes);
        return Ordenadas(transicoes).LastOrDefault(t => t.DataHora < instante)?.StatusNovo;
    }

    public static SituacaoNoPeriodo Avaliar(IReadOnlyList<TransicaoLida> transicoes, DateTime inicio, DateTime fim)
    {
        ArgumentNullException.ThrowIfNull(transicoes);
        if (transicoes.Count == 0)
            throw new InvalidOperationException("Atividade sem nenhuma transição no histórico.");

        var ordenadas = Ordenadas(transicoes);
        var antesDoFim = ordenadas.Where(t => t.DataHora < fim).ToList();
        var situacaoNoInicio = ordenadas.LastOrDefault(t => t.DataHora < inicio)?.StatusNovo;
        var situacaoNoFim = antesDoFim.LastOrDefault()?.StatusNovo;

        var entra = antesDoFim.Count > 0
            && ((situacaoNoInicio is { } noInicio && NaoEncerrada(noInicio))
                || antesDoFim.Any(t => t.DataHora >= inicio && NaoEncerrada(t.StatusNovo)));

        var conclusao = situacaoNoFim == StatusAtividade.Concluida
            ? antesDoFim.Last(t => t.StatusNovo == StatusAtividade.Concluida)
            : null;

        return new SituacaoNoPeriodo(
            entra, situacaoNoFim, ordenadas[0].DataHora, conclusao?.DataHora,
            conclusao is not null && conclusao.DataHora >= inicio);
    }

    private static List<TransicaoLida> Ordenadas(IReadOnlyList<TransicaoLida> transicoes) =>
        [.. transicoes.OrderBy(t => t.DataHora).ThenBy(t => t.Ordem)];
}
