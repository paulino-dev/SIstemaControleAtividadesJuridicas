using AtividadesJuridicas.Domain.Agenda;

namespace AtividadesJuridicas.Application.Agenda;

public static class AgendaOpcoes
{
    public const int PeriodoMaximoEmDias = 92;

    /// <summary>
    /// Os limites do que se consulta: os anos em que um evento pode começar, com folga de uma semana para cada lado
    /// (a semana que contém o primeiro e o último dia possíveis).
    /// </summary>
    public static readonly DateTime PeriodoMinimoUtc =
        new DateTime(Evento.AnoMinimoDeInicio, 1, 1, 0, 0, 0, DateTimeKind.Utc).AddDays(-7);

    public static readonly DateTime PeriodoMaximoUtc =
        new DateTime(Evento.AnoMaximoDeInicio + 1, 1, 1, 0, 0, 0, DateTimeKind.Utc).AddDays(7);

    /// <summary>
    /// A segunda-feira da semana de <paramref name="dia"/>: a semana vai de segunda a domingo, e o domingo pertence à
    /// semana que começou seis dias antes. É a conta da Agenda e do resumo da semana da tela inicial.
    /// </summary>
    public static DateOnly SegundaDe(DateOnly dia) => dia.AddDays(-(((int)dia.DayOfWeek + 6) % 7));
}

/// <summary>
/// O que a tela inicial mostra da semana. <paramref name="Segunda"/>: o primeiro dia da semana contada.
/// <paramref name="Hoje"/>: o dia de hoje no fuso do escritório, do mesmo instante da conta (a tela usa os dois para o
/// texto de apoio e para os atalhos).
/// </summary>
public sealed record ResumoDaSemana(
    DateOnly Segunda, DateOnly Hoje, int Audiencias, int Reunioes, ProximaAudiencia? ProximaAudiencia);

/// <summary>
/// <paramref name="Local"/> e <paramref name="ProcessoTitulo"/> são nulos quando o evento não tem (o processo excluído
/// conta como "sem processo", como na ficha). <paramref name="Participantes"/>: os nomes, em ordem alfabética, como na
/// Agenda; nome vazio quando o usuário não é mais encontrado.
/// </summary>
public sealed record ProximaAudiencia(
    Guid Id, string Titulo, DateTime InicioEm, string? Local, string? ProcessoTitulo, IReadOnlyList<string> Participantes);

/// <summary><paramref name="Nome"/> é nulo quando o usuário não é mais encontrado.</summary>
public sealed record ParticipanteDetalhe(Guid UsuarioId, string? Nome, bool Ativo);

public sealed record EventoResumo(
    Guid Id, string Titulo, TipoEvento Tipo, DateTime InicioEm, DateTime FimEm, string? Local, string? ClienteNome,
    string? ProcessoTitulo, IReadOnlyList<string> Participantes);

/// <summary>O que o usuário pode fazer com o evento agora.</summary>
public sealed record AcoesDoEvento(bool Editar, bool Excluir);

/// <summary>
/// <paramref name="AtividadeTitulo"/> só vem quando o usuário pode ver a atividade. <paramref name="AtividadeExcluida"/>
/// só é verdadeiro para quem poderia ver a atividade (a Diretoria); para os demais, atividade excluída e atividade
/// que não se vê são indistinguíveis. <paramref name="Versao"/>: a versão da linha, que os formulários devolvem como
/// versão esperada.
/// </summary>
public sealed record EventoDetalhe(
    Guid Id, string Titulo, string? Descricao, string? Local, TipoEvento Tipo, DateTime InicioEm,
    int DuracaoEstimadaMinutos, DateTime FimEm, Guid? ClienteId, string? ClienteNome, Guid? ProcessoId,
    string? ProcessoTitulo, Guid? AtividadeId, string? AtividadeTitulo, Guid CriadorId, string? CriadorNome,
    IReadOnlyList<ParticipanteDetalhe> Participantes, AcoesDoEvento Acoes, uint Versao, bool AtividadeExcluida = false);

/// <summary>Um participante que já tem outro evento no mesmo horário. Propositalmente sem o título do outro evento.</summary>
public sealed record SobreposicaoDeAgenda(Guid UsuarioId, string? UsuarioNome, DateTime InicioEm, DateTime FimEm);

public sealed record EventoSalvo(Guid Id, IReadOnlyList<SobreposicaoDeAgenda> Sobreposicoes);

/// <summary>
/// <paramref name="VisivelPara"/> não nulo restringe aos eventos em que esse usuário participa ou que ele criou.
/// </summary>
public sealed record FiltroDeEventos(DateTime DeUtc, DateTime AteUtc, Guid? ParticipanteId, TipoEvento? Tipo, Guid? VisivelPara);

public interface IEventoRepositorio
{
    /// <summary>O evento com os participantes.</summary>
    Task<Evento?> ObterPorIdAsync(Guid id, CancellationToken ct);

    /// <summary>
    /// Os eventos que tocam o período (começam antes de <c>AteUtc</c> e terminam depois de <c>DeUtc</c>), em ordem de
    /// início e, no empate, de Id.
    /// </summary>
    Task<IReadOnlyList<EventoResumo>> ListarAsync(FiltroDeEventos filtro, CancellationToken ct);

    /// <summary>
    /// Quantos eventos de cada tipo começam em <c>[deUtc, ateUtc)</c>, entre os visíveis para
    /// <paramref name="visivelPara"/> (nulo: todos). Tipo sem evento não aparece no dicionário.
    /// </summary>
    Task<IReadOnlyDictionary<TipoEvento, int>> ContarPorTipoAsync(
        DateTime deUtc, DateTime ateUtc, Guid? visivelPara, CancellationToken ct);

    /// <summary>
    /// O primeiro evento do tipo com início igual ou posterior a <paramref name="aPartirDeUtc"/> (e anterior a
    /// <see cref="AgendaOpcoes.PeriodoMaximoUtc"/>), por início e, no empate, por Id, entre os visíveis para
    /// <paramref name="visivelPara"/> (nulo: todos).
    /// </summary>
    Task<ProximaAudiencia?> ProximoAsync(TipoEvento tipo, DateTime aPartirDeUtc, Guid? visivelPara, CancellationToken ct);

    /// <summary>
    /// Para cada participante entre <paramref name="usuarioIds"/> e cada outro evento vivo que se sobrepõe ao intervalo
    /// <c>[inicioUtc, fimUtc)</c> (intervalos semiabertos: encostados não se sobrepõem), uma entrada. Desconsidera
    /// <paramref name="excetoEventoId"/> e participantes retirados.
    /// </summary>
    Task<IReadOnlyList<SobreposicaoDeAgenda>> SobreposicoesAsync(
        Guid? excetoEventoId, IReadOnlyCollection<Guid> usuarioIds, DateTime inicioUtc, DateTime fimUtc, CancellationToken ct);

    void Adicionar(Evento evento);

    /// <summary>Exclusão lógica do evento e dos participantes.</summary>
    void Remover(Evento evento);
}
