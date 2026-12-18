namespace AtividadesJuridicas.Domain.Atividades;

/// <summary>O momento do prazo que o lembrete anuncia.</summary>
public enum TipoDeLembrete
{
    /// <summary>O prazo já passou (a atividade está atrasada).</summary>
    Vencida = 1,

    /// <summary>O prazo é hoje.</summary>
    VenceHoje = 2,

    /// <summary>O prazo é depois de hoje e vai até o próximo dia útil, inclusive (o fim de semana ou feriado no meio entra).</summary>
    Vespera = 3,
}

/// <summary>Por que a pessoa recebe o lembrete.</summary>
public enum RazaoDoLembrete
{
    /// <summary>Atividade Criada, ainda não distribuída: vai para a Diretoria.</summary>
    NaoDistribuida = 1,

    /// <summary>A parte da pessoa está pendente.</summary>
    PartePendente = 2,

    /// <summary>A pessoa é a revisora e a atividade aguarda revisão.</summary>
    AguardaRevisao = 3,

    /// <summary>Ninguém ativo pode agir (responsáveis pendentes inativos, revisor inativo ou rebaixado): vai para a Diretoria.</summary>
    SemNinguemAtivo = 4,
}

/// <summary>A regra das datas do lembrete de prazo. Quem recebe e se a atividade está em aberto ficam com a consulta.</summary>
public static class LembreteDePrazo
{
    /// <summary>
    /// O tipo do lembrete de um prazo, visto em <paramref name="hoje"/>; nulo se ainda não é hora de lembrar.
    /// <paramref name="limite"/>: o próximo dia útil depois de hoje. Véspera é "não há dia útil entre hoje e o prazo".
    /// </summary>
    public static TipoDeLembrete? Tipo(DateOnly prazo, DateOnly hoje, DateOnly limite) =>
        prazo < hoje ? TipoDeLembrete.Vencida
        : prazo == hoje ? TipoDeLembrete.VenceHoje
        : prazo <= limite ? TipoDeLembrete.Vespera
        : null;
}
