using System.Globalization;
using AtividadesJuridicas.Domain.Agenda;
using AtividadesJuridicas.Web.Components.Agenda;

namespace AtividadesJuridicas.Web.Components.Atividades;

public enum VisaoDoCalendario { Semana, Mes }

/// <summary>
/// O período que o calendário de atividades mostra, lido do endereço
/// (<c>/atividades/calendario?visao=mes|semana&amp;data=yyyy-MM-dd</c>). <paramref name="Visao"/> nula quer dizer
/// "sem visao no endereço": as três larguras mostram o Mês. <paramref name="DataNoEndereco"/> diz se a data veio do
/// endereço (ou de uma navegação), para o endereço gerado só levar o que o usuário escolheu.
/// </summary>
public sealed record PeriodoDoCalendario(VisaoDoCalendario? Visao, DateOnly Data, bool DataNoEndereco)
{
    public const string Rota = "/atividades/calendario";

    /// <summary>
    /// Lê o endereço. Visão desconhecida (inclusive "dia") conta como ausente; data inválida ou fora de 2000 a 2100 vira
    /// <paramref name="hoje"/>. Nada disso é erro.
    /// </summary>
    public static PeriodoDoCalendario Ler(string? visao, string? data, DateOnly hoje)
    {
        var lida = LerData(data);
        return new PeriodoDoCalendario(LerVisao(visao), lida ?? hoje, lida is not null);
    }

    /// <summary>A visão que aparece: a do endereço ou, sem ela, o Mês.</summary>
    public VisaoDoCalendario Efetiva => Visao ?? VisaoDoCalendario.Mes;

    /// <summary>O primeiro dia consultado: o primeiro da grade do mês (Mês) ou a segunda-feira da semana (Semana).</summary>
    public DateOnly InicioDaConsulta => Efetiva == VisaoDoCalendario.Mes ? InicioDaGradeDoMes : RotulosDeAgenda.SegundaDe(Data);

    /// <summary>O dia seguinte ao último consultado (exclusivo).</summary>
    public DateOnly FimDaConsulta =>
        Efetiva == VisaoDoCalendario.Mes ? FimDaGradeDoMes : RotulosDeAgenda.SegundaDe(Data).AddDays(7);

    /// <summary>Os sete dias da semana de <see cref="Data"/>, de segunda a domingo.</summary>
    public IReadOnlyList<DateOnly> Semana => Dias(RotulosDeAgenda.SegundaDe(Data), 7);

    /// <summary>As datas da grade do mês de <see cref="Data"/>: semanas inteiras de segunda a domingo (28 a 42 datas).</summary>
    public IReadOnlyList<DateOnly> SemanasDoMes =>
        Dias(InicioDaGradeDoMes, FimDaGradeDoMes.DayNumber - InicioDaGradeDoMes.DayNumber);

    /// <summary>O dia é do mês de <see cref="Data"/> (na grade do mês, o que não é fica apagado e sem atividades).</summary>
    public bool NoMes(DateOnly dia) => dia.Year == Data.Year && dia.Month == Data.Month;

    /// <summary>
    /// O que vai depois da rota: <c>""</c>, <c>?visao=semana</c>, <c>?data=2026-12-10</c> ou
    /// <c>?visao=mes&amp;data=2026-12-10</c>. A visão quando houver; a data quando estiver no endereço.
    /// </summary>
    public string Consulta
    {
        get
        {
            var partes = new List<string>(2);
            if (Visao is { } visao) partes.Add($"visao={NoEndereco(visao)}");
            if (DataNoEndereco) partes.Add($"data={Data.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)}");
            return partes.Count == 0 ? string.Empty : "?" + string.Join("&", partes);
        }
    }

    /// <summary>O endereço do calendário neste período.</summary>
    public string Endereco => Rota + Consulta;

    /// <summary>
    /// A origem que as telas da atividade recebem para voltar a este período: <c>?de=calendario</c> e, quando houver,
    /// a visão e a data (<c>?de=calendario&amp;visao=mes&amp;data=2026-12-10</c>).
    /// </summary>
    public string Origem => Consulta.Length == 0 ? "?de=calendario" : "?de=calendario&" + Consulta[1..];

    /// <summary>A ficha da atividade com a origem deste período.</summary>
    public string Ficha(Guid atividadeId) => $"/atividades/{atividadeId}{Origem}";

    /// <summary>A mesma data em outra visão (o controle Mês/Semana).</summary>
    public PeriodoDoCalendario ComVisao(VisaoDoCalendario visao) => this with { Visao = visao };

    /// <summary>Outra data, na mesma visão (o "+N" e a grade compacta do mobile).</summary>
    public PeriodoDoCalendario ComData(DateOnly data) => this with { Data = data, DataNoEndereco = true };

    /// <summary>Um mês ou uma semana antes, pela visão que aparece. Um mês antes de 31/03 é o último dia de fevereiro.</summary>
    public PeriodoDoCalendario Anterior() => Andar(-1);

    /// <summary>Um mês ou uma semana depois. Um mês depois de 31/01 é o último dia de fevereiro.</summary>
    public PeriodoDoCalendario Proximo() => Andar(1);

    /// <summary>O botão "Hoje": a data de hoje, na mesma visão.</summary>
    public PeriodoDoCalendario ParaHoje(DateOnly hoje) => this with { Data = hoje, DataNoEndereco = true };

    /// <summary>
    /// A consulta que a ficha e o formulário repassam ao voltar ao calendário: o que receberam no endereço, só o que
    /// <see cref="Ler"/> aceitaria (o resto some). <c>""</c> quando nada vale.
    /// </summary>
    public static string ConsultaDeOrigem(string? visao, string? data)
    {
        var lida = LerData(data);
        return new PeriodoDoCalendario(LerVisao(visao), lida ?? default, lida is not null).Consulta;
    }

    private DateOnly InicioDaGradeDoMes => RotulosDeAgenda.SegundaDe(new DateOnly(Data.Year, Data.Month, 1));

    private DateOnly FimDaGradeDoMes =>
        RotulosDeAgenda.SegundaDe(new DateOnly(Data.Year, Data.Month, 1).AddMonths(1).AddDays(-1)).AddDays(7);

    // DateOnly.AddMonths leva ao último dia do mês quando o dia não existe nele (31/01 + 1 mês = 28/02).
    private PeriodoDoCalendario Andar(int sentido) => this with
    {
        Data = Efetiva == VisaoDoCalendario.Semana ? Data.AddDays(7 * sentido) : Data.AddMonths(sentido),
        DataNoEndereco = true,
    };

    private static IReadOnlyList<DateOnly> Dias(DateOnly inicio, int quantidade) =>
        Enumerable.Range(0, quantidade).Select(i => inicio.AddDays(i)).ToArray();

    private static VisaoDoCalendario? LerVisao(string? visao) => visao switch
    {
        "semana" => VisaoDoCalendario.Semana,
        "mes" => VisaoDoCalendario.Mes,
        _ => null,
    };

    private static string NoEndereco(VisaoDoCalendario visao) => visao == VisaoDoCalendario.Semana ? "semana" : "mes";

    // Só "yyyy-MM-dd" com algarismos e calendário fixos, nos mesmos anos da Agenda.
    private static DateOnly? LerData(string? data) =>
        DateOnly.TryParseExact(data, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var lida)
        && lida.Year is >= Evento.AnoMinimoDeInicio and <= Evento.AnoMaximoDeInicio
            ? lida
            : null;
}
