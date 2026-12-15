using AtividadesJuridicas.Application.Solicitacoes;
using AtividadesJuridicas.Domain.Solicitacoes;

namespace AtividadesJuridicas.Application.Relatorios.Cliente;

/// <summary>
/// A situação de uma solicitação no fim do período (spec do relatório do cliente, seção 4). A atividade viva ligada
/// conta se já existia antes do fim; o cancelamento pelo cliente conta se aconteceu antes do fim.
/// </summary>
public static class SolicitacaoNoPeriodo
{
    /// <summary>A atividade ligada existia no fim: a primeira transição dela é anterior ao fim.</summary>
    public static bool AtividadeExistiaNoFim(IReadOnlyList<TransicaoLida>? transicoes, DateTime fim) =>
        transicoes is { Count: > 0 } && transicoes.Min(t => t.DataHora) < fim;

    /// <summary>Como o cliente a lê, com a precedência da #7 aplicada aos valores no fim.</summary>
    public static SituacaoParaOCliente ParaOCliente(
        IReadOnlyList<TransicaoLida>? transicoesDaAtividade, DateTime? canceladaEm, DateTime fim)
    {
        var statusNoFim = AtividadeExistiaNoFim(transicoesDaAtividade, fim)
            ? AtividadeNoPeriodo.SituacaoEm(transicoesDaAtividade!, fim)
            : null;
        return SituacaoDaSolicitacaoParaOCliente.De(statusNoFim, CanceladaNoFim(canceladaEm, fim));
    }

    /// <summary>Como a Diretoria a lê: com atividade no fim, distribuída; senão, cancelada ou aguardando.</summary>
    public static SituacaoDaSolicitacao ParaADiretoria(
        IReadOnlyList<TransicaoLida>? transicoesDaAtividade, DateTime? canceladaEm, DateTime fim) =>
        AtividadeExistiaNoFim(transicoesDaAtividade, fim) ? SituacaoDaSolicitacao.EmAtividade
        : CanceladaNoFim(canceladaEm, fim) ? SituacaoDaSolicitacao.Cancelada
        : SituacaoDaSolicitacao.Aguardando;

    private static bool CanceladaNoFim(DateTime? canceladaEm, DateTime fim) => canceladaEm is { } em && em < fim;
}
