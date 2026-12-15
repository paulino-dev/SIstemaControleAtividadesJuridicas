using AtividadesJuridicas.Domain.Cadastros;

namespace AtividadesJuridicas.Application.Cadastros;

/// <summary>
/// Os nomes das situações e dos polos do processo, iguais na tela e nos relatórios (a convenção de
/// <see cref="Atividades.TextosDeSituacao"/>).
/// </summary>
public static class TextosDeProcesso
{
    public const string SemNumero = "Sem número";

    public static string Situacao(StatusProcesso status) => status switch
    {
        StatusProcesso.Ativo => "Ativo",
        StatusProcesso.Suspenso => "Suspenso",
        StatusProcesso.Arquivado => "Arquivado",
        StatusProcesso.Encerrado => "Encerrado",
        _ => status.ToString(),
    };

    /// <summary>O nome do chip de filtro: "Ativos", "Suspensos".</summary>
    public static string SituacaoNoPlural(StatusProcesso status) => $"{Situacao(status)}s";

    public static string Polo(PoloProcessual polo) => polo switch
    {
        PoloProcessual.Ativo => "Ativo",
        PoloProcessual.Passivo => "Passivo",
        PoloProcessual.Terceiro => "Terceiro",
        _ => polo.ToString(),
    };

    public static string Numero(string? numeroCnj) => string.IsNullOrWhiteSpace(numeroCnj) ? SemNumero : numeroCnj;
}
