using System.Globalization;
using AtividadesJuridicas.Domain.Atividades;

namespace AtividadesJuridicas.Application.Lembretes;

/// <summary>
/// Um lembrete de prazo de hoje para uma pessoa. <paramref name="OrdemDaSituacao"/>: a ordem da última mudança de
/// situação da atividade, parte da chave do "visto". <paramref name="DiasDeAtraso"/>: dias corridos depois do prazo
/// (zero quando não venceu). <paramref name="Novo"/>: a pessoa ainda não o viu hoje, com este prazo e esta situação.
/// </summary>
public sealed record LembreteDoDia(
    Guid AtividadeId, string Titulo, string? ClienteNome, DateOnly DataEntrega, int OrdemDaSituacao,
    TipoDeLembrete Tipo, int DiasDeAtraso, RazaoDoLembrete Razao, bool Novo);

/// <summary>Os lembretes de uma pessoa em <paramref name="Dia"/> (o "hoje" do escritório usado na consulta).</summary>
public sealed record LembretesDoDia(DateOnly Dia, int Total, int Novos, IReadOnlyList<LembreteDoDia> Itens)
{
    /// <summary>O título em pt-BR, sem diferenciar maiúsculas nem acentos.</summary>
    private static readonly StringComparer PorTitulo = StringComparer.Create(
        CultureInfo.GetCultureInfo("pt-BR"), CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace);

    /// <summary>
    /// Vencidas (da mais atrasada para a menos), depois as de hoje, depois as de véspera (pela data de entrega);
    /// dentro de cada grupo, pelo título.
    /// </summary>
    public static IReadOnlyList<LembreteDoDia> Ordenar(IEnumerable<LembreteDoDia> lembretes) =>
    [
        .. lembretes
            .OrderBy(l => l.Tipo)
            .ThenBy(l => l.DataEntrega)
            .ThenBy(l => l.Titulo, PorTitulo)
            .ThenBy(l => l.AtividadeId),
    ];
}

/// <summary>
/// A consulta dos lembretes de prazo. Recebe <c>hoje</c> e <c>limite</c> (o próximo dia útil) já calculados e devolve
/// os lembretes da pessoa sem ordem: atividades vivas, em aberto, com data de entrega até o limite, em que ela tem algo
/// a fazer (ou que ninguém ativo pode fazer, quando ela é da Diretoria). A lista e a contagem saem da mesma consulta.
/// </summary>
public interface ILembretesDePrazo
{
    Task<IReadOnlyList<LembreteDoDia>> ListarAsync(Guid usuarioId, DateOnly hoje, DateOnly limite, CancellationToken ct);

    Task<int> ContarNovosAsync(Guid usuarioId, DateOnly hoje, DateOnly limite, CancellationToken ct);

    /// <summary>
    /// Grava como vistos hoje os <paramref name="lembretes"/> (com a data de entrega e a ordem da situação de cada um),
    /// sem erro se já estavam; e apaga os vistos da pessoa de dias anteriores. É estado de leitura: não é auditado.
    /// </summary>
    Task MarcarVistosAsync(
        Guid usuarioId, DateOnly hoje, IReadOnlyList<LembreteDoDia> lembretes, DateTime agoraUtc, CancellationToken ct);
}
