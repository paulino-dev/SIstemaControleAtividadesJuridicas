using AtividadesJuridicas.Application.Comum;
using AtividadesJuridicas.Application.Identidade;
using AtividadesJuridicas.Application.Solicitacoes;
using AtividadesJuridicas.Domain.Atividades;

namespace AtividadesJuridicas.Application.Atividades;

/// <summary>Os quadros de atividades da tela inicial, na ordem em que aparecem.</summary>
public enum QuadroDeAtividades
{
    EmAberto = 1,
    EmAbertoUrgentes = 2,
    PrazoHoje = 3,
    Atrasadas = 4,
    PendentesDeConclusao = 5,
}

/// <summary>
/// O mapa único quadro → filtro da lista. A contagem dos quadros e os links da tela inicial partem daqui: o número de
/// um quadro é sempre o total da lista que o seu link abre.
/// </summary>
public static class MapaDosQuadros
{
    public static IReadOnlyList<QuadroDeAtividades> Todos { get; } =
    [
        QuadroDeAtividades.EmAberto, QuadroDeAtividades.EmAbertoUrgentes, QuadroDeAtividades.PrazoHoje,
        QuadroDeAtividades.Atrasadas, QuadroDeAtividades.PendentesDeConclusao,
    ];

    public static ListarAtividades Consulta(QuadroDeAtividades quadro, bool somenteMinhas) => quadro switch
    {
        QuadroDeAtividades.EmAberto => new(Grupo: GrupoDeSituacao.EmAberto, SomenteMinhas: somenteMinhas),
        QuadroDeAtividades.EmAbertoUrgentes =>
            new(Grupo: GrupoDeSituacao.EmAberto, SomenteUrgentes: true, SomenteMinhas: somenteMinhas),
        QuadroDeAtividades.PrazoHoje => new(Prazo: PrazoDoFiltro.Hoje, SomenteMinhas: somenteMinhas),
        QuadroDeAtividades.Atrasadas => new(Prazo: PrazoDoFiltro.Atrasadas, SomenteMinhas: somenteMinhas),
        QuadroDeAtividades.PendentesDeConclusao => new(Grupo: GrupoDeSituacao.NaoEncerradas, SomenteMinhas: somenteMinhas),
        _ => throw new ArgumentOutOfRangeException(nameof(quadro), quadro, "Quadro desconhecido."),
    };
}

/// <summary>
/// Os números da tela inicial. <paramref name="SomenteMinhas"/>: para a Diretoria, o "Minhas" (as em que ela é
/// responsável ou revisora, mais as sem nenhum responsável); para a Produção não muda nada. Não registra acesso: são
/// só contagens, e cada clique no quadro abre a lista, que registra.
/// </summary>
public sealed record ObterQuadrosDoInicio(bool SomenteMinhas = false) : IRequisicao<Resultado<QuadrosDoInicio>>;

/// <summary><paramref name="SolicitacoesPendentes"/>: as solicitações aguardando distribuição; nulo para a Produção.</summary>
public sealed record QuadrosDoInicio(
    int? SolicitacoesPendentes, int EmAberto, int EmAbertoUrgentes, int PrazoHoje, int Atrasadas, int PendentesDeConclusao);

public sealed class ObterQuadrosDoInicioManipulador(
    IContextoDeAcesso contexto, IAtividadeRepositorio atividades, ISolicitacaoRepositorio solicitacoes,
    ICalendarioDoEscritorio calendario)
    : IManipulador<ObterQuadrosDoInicio, Resultado<QuadrosDoInicio>>
{
    public async Task<Resultado<QuadrosDoInicio>> ManipularAsync(ObterQuadrosDoInicio requisicao, CancellationToken ct)
    {
        if (await contexto.ObterAsync(ct) is not { EhInterno: true } ator)
            return Resultado<QuadrosDoInicio>.Falha(TipoErro.AcessoNegado, "Acesso negado.");

        // Um "hoje" para todos os quadros, como a lista faz com a página e os contadores.
        var hoje = calendario.Hoje;
        var filtros = MapaDosQuadros.Todos
            .Select(quadro => AcessoAAtividade.Filtro(ator, MapaDosQuadros.Consulta(quadro, requisicao.SomenteMinhas), hoje))
            .ToList();
        var numeros = await atividades.ContarPorFiltrosAsync(filtros, ct);
        var porQuadro = MapaDosQuadros.Todos.Zip(numeros).ToDictionary(par => par.First, par => par.Second);

        int? solicitacoesPendentes = ator.EhDiretoria ? await solicitacoes.ContarAguardandoAsync(ct) : null;

        return Resultado<QuadrosDoInicio>.Ok(new QuadrosDoInicio(
            solicitacoesPendentes, porQuadro[QuadroDeAtividades.EmAberto], porQuadro[QuadroDeAtividades.EmAbertoUrgentes],
            porQuadro[QuadroDeAtividades.PrazoHoje], porQuadro[QuadroDeAtividades.Atrasadas],
            porQuadro[QuadroDeAtividades.PendentesDeConclusao]));
    }
}
