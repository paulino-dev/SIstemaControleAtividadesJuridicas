using AtividadesJuridicas.Application.Comum;
using AtividadesJuridicas.Application.Identidade;
using AtividadesJuridicas.Domain.Comum;

namespace AtividadesJuridicas.Application.Lembretes;

/// <summary>
/// Quantos lembretes de hoje o ator ainda não viu: o contador do menu. A mesma consulta da lista, só contada. Só para a
/// equipe; não registra acesso.
/// </summary>
public sealed record ContarMeusLembretesNovos : IRequisicao<Resultado<int>>;

public sealed class ContarMeusLembretesNovosManipulador(
    IContextoDeAcesso contexto, ILembretesDePrazo lembretes, ICalendarioDoEscritorio calendario, DiasUteis diasUteis)
    : IManipulador<ContarMeusLembretesNovos, Resultado<int>>
{
    public async Task<Resultado<int>> ManipularAsync(ContarMeusLembretesNovos requisicao, CancellationToken ct)
    {
        if (await contexto.ObterAsync(ct) is not { EhInterno: true } ator)
            return Resultado<int>.Falha(TipoErro.AcessoNegado, "Acesso negado.");

        var hoje = calendario.Hoje;
        return Resultado<int>.Ok(await lembretes.ContarNovosAsync(ator.Id, hoje, diasUteis.ProximoDiaUtil(hoje), ct));
    }
}
