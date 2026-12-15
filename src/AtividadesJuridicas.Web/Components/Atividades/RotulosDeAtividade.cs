using System.Globalization;
using AtividadesJuridicas.Application.Atividades;
using AtividadesJuridicas.Domain.Atividades;

namespace AtividadesJuridicas.Web.Components.Atividades;

/// <summary>
/// Os textos em português que a tela mostra para os valores do domínio. Os nomes das situações vêm da Application
/// (<see cref="TextosDeSituacao"/>), iguais aos dos relatórios; aqui fica o que é só da tela.
/// </summary>
public static class RotulosDeAtividade
{
    public static string Status(StatusAtividade status) => TextosDeSituacao.Status(status);

    /// <summary>O nome do chip de filtro: "Em andamento", "Para correção".</summary>
    public static string SituacaoNoPlural(StatusAtividade status) => TextosDeSituacao.StatusNoPlural(status);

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
