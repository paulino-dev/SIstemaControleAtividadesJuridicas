using AtividadesJuridicas.Application.Atividades;
using AtividadesJuridicas.Domain.Atividades;

namespace AtividadesJuridicas.Application.Solicitacoes;

/// <summary>
/// A situação que o cliente lê de uma solicitação sua, pela precedência da #7: a atividade viva decide (concluída,
/// cancelada ou em andamento); sem ela, vale o cancelamento pelo cliente. A lista do portal faz a mesma conta em SQL,
/// por causa do filtro; um teste de integração confere as duas.
/// </summary>
public static class SituacaoDaSolicitacaoParaOCliente
{
    public static SituacaoParaOCliente De(StatusAtividade? statusDaAtividade, bool canceladaPeloCliente) =>
        statusDaAtividade is { } status
            ? Andamento.SituacaoDe(status) switch
            {
                SituacaoDoAndamento.Concluida => SituacaoParaOCliente.Concluida,
                SituacaoDoAndamento.Cancelada => SituacaoParaOCliente.Cancelada,
                _ => SituacaoParaOCliente.EmAndamento,
            }
            : canceladaPeloCliente ? SituacaoParaOCliente.Cancelada : SituacaoParaOCliente.AguardandoAnalise;
}
