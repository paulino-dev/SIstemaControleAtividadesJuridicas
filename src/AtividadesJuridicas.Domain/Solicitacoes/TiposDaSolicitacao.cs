namespace AtividadesJuridicas.Domain.Solicitacoes;

/// <summary>
/// O quanto o cliente tem pressa. É informação para a equipe. A Alta só sugere a marca Urgente na atividade criada a
/// partir da solicitação.
/// </summary>
public enum UrgenciaDaSolicitacao
{
    Baixa = 1,
    Media = 2,
    Alta = 3,
}

/// <summary>Derivada dos campos da solicitação e nunca gravada.</summary>
public enum SituacaoDaSolicitacao
{
    Aguardando = 1,
    Cancelada = 2,
    EmAtividade = 3,
}
