using AtividadesJuridicas.Application.Comum;
using AtividadesJuridicas.Application.Identidade;
using AtividadesJuridicas.Domain.Comum;

namespace AtividadesJuridicas.Application.Lembretes;

/// <summary>
/// Os lembretes de prazo de hoje do ator, em ordem. Só para a equipe. Não registra acesso: mostra só atividades que o
/// ator já pode ver, e abrir a ficha continua auditado.
/// </summary>
public sealed record ListarMeusLembretes : IRequisicao<Resultado<LembretesDoDia>>;

public sealed class ListarMeusLembretesManipulador(
    IContextoDeAcesso contexto, ILembretesDePrazo lembretes, ICalendarioDoEscritorio calendario, DiasUteis diasUteis)
    : IManipulador<ListarMeusLembretes, Resultado<LembretesDoDia>>
{
    public async Task<Resultado<LembretesDoDia>> ManipularAsync(ListarMeusLembretes requisicao, CancellationToken ct)
    {
        if (await contexto.ObterAsync(ct) is not { EhInterno: true } ator)
            return Resultado<LembretesDoDia>.Falha(TipoErro.AcessoNegado, "Acesso negado.");

        var hoje = calendario.Hoje;
        var itens = LembretesDoDia.Ordenar(
            await lembretes.ListarAsync(ator.Id, hoje, diasUteis.ProximoDiaUtil(hoje), ct));

        return Resultado<LembretesDoDia>.Ok(new LembretesDoDia(hoje, itens.Count, itens.Count(l => l.Novo), itens));
    }
}
