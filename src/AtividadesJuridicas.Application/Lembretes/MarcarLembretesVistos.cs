using AtividadesJuridicas.Application.Comum;
using AtividadesJuridicas.Application.Identidade;
using AtividadesJuridicas.Domain.Comum;

namespace AtividadesJuridicas.Application.Lembretes;

/// <summary>Um lembrete como a tela o mostrou: a atividade e a data de entrega daquele momento.</summary>
public sealed record LembreteMostrado(Guid AtividadeId, DateOnly DataEntrega);

/// <summary>
/// "Marcar todos como vistos": marca os lembretes que a tela mostrou. <paramref name="Dia"/>: o dia da lista mostrada;
/// se não é mais hoje, nada é marcado. Cada par só é marcado se confere com um lembrete atual do ator (mesma atividade,
/// mesma data de entrega), com a ordem da situação lida agora; o resto é ignorado, sem erro.
/// </summary>
public sealed record MarcarLembretesVistos(DateOnly Dia, IReadOnlyList<LembreteMostrado> Lembretes) : IRequisicao<Resultado>;

public sealed class MarcarLembretesVistosManipulador(
    IContextoDeAcesso contexto, ILembretesDePrazo lembretes, ICalendarioDoEscritorio calendario, DiasUteis diasUteis,
    IRelogio relogio)
    : IManipulador<MarcarLembretesVistos, Resultado>
{
    public async Task<Resultado> ManipularAsync(MarcarLembretesVistos requisicao, CancellationToken ct)
    {
        if (await contexto.ObterAsync(ct) is not { EhInterno: true } ator)
            return Resultado.Falha(TipoErro.AcessoNegado, "Acesso negado.");

        var hoje = calendario.Hoje;
        if (requisicao.Dia != hoje || requisicao.Lembretes.Count == 0) return Resultado.Ok();

        var mostrados = requisicao.Lembretes.ToHashSet();
        var atuais = await lembretes.ListarAsync(ator.Id, hoje, diasUteis.ProximoDiaUtil(hoje), ct);
        var conferem = atuais.Where(l => mostrados.Contains(new LembreteMostrado(l.AtividadeId, l.DataEntrega))).ToList();

        if (conferem.Count > 0) await lembretes.MarcarVistosAsync(ator.Id, hoje, conferem, relogio.AgoraUtc, ct);
        return Resultado.Ok();
    }
}
