using System.Globalization;
using AtividadesJuridicas.Domain.Atividades;

namespace AtividadesJuridicas.Web.Components.Atividades;

/// <summary>Os textos em português que a tela mostra para os valores do domínio.</summary>
public static class RotulosDeAtividade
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

    /// <summary>O nome do chip de filtro: "Em andamento", "Para correção".</summary>
    public static string SituacaoNoPlural(StatusAtividade status) => status switch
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

    /// <summary>O modificador da etiqueta do design system (<c>aj-etiqueta--…</c>) para a situação.</summary>
    public static string ClasseDaEtiqueta(StatusAtividade status) => status switch
    {
        StatusAtividade.Criada => "criada",
        StatusAtividade.EmAndamento => "andamento",
        StatusAtividade.Feita => "feita",
        StatusAtividade.ParaCorrecao => "correcao",
        StatusAtividade.Corrigida => "corrigida",
        StatusAtividade.Concluida => "concluida",
        StatusAtividade.Reaberta => "reaberta",
        StatusAtividade.Suspensa => "suspensa",
        StatusAtividade.Cancelada => "cancelada",
        _ => "criada",
    };

    public static string Data(DateOnly? data) =>
        data is { } d ? d.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture) : "—";
}
