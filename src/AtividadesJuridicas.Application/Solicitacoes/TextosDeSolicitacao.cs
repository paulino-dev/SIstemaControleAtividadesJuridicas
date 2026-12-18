using AtividadesJuridicas.Domain.Solicitacoes;

namespace AtividadesJuridicas.Application.Solicitacoes;

/// <summary>
/// Os nomes da urgência e das situações de uma solicitação, iguais na tela e nos relatórios (a convenção de
/// <see cref="Atividades.TextosDeSituacao"/>).
/// </summary>
public static class TextosDeSolicitacao
{
    public static string Urgencia(UrgenciaDaSolicitacao urgencia) => urgencia switch
    {
        UrgenciaDaSolicitacao.Baixa => "Baixa",
        UrgenciaDaSolicitacao.Media => "Média",
        UrgenciaDaSolicitacao.Alta => "Alta",
        _ => urgencia.ToString(),
    };

    /// <summary>A situação como o cliente a lê no portal.</summary>
    public static string ParaOCliente(SituacaoParaOCliente situacao) => situacao switch
    {
        SituacaoParaOCliente.AguardandoAnalise => "Aguardando análise",
        SituacaoParaOCliente.Cancelada => "Cancelada",
        SituacaoParaOCliente.EmAndamento => "Em andamento",
        SituacaoParaOCliente.Concluida => "Concluída",
        _ => situacao.ToString(),
    };

    /// <summary>A situação do domínio, como a Diretoria a lê.</summary>
    public static string ParaADiretoria(SituacaoDaSolicitacao situacao) => situacao switch
    {
        SituacaoDaSolicitacao.Aguardando => "Aguardando",
        SituacaoDaSolicitacao.Cancelada => "Cancelada",
        SituacaoDaSolicitacao.EmAtividade => "Distribuída",
        _ => situacao.ToString(),
    };
}
