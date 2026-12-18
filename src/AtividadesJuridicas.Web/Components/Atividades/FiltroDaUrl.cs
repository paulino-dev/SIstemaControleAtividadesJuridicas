using AtividadesJuridicas.Application.Atividades;

namespace AtividadesJuridicas.Web.Components.Atividades;

/// <summary>
/// O endereço da lista de atividades e o filtro que ele aplica, nos dois sentidos, num lugar só:
/// <c>/atividades?situacao=…&amp;prazo=…&amp;urgentes=sim&amp;minhas=sim</c>. A situação usa o mapeamento de
/// <see cref="FiltroDeSituacao"/>. Valor desconhecido de qualquer parâmetro é tratado como ausente. A tela inicial monta
/// os links dos quadros por aqui, a partir do mapa dos quadros.
/// </summary>
public static class FiltroDaUrl
{
    public const string Rota = "/atividades";
    private const string Sim = "sim";

    /// <summary>O endereço que abre a lista com o filtro da consulta (a busca, as pessoas e a página não entram).</summary>
    public static string Endereco(ListarAtividades consulta)
    {
        var partes = new List<string>(4);
        if (new FiltroDeSituacao(consulta.Status, consulta.Grupo).ValorDaUrl is { } situacao) partes.Add($"situacao={situacao}");
        if (ValorDoPrazo(consulta.Prazo) is { } prazo) partes.Add($"prazo={prazo}");
        if (consulta.SomenteUrgentes) partes.Add($"urgentes={Sim}");
        if (consulta.SomenteMinhas) partes.Add($"minhas={Sim}");
        return partes.Count == 0 ? Rota : $"{Rota}?{string.Join('&', partes)}";
    }

    /// <summary>O filtro que os parâmetros do endereço aplicam; o resto do filtro fica vazio.</summary>
    public static FiltroDaLista Ler(string? situacao, string? prazo, string? urgentes, string? minhas) =>
        FiltroDaLista.Nenhum with
        {
            Situacao = FiltroDeSituacao.DaUrl(situacao),
            Prazo = PrazoDe(prazo),
            SomenteUrgentes = urgentes == Sim,
            SomenteMinhas = minhas == Sim,
        };

    /// <summary>
    /// A forma normalizada dos quatro parâmetros: dois endereços com a mesma chave aplicam o mesmo filtro (valores
    /// desconhecidos não contam). Vazia quando nenhum parâmetro vale.
    /// </summary>
    public static string Chave(string? situacao, string? prazo, string? urgentes, string? minhas)
    {
        var endereco = Endereco(Ler(situacao, prazo, urgentes, minhas).Consulta(1));
        var consulta = endereco.IndexOf('?');
        return consulta < 0 ? "" : endereco[(consulta + 1)..];
    }

    private static string? ValorDoPrazo(PrazoDoFiltro? prazo) => prazo switch
    {
        PrazoDoFiltro.Hoje => "hoje",
        PrazoDoFiltro.Atrasadas => "atrasadas",
        _ => null,
    };

    private static PrazoDoFiltro? PrazoDe(string? valor) => valor switch
    {
        "hoje" => PrazoDoFiltro.Hoje,
        "atrasadas" => PrazoDoFiltro.Atrasadas,
        _ => null,
    };

    /// <summary>O valor do seletor "Prazo" ("" para Todos), o mesmo do endereço.</summary>
    public static string ValorDoSeletor(PrazoDoFiltro? prazo) => ValorDoPrazo(prazo) ?? "";

    /// <summary>O prazo do valor do seletor; vazio ou desconhecido é Todos.</summary>
    public static PrazoDoFiltro? PrazoDoSeletor(string? valor) => PrazoDe(valor);
}
