using AtividadesJuridicas.Web.Components.Produtores;

namespace AtividadesJuridicas.Web.Components.Atividades;

/// <summary>
/// De onde a ficha da atividade foi aberta (<c>?de=produtores&amp;produtor=&amp;mes=</c>, pela tela do produtor) e
/// como as telas de ação (editar, responsáveis, devolver, reabrir) devolvem essa origem à ficha: nos links que saem
/// dela e no voltar de volta.
/// </summary>
public static class OrigemDaAtividade
{
    /// <summary>
    /// A query que carrega a origem: vazia fora de Produtores; <c>?de=produtores</c> com <c>&amp;produtor={id}</c> só
    /// quando o produtor é um id válido, e com <c>&amp;mes=AAAA-MM</c> só quando, além disso, o mês está no formato.
    /// Texto estranho é descartado, como a ficha faz.
    /// </summary>
    public static string Consulta(string? de, string? produtor, string? mes)
    {
        if (!string.Equals(de, "produtores", StringComparison.Ordinal)) return string.Empty;
        if (!Guid.TryParse(produtor, out var id)) return "?de=produtores";

        return MesValido(mes) is { } m
            ? $"?de=produtores&produtor={id}&mes={RotulosDeProdutividade.Chave(m)}"
            : $"?de=produtores&produtor={id}";
    }

    /// <summary>O endereço da ficha da atividade, com a origem de Produtores quando houver.</summary>
    public static string Ficha(Guid atividadeId, string? de, string? produtor, string? mes) =>
        $"/atividades/{atividadeId}{Consulta(de, produtor, mes)}";

    /// <summary>
    /// O voltar da ficha e o nome da tela de destino: a lista de atividades; a tela do produtor ("Produtor"), no mês de
    /// onde se veio; ou, sem produtor válido, a lista de produtores. O mês não é limitado aqui: a tela do produtor
    /// decide o que fazer com um mês futuro.
    /// </summary>
    public static (string Endereco, string Origem) Voltar(string? de, string? produtor, string? mes)
    {
        if (!string.Equals(de, "produtores", StringComparison.Ordinal)) return ("/atividades", "Atividades");

        return Guid.TryParse(produtor, out var id)
            ? (RotulosDeProdutividade.EnderecoDoProdutor(id, MesValido(mes)), "Produtor")
            : ("/produtores", "Produtores");
    }

    private static DateOnly? MesValido(string? mes) =>
        mes is { Length: 7 } && RotulosDeProdutividade.TentarLer(mes, out var m) ? m : null;
}
