using System.Globalization;
using AtividadesJuridicas.Application.Comum;

namespace AtividadesJuridicas.Web.Infra;

/// <summary>Converte as datas, gravadas em UTC, para o fuso configurado do escritório.</summary>
public sealed class FusoDoEscritorio(string idDoFuso)
{
    private static readonly CultureInfo Cultura = CultureInfo.GetCultureInfo("pt-BR");
    private readonly TimeZoneInfo _fuso = TimeZoneInfo.FindSystemTimeZoneById(idDoFuso);

    public DateTime ParaLocal(DateTime utc) => ConversaoDeFuso.ParaLocal(_fuso, utc);

    /// <summary>
    /// Instante UTC em que o dia começa no fuso do escritório. A regra é a de <see cref="ConversaoDeFuso"/>, a mesma
    /// do calendário da Application.
    /// </summary>
    public DateTime InicioDoDiaEmUtc(DateOnly dia) => ConversaoDeFuso.InicioDoDiaEmUtc(_fuso, dia);

    /// <summary>
    /// Converte uma data e hora do escritório para UTC, com a mesma política de <see cref="InicioDoDiaEmUtc"/>:
    /// horário inexistente (salto do horário de verão) vai para o primeiro instante válido; horário ambíguo (hora
    /// repetida) vale a primeira ocorrência. Os segundos são desprezados: a tela trabalha em minutos. Recusa
    /// <see cref="DateTime.Kind"/> diferente de <see cref="DateTimeKind.Unspecified"/>.
    /// </summary>
    public DateTime ParaUtc(DateTime local)
    {
        // Só o relógio de parede do escritório (Unspecified) tem o que converter; UTC ou Local indicariam um engano.
        if (local.Kind != DateTimeKind.Unspecified)
            throw new ArgumentException("A data e hora do escritório devem ter Kind Unspecified.", nameof(local));

        var minuto = new DateTime(local.Year, local.Month, local.Day, local.Hour, local.Minute, 0, DateTimeKind.Unspecified);

        // O primeiro instante válido é o fim da lacuna (um minuto de cada vez, nunca mais de algumas horas).
        while (_fuso.IsInvalidTime(minuto)) minuto = minuto.AddMinutes(1);

        if (_fuso.IsAmbiguousTime(minuto))
        {
            var deslocamento = _fuso.GetAmbiguousTimeOffsets(minuto).Max();
            return new DateTimeOffset(minuto, deslocamento).UtcDateTime;
        }

        return TimeZoneInfo.ConvertTimeToUtc(minuto, _fuso);
    }

    /// <summary>Só o dia, no fuso do escritório.</summary>
    public string FormatarData(DateTime? utc) =>
        utc is { } valor ? ParaLocal(valor).ToString("dd/MM/yyyy", Cultura) : "—";

    public string Formatar(DateTime? utc) =>
        utc is { } valor ? ParaLocal(valor).ToString("dd/MM/yyyy HH:mm", Cultura) : "—";
}
