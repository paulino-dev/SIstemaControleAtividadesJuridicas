namespace AtividadesJuridicas.Application.Comum;

/// <summary>
/// As contas de fuso do escritório, numa regra só: a Application (pelo calendário) e a Web (pela
/// <c>FusoDoEscritorio</c>) convertem do mesmo jeito, inclusive nos dias de horário de verão.
/// </summary>
public static class ConversaoDeFuso
{
    /// <summary>A data e hora no fuso informado, com <see cref="DateTimeKind.Unspecified"/>.</summary>
    public static DateTime ParaLocal(TimeZoneInfo fuso, DateTime utc) =>
        DateTime.SpecifyKind(TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), fuso), DateTimeKind.Unspecified);

    /// <summary>Instante UTC em que o dia começa no fuso informado.</summary>
    public static DateTime InicioDoDiaEmUtc(TimeZoneInfo fuso, DateOnly dia)
    {
        var local = dia.ToDateTime(TimeOnly.MinValue, DateTimeKind.Unspecified);

        // Meia-noite inexistente (horário de verão começa à 00:00): o dia começa no primeiro instante que existe.
        while (fuso.IsInvalidTime(local)) local = local.AddMinutes(30);

        // Meia-noite repetida (relógio volta à 00:00): vale a primeira ocorrência (a de maior deslocamento),
        // para que o intervalo do dia cubra também a hora repetida.
        if (fuso.IsAmbiguousTime(local))
        {
            var deslocamento = fuso.GetAmbiguousTimeOffsets(local).Max();
            return new DateTimeOffset(local, deslocamento).UtcDateTime;
        }

        return TimeZoneInfo.ConvertTimeToUtc(local, fuso);
    }
}
