using System.Globalization;

namespace AtividadesJuridicas.Domain.Comum;

/// <summary>
/// Os dias de expediente do escritório: de segunda a sexta, menos os feriados nacionais (fixos e móveis, calculados
/// aqui) e os dias sem expediente da configuração (<c>Escritorio:DiasSemExpediente</c>). Cada entrada da configuração
/// é <c>MM-DD</c> (todo ano), <c>AAAA-MM-DD</c> (um dia) ou <c>AAAA-MM-DD/AAAA-MM-DD</c> (o intervalo, com as duas
/// pontas). Entrada inválida é recusada na construção: um erro de digitação nunca vira dia útil em silêncio.
/// </summary>
public sealed class DiasUteis
{
    // Fixos: 1º/1, Tiradentes, Trabalho, Independência, Aparecida, Finados, República, Consciência Negra e Natal.
    private static readonly (int Mes, int Dia)[] FeriadosFixos =
        [(1, 1), (4, 21), (5, 1), (9, 7), (10, 12), (11, 2), (11, 15), (11, 20), (12, 25)];

    private readonly HashSet<(int Mes, int Dia)> _anuais = [];
    private readonly HashSet<DateOnly> _datas = [];

    public DiasUteis(IEnumerable<string>? diasSemExpediente)
    {
        foreach (var entrada in diasSemExpediente ?? []) Ler(entrada);
    }

    public bool EhDiaUtil(DateOnly dia) =>
        dia.DayOfWeek is not (DayOfWeek.Saturday or DayOfWeek.Sunday)
        && !EhFeriadoNacional(dia)
        && !_anuais.Contains((dia.Month, dia.Day))
        && !_datas.Contains(dia);

    /// <summary>O primeiro dia útil estritamente depois de <paramref name="dia"/>.</summary>
    public DateOnly ProximoDiaUtil(DateOnly dia)
    {
        var proximo = dia.AddDays(1);
        while (!EhDiaUtil(proximo)) proximo = proximo.AddDays(1);
        return proximo;
    }

    private static bool EhFeriadoNacional(DateOnly dia)
    {
        if (FeriadosFixos.Contains((dia.Month, dia.Day))) return true;

        // Móveis: segunda e terça de Carnaval e Corpus Christi (ponto facultativo nacional, sem expediente forense) e
        // Sexta-feira Santa (feriado).
        var pascoa = Pascoa(dia.Year);
        return dia == pascoa.AddDays(-48) || dia == pascoa.AddDays(-47) || dia == pascoa.AddDays(-2)
               || dia == pascoa.AddDays(60);
    }

    /// <summary>O domingo de Páscoa do calendário gregoriano (algoritmo de Meeus/Jones/Butcher).</summary>
    private static DateOnly Pascoa(int ano)
    {
        var a = ano % 19;
        var b = ano / 100;
        var c = ano % 100;
        var d = b / 4;
        var e = b % 4;
        var f = (b + 8) / 25;
        var g = (b - f + 1) / 3;
        var h = (19 * a + b - d - g + 15) % 30;
        var i = c / 4;
        var k = c % 4;
        var l = (32 + 2 * e + 2 * i - h - k) % 7;
        var m = (a + 11 * h + 22 * l) / 451;
        var mes = (h + l - 7 * m + 114) / 31;
        var diaDoMes = (h + l - 7 * m + 114) % 31 + 1;
        return new DateOnly(ano, mes, diaDoMes);
    }

    private void Ler(string? entrada)
    {
        var texto = entrada?.Trim() ?? string.Empty;
        var partes = texto.Split('/');

        if (partes.Length == 2 && Data(partes[0]) is { } de && Data(partes[1]) is { } ate && de <= ate)
        {
            for (var dia = de; dia <= ate; dia = dia.AddDays(1)) _datas.Add(dia);
            return;
        }

        if (partes.Length == 1 && Data(texto) is { } data)
        {
            _datas.Add(data);
            return;
        }

        // 29/2 anual vale: o ano bissexto de referência deixa a data ser lida.
        if (partes.Length == 1 && texto.Length == 5
            && DateOnly.TryParseExact("2000-" + texto, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var anual))
        {
            _anuais.Add((anual.Month, anual.Day));
            return;
        }

        throw new ArgumentException(
            $"Dia sem expediente inválido em Escritorio:DiasSemExpediente: \"{entrada}\". Use MM-DD, AAAA-MM-DD ou " +
            "AAAA-MM-DD/AAAA-MM-DD.", nameof(entrada));
    }

    private static DateOnly? Data(string texto) =>
        DateOnly.TryParseExact(texto.Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var data)
            ? data
            : null;
}
