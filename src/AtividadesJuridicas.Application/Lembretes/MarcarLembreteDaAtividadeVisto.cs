using AtividadesJuridicas.Application.Comum;
using AtividadesJuridicas.Application.Identidade;
using AtividadesJuridicas.Domain.Comum;

namespace AtividadesJuridicas.Application.Lembretes;

/// <summary>
/// A ficha da atividade foi aberta: marca o lembrete de hoje do ator para ela, se houver; senão não faz nada. Não
/// revela nada: a resposta é a mesma com ou sem lembrete, e com atividade que o ator não pode ver.
/// </summary>
public sealed record MarcarLembreteDaAtividadeVisto(Guid AtividadeId) : IRequisicao<Resultado>;

public sealed class MarcarLembreteDaAtividadeVistoManipulador(
    IContextoDeAcesso contexto, ILembretesDePrazo lembretes, ICalendarioDoEscritorio calendario, DiasUteis diasUteis,
    IRelogio relogio)
    : IManipulador<MarcarLembreteDaAtividadeVisto, Resultado>
{
    public async Task<Resultado> ManipularAsync(MarcarLembreteDaAtividadeVisto requisicao, CancellationToken ct)
    {
        if (await contexto.ObterAsync(ct) is not { EhInterno: true } ator)
            return Resultado.Falha(TipoErro.AcessoNegado, "Acesso negado.");

        var hoje = calendario.Hoje;
        var atuais = await lembretes.ListarAsync(ator.Id, hoje, diasUteis.ProximoDiaUtil(hoje), ct);
        var daAtividade = atuais.Where(l => l.AtividadeId == requisicao.AtividadeId).ToList();

        if (daAtividade.Count > 0) await lembretes.MarcarVistosAsync(ator.Id, hoje, daAtividade, relogio.AgoraUtc, ct);
        return Resultado.Ok();
    }
}
