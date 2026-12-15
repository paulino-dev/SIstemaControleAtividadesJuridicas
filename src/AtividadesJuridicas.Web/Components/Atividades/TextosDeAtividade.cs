using System.Globalization;
using AtividadesJuridicas.Application.Atividades;
using AtividadesJuridicas.Domain.Atividades;
using AtividadesJuridicas.Web.Infra;

namespace AtividadesJuridicas.Web.Components.Atividades;

/// <summary>As frases das telas de atividade montadas a partir dos dados: a entrega, a mudança de situação, a data curta e as contagens.</summary>
public static class TextosDeAtividade
{
    /// <summary>
    /// A linha de situação da ficha: "Entrega em 09/10/2026 · Trabalhista" (curta, no mobile: "Entrega 09/10/2026 ·
    /// Trabalhista"). Sem área, sem a parte da área; sem data, "Sem data de entrega".
    /// </summary>
    public static string Entrega(DateOnly? data, string? area, bool curta)
    {
        var entrega = data is { } dia
            ? $"{(curta ? "Entrega" : "Entrega em")} {dia.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture)}"
            : "Sem data de entrega";
        return string.IsNullOrWhiteSpace(area) ? entrega : $"{entrega} · {area}";
    }

    /// <summary>O registro do histórico: "Criada" no primeiro, "Criada → Em andamento" nos outros.</summary>
    public static string Mudanca(StatusAtividade? anterior, StatusAtividade nova) =>
        anterior is { } de
            ? $"{RotulosDeAtividade.Status(de)} → {RotulosDeAtividade.Status(nova)}"
            : RotulosDeAtividade.Status(nova);

    /// <summary>Dia, mês e hora no horário do escritório, sem o ano: "07/10 16:42" (tablet e mobile).</summary>
    public static string DataCurta(FusoDoEscritorio fuso, DateTime utc) =>
        fuso.ParaLocal(utc).ToString("dd/MM HH:mm", CultureInfo.InvariantCulture);

    // Dentro desta classe, "Contagem" é o método abaixo: a classe de Infra vai pelo nome completo.

    /// <summary>O subtítulo da lista: "1 atividade", "8 atividades".</summary>
    public static string Contagem(int n) => global::AtividadesJuridicas.Web.Infra.Contagem.De(n, "atividade", "atividades");

    /// <summary>A parte de alerta do subtítulo: "1 atrasada", "2 atrasadas"; nula quando não há nenhuma.</summary>
    public static string? Atrasadas(int m) =>
        m > 0 ? global::AtividadesJuridicas.Web.Infra.Contagem.De(m, "atrasada", "atrasadas") : null;

    /// <summary>O rótulo do prazo no seletor e na linha de filtros: "Vence hoje", "Atrasadas".</summary>
    public static string Prazo(PrazoDoFiltro prazo) => prazo == PrazoDoFiltro.Hoje ? "Vence hoje" : "Atrasadas";

    /// <summary>
    /// A linha de filtros aplicados, acima da lista: o total filtrado e o que vale, na ordem dos campos. "12 atividades ·
    /// Em aberto · Só urgentes · Só as minhas", "3 atividades · Prazo: Atrasadas · Responsável: Jonas Silva", "1
    /// atividade · Busca: “contrato”". O nome de quem não está mais na lista de usuários fica "—".
    /// </summary>
    public static string FiltrosAplicados(int total, FiltroDaLista filtro, Func<Guid, string?> nomeDoUsuario)
    {
        var partes = new List<string> { Contagem(total) };
        if (filtro.Situacao != FiltroDeSituacao.Todas) partes.Add(filtro.Situacao.Rotulo);
        if (filtro.Prazo is { } prazo) partes.Add($"Prazo: {Prazo(prazo)}");
        if (filtro.SomenteUrgentes) partes.Add("Só urgentes");
        if (filtro.SomenteMinhas) partes.Add("Só as minhas");
        if (filtro.ResponsavelId is { } responsavel) partes.Add($"Responsável: {nomeDoUsuario(responsavel) ?? "—"}");
        if (filtro.RevisorId is { } revisor) partes.Add($"Revisor: {nomeDoUsuario(revisor) ?? "—"}");
        if (!string.IsNullOrWhiteSpace(filtro.Busca)) partes.Add($"Busca: “{filtro.Busca.Trim()}”");
        return string.Join(" · ", partes);
    }
}
