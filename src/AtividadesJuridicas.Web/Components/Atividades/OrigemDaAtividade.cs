using AtividadesJuridicas.Web.Components.Produtores;

namespace AtividadesJuridicas.Web.Components.Atividades;

/// <summary>
/// De onde a ficha da atividade foi aberta e como a tela de editar e os endereços antigos (responsáveis, devolver,
/// reabrir) devolvem essa origem à ficha: nos links que saem dela e no voltar de volta. Quatro origens: a tela do produtor
/// (<c>?de=produtores&amp;produtor=&amp;mes=</c>), o calendário de atividades (<c>?de=calendario&amp;visao=&amp;data=</c>),
/// as notificações (<c>?de=notificacoes</c>) e o Início (<c>?de=inicio</c>), estas duas sem outros parâmetros.
/// </summary>
public static class OrigemDaAtividade
{
    private const string Produtores = "produtores";
    private const string Calendario = "calendario";
    private const string Notificacoes = "notificacoes";
    private const string Inicio = "inicio";

    /// <summary>
    /// A query que carrega a origem: vazia sem origem conhecida.
    /// <list type="bullet">
    /// <item>Produtores: <c>?de=produtores</c> com <c>&amp;produtor={id}</c> só quando o produtor é um id válido, e com
    /// <c>&amp;mes=AAAA-MM</c> só quando, além disso, o mês está no formato.</item>
    /// <item>Calendário: <c>?de=calendario</c> com a visão e a data que o calendário aceitaria, cada uma só se valer.</item>
    /// <item>Notificações e Início: <c>?de=notificacoes</c> e <c>?de=inicio</c>, sem mais nada.</item>
    /// </list>
    /// Texto estranho é descartado, como a ficha faz.
    /// </summary>
    public static string Consulta(string? de, string? produtor, string? mes, string? visao = null, string? data = null)
    {
        if (string.Equals(de, Notificacoes, StringComparison.Ordinal)) return "?de=notificacoes";
        if (string.Equals(de, Inicio, StringComparison.Ordinal)) return "?de=inicio";
        if (DoCalendario(de))
        {
            var periodo = PeriodoDoCalendario.ConsultaDeOrigem(visao, data);
            return periodo.Length == 0 ? "?de=calendario" : "?de=calendario&" + periodo[1..];
        }

        if (!string.Equals(de, Produtores, StringComparison.Ordinal)) return string.Empty;
        if (!Guid.TryParse(produtor, out var id)) return "?de=produtores";

        return MesValido(mes) is { } m
            ? $"?de=produtores&produtor={id}&mes={RotulosDeProdutividade.Chave(m)}"
            : $"?de=produtores&produtor={id}";
    }

    /// <summary>O endereço da ficha da atividade, com a origem quando houver.</summary>
    public static string Ficha(Guid atividadeId, string? de, string? produtor, string? mes, string? visao = null, string? data = null) =>
        $"/atividades/{atividadeId}{Consulta(de, produtor, mes, visao, data)}";

    /// <summary>
    /// O voltar da ficha e o nome da tela de destino: a lista de atividades; as notificações ("Notificações"); o Início
    /// ("Início"); o calendário ("Calendário"), na visão e na
    /// data de onde se veio; a tela do produtor ("Produtor"), no mês de onde se veio; ou, sem produtor válido, a lista de
    /// produtores. O mês não é limitado aqui: a tela do produtor decide o que fazer com um mês futuro.
    /// </summary>
    public static (string Endereco, string Origem) Voltar(
        string? de, string? produtor, string? mes, string? visao = null, string? data = null)
    {
        if (string.Equals(de, Notificacoes, StringComparison.Ordinal)) return ("/notificacoes", "Notificações");
        if (string.Equals(de, Inicio, StringComparison.Ordinal)) return ("/", "Início");
        if (DoCalendario(de)) return (PeriodoDoCalendario.Rota + PeriodoDoCalendario.ConsultaDeOrigem(visao, data), "Calendário");
        if (!string.Equals(de, Produtores, StringComparison.Ordinal)) return ("/atividades", "Atividades");

        return Guid.TryParse(produtor, out var id)
            ? (RotulosDeProdutividade.EnderecoDoProdutor(id, MesValido(mes)), "Produtor")
            : ("/produtores", "Produtores");
    }

    /// <summary>A ficha foi aberta do calendário de atividades (<c>?de=calendario</c>).</summary>
    public static bool DoCalendario(string? de) => string.Equals(de, Calendario, StringComparison.Ordinal);

    private static DateOnly? MesValido(string? mes) =>
        RotulosDeProdutividade.TentarLerDoEndereco(mes, out var m) ? m : null;
}
