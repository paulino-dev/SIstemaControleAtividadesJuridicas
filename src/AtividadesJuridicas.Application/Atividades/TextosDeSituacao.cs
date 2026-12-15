using AtividadesJuridicas.Domain.Atividades;

namespace AtividadesJuridicas.Application.Atividades;

/// <summary>
/// Os nomes das situações da atividade, iguais na tela e nos relatórios.
/// Convenção: o texto que a tela e um relatório mostram igual mora na Application, numa classe <c>Textos…</c> da pasta
/// do módulo; as classes <c>Rotulos…</c> da Web delegam a ela e guardam só o que é visual (classe CSS, ícone).
/// </summary>
public static class TextosDeSituacao
{
    public static string Status(StatusAtividade status) => status switch
    {
        StatusAtividade.Criada => "Criada",
        StatusAtividade.EmAndamento => "Em andamento",
        StatusAtividade.Feita => "Feita",
        StatusAtividade.ParaCorrecao => "Para correção",
        StatusAtividade.Corrigida => "Corrigida",
        StatusAtividade.Concluida => "Concluída",
        StatusAtividade.Reaberta => "Reaberta",
        StatusAtividade.Suspensa => "Suspensa",
        StatusAtividade.Cancelada => "Cancelada",
        _ => status.ToString(),
    };

    /// <summary>O nome no plural, como no chip de filtro: "Em andamento", "Para correção".</summary>
    public static string StatusNoPlural(StatusAtividade status) => status switch
    {
        StatusAtividade.Criada => "Criadas",
        StatusAtividade.EmAndamento => "Em andamento",
        StatusAtividade.Feita => "Feitas",
        StatusAtividade.ParaCorrecao => "Para correção",
        StatusAtividade.Corrigida => "Corrigidas",
        StatusAtividade.Concluida => "Concluídas",
        StatusAtividade.Reaberta => "Reabertas",
        StatusAtividade.Suspensa => "Suspensas",
        StatusAtividade.Cancelada => "Canceladas",
        _ => status.ToString(),
    };
}
