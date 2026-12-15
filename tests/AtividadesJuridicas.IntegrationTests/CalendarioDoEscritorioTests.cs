using AtividadesJuridicas.Application.Comum;
using AtividadesJuridicas.Infrastructure.Comum;
using AtividadesJuridicas.Web.Infra;

namespace AtividadesJuridicas.IntegrationTests;

/// <summary>
/// O calendário da Application converte como a Web: a mesma regra de fuso, inclusive nos dias de horário de verão.
/// </summary>
public class CalendarioDoEscritorioTests
{
    private sealed class Relogio : IRelogio
    {
        public DateTime AgoraUtc { get; init; } = new(2026, 10, 6, 15, 0, 0, DateTimeKind.Utc);
    }

    private static CalendarioDoEscritorio Calendario(string fuso) =>
        new(TimeZoneInfo.FindSystemTimeZoneById(fuso), new Relogio());

    [Fact]
    public void ParaLocal_converte_utc_para_o_horario_do_escritorio()
    {
        var local = Calendario("America/Sao_Paulo").ParaLocal(new DateTime(2026, 10, 6, 15, 0, 0, DateTimeKind.Utc));

        local.Should().Be(new DateTime(2026, 10, 6, 12, 0, 0));
        local.Kind.Should().Be(DateTimeKind.Unspecified);
    }

    [Fact]
    public void ParaLocal_trata_unspecified_como_utc_e_devolve_unspecified()
    {
        // Os valores lidos do banco podem chegar sem Kind: valem como UTC, como sempre na FusoDoEscritorio.
        var local = Calendario("America/Sao_Paulo").ParaLocal(new DateTime(2026, 10, 1, 2, 30, 0, DateTimeKind.Unspecified));

        local.Should().Be(new DateTime(2026, 9, 30, 23, 30, 0));
        local.Kind.Should().Be(DateTimeKind.Unspecified);
    }

    [Fact]
    public void InicioDoDiaEmUtc_e_a_meia_noite_local_em_utc()
    {
        var inicio = Calendario("America/Sao_Paulo").InicioDoDiaEmUtc(new DateOnly(2026, 10, 6));

        inicio.Should().Be(new DateTime(2026, 10, 6, 3, 0, 0, DateTimeKind.Utc));
        inicio.Kind.Should().Be(DateTimeKind.Utc);
    }

    [Theory]
    [InlineData("America/Sao_Paulo", 2026, 10, 7)]
    [InlineData("America/Havana", 2026, 3, 7)]
    [InlineData("America/Havana", 2026, 3, 8)]
    [InlineData("America/Havana", 2026, 11, 1)]
    public void InicioDoDiaEmUtc_coincide_com_o_FusoDoEscritorio(string fuso, int ano, int mes, int dia)
    {
        var data = new DateOnly(ano, mes, dia);

        Calendario(fuso).InicioDoDiaEmUtc(data).Should().Be(new FusoDoEscritorio(fuso).InicioDoDiaEmUtc(data));
    }

    [Fact]
    public void ParaLocal_coincide_com_o_FusoDoEscritorio()
    {
        var utc = new DateTime(2026, 11, 1, 4, 30, 0, DateTimeKind.Utc);

        Calendario("America/Havana").ParaLocal(utc).Should().Be(new FusoDoEscritorio("America/Havana").ParaLocal(utc));
    }
}
