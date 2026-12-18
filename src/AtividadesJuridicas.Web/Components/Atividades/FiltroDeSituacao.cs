using AtividadesJuridicas.Domain.Atividades;

namespace AtividadesJuridicas.Web.Components.Atividades;

/// <summary>
/// A situação escolhida na lista de atividades: todas, um grupo ("Em aberto" ou "Pendentes de conclusão") ou uma situação. Na consulta vira
/// <c>Status</c> ou <c>Grupo</c> de <c>ListarAtividades</c>, nunca os dois. O valor do endereço (<c>?situacao=</c>) e
/// o do seletor são o mesmo texto, mapeado só aqui, nos dois sentidos; outras telas montam os links por
/// <see cref="ValorDaUrl"/>.
/// </summary>
public readonly record struct FiltroDeSituacao(StatusAtividade? Status, GrupoDeSituacao? Grupo)
{
    public static FiltroDeSituacao Todas => default;

    public static FiltroDeSituacao Aberto => new(null, GrupoDeSituacao.EmAberto);

    /// <summary>"Pendentes de conclusão": as não encerradas, isto é, as em aberto e as suspensas.</summary>
    public static FiltroDeSituacao Pendentes => new(null, GrupoDeSituacao.NaoEncerradas);

    public static FiltroDeSituacao De(StatusAtividade status) => new(status, null);

    private static readonly (FiltroDeSituacao Filtro, string Valor)[] Valores =
    [
        (Aberto, "em-aberto"),
        (Pendentes, "pendentes-de-conclusao"),
        (De(StatusAtividade.Criada), "criada"),
        (De(StatusAtividade.EmAndamento), "em-andamento"),
        (De(StatusAtividade.Suspensa), "suspensa"),
        (De(StatusAtividade.Cancelada), "cancelada"),
        (De(StatusAtividade.Reaberta), "reaberta"),
        (De(StatusAtividade.ParaCorrecao), "para-correcao"),
        (De(StatusAtividade.Corrigida), "corrigida"),
        (De(StatusAtividade.Feita), "feita"),
        (De(StatusAtividade.Concluida), "concluida"),
    ];

    /// <summary>As opções do seletor, na ordem da tela: Todas, Em aberto, Pendentes de conclusão e as situações.</summary>
    public static IReadOnlyList<FiltroDeSituacao> OrdemDoSeletor { get; } = [Todas, .. Valores.Select(v => v.Filtro)];

    /// <summary>O valor de <c>?situacao=</c> e do seletor; nulo para Todas.</summary>
    public string? ValorDaUrl
    {
        get
        {
            var filtro = this;
            return Valores.FirstOrDefault(v => v.Filtro == filtro).Valor;
        }
    }

    /// <summary>O filtro do valor do endereço; valor desconhecido, vazio ou nulo é Todas.</summary>
    public static FiltroDeSituacao DaUrl(string? valor) =>
        Valores.FirstOrDefault(v => string.Equals(v.Valor, valor, StringComparison.Ordinal)).Filtro;

    public string Rotulo =>
        Status is { } status ? RotulosDeAtividade.Status(status)
        : Grupo == GrupoDeSituacao.EmAberto ? "Em aberto"
        : Grupo == GrupoDeSituacao.NaoEncerradas ? "Pendentes de conclusão (inclui as suspensas)"
        : "Todas";
}
