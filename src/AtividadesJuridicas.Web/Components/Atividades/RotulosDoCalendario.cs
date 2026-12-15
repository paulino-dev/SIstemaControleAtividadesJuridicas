using AtividadesJuridicas.Application.Atividades;
using AtividadesJuridicas.Web.Components.Agenda;
using AtividadesJuridicas.Web.Infra;

namespace AtividadesJuridicas.Web.Components.Atividades;

/// <summary>Os textos em português do calendário de atividades.</summary>
public static class RotulosDoCalendario
{
    public const string TodasAsAreas = "Todas as áreas";
    public const string SemArea = "Sem área";
    public const string SemResponsavel = "Sem responsável";
    public const string MostrarEncerradas = "Mostrar encerradas e suspensas";
    public const string DicaDasEncerradas = "Concluídas, canceladas e suspensas";
    public const string Revisao = "Revisão";
    public const string SemAtividades = "Sem atividades";
    public const string NenhumaNoDia = "Nenhuma atividade com entrega neste dia";

    /// <summary>"1 atividade", "3 atividades".</summary>
    public static string TotalDeAtividades(int quantidade) => Contagem.De(quantidade, "atividade", "atividades");

    /// <summary>O nome acessível do "+N" do Mês: "Mais 2 atividades em quinta-feira, 10/12/2026".</summary>
    public static string RotuloDoMais(DateOnly dia, int outras) =>
        $"Mais {TotalDeAtividades(outras)} em {RotulosDeAgenda.Dia(dia)}";

    /// <summary>
    /// O texto escondido antes do título, para o leitor de tela: a situação, "atrasada" e "revisão", o que se aplicar,
    /// terminando em ", " ("Em andamento, atrasada, revisão, ").
    /// </summary>
    public static string ParaLeitor(AtividadeNoCalendario atividade)
    {
        var partes = new List<string>(3) { RotulosDeAtividade.Status(atividade.Status) };
        if (atividade.Atrasada) partes.Add("atrasada");
        if (atividade.SomenteRevisao) partes.Add("revisão");
        return string.Join(", ", partes) + ", ";
    }

    /// <summary>
    /// O resumo do filtro aplicado: "Pessoas: Minhas · Todas as áreas · Só em aberto". Sem <paramref name="pessoas"/>
    /// (a Produção), sem essa parte.
    /// </summary>
    public static string ResumoDoFiltro(string? pessoas, string area, bool incluirEncerradas)
    {
        var partes = new List<string>(3);
        if (pessoas is not null) partes.Add($"Pessoas: {pessoas}");
        partes.Add(area);
        partes.Add(incluirEncerradas ? "Com encerradas e suspensas" : "Só em aberto");
        return string.Join(" · ", partes);
    }

    /// <summary>A parte de área do resumo: "Todas as áreas", "Sem área" ou "Área: Trabalhista".</summary>
    public static string Area(string? nome, bool semArea) =>
        semArea ? SemArea : nome is null ? TodasAsAreas : $"Área: {nome}";

    /// <summary>O sufixo das classes de cor do cartão e do ponto: "atrasada" na atrasada; senão o da etiqueta.</summary>
    public static string SufixoDaSituacao(AtividadeNoCalendario atividade) =>
        atividade.Atrasada ? "atrasada" : RotulosDeAtividade.ClasseDaEtiqueta(atividade.Status);
}
