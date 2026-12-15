using AtividadesJuridicas.Application.Comum;
using AtividadesJuridicas.Application.Identidade;
using AtividadesJuridicas.Domain.Agenda;

namespace AtividadesJuridicas.Application.Agenda;

/// <summary>
/// As audiências e reuniões que ainda vão começar nesta semana (de agora até o fim do domingo, no fuso do escritório) e
/// a próxima audiência, para a tela inicial. Não é consulta auditada: mostra, sem pedido do usuário, contagens e o
/// resumo de um evento que ele já pode listar pela Agenda, e o que ele abre a partir daí continua registrado.
/// </summary>
public sealed record ObterResumoDaSemana : IRequisicao<Resultado<ResumoDaSemana>>;

public sealed class ObterResumoDaSemanaManipulador(
    IContextoDeAcesso contexto, IEventoRepositorio eventos, ICalendarioDoEscritorio calendario, IRelogio relogio)
    : IManipulador<ObterResumoDaSemana, Resultado<ResumoDaSemana>>
{
    public async Task<Resultado<ResumoDaSemana>> ManipularAsync(ObterResumoDaSemana requisicao, CancellationToken ct)
    {
        if (await contexto.ObterAsync(ct) is not { } ator)
            return Resultado<ResumoDaSemana>.Falha(TipoErro.AcessoNegado, "Acesso negado.");

        // Um instante só para o dia e para a conta: ler o relógio duas vezes pode cair dos dois lados da meia-noite.
        var agora = relogio.AgoraUtc;
        var hoje = DateOnly.FromDateTime(calendario.ParaLocal(agora));
        var segunda = AgendaOpcoes.SegundaDe(hoje);
        var fim = calendario.InicioDoDiaEmUtc(segunda.AddDays(7));

        // O mesmo alcance da Agenda: a Diretoria vê todos; os demais, os eventos que criaram ou em que participam.
        var visivelPara = ator.EhDiretoria ? (Guid?)null : ator.Id;

        var porTipo = agora < fim
            ? await eventos.ContarPorTipoAsync(agora, fim, visivelPara, ct)
            : new Dictionary<TipoEvento, int>();
        var proxima = await eventos.ProximoAsync(TipoEvento.Audiencia, agora, visivelPara, ct);

        return Resultado<ResumoDaSemana>.Ok(new ResumoDaSemana(
            segunda, hoje, porTipo.GetValueOrDefault(TipoEvento.Audiencia), porTipo.GetValueOrDefault(TipoEvento.Reuniao),
            proxima));
    }
}
