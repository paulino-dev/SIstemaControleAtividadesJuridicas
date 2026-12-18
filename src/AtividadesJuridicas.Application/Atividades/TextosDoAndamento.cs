namespace AtividadesJuridicas.Application.Atividades;

/// <summary>Como o cliente lê a situação de uma atividade sua, igual no portal e no relatório do cliente.</summary>
public static class TextosDoAndamento
{
    public static string Da(SituacaoDoAndamento situacao) => situacao switch
    {
        SituacaoDoAndamento.EmAndamento => "Em andamento",
        SituacaoDoAndamento.Concluida => "Concluída",
        SituacaoDoAndamento.Cancelada => "Cancelada",
        _ => throw new ArgumentOutOfRangeException(nameof(situacao), situacao, "Situação desconhecida."),
    };
}
