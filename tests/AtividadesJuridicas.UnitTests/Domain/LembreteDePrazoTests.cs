using AtividadesJuridicas.Domain.Atividades;
using AtividadesJuridicas.Domain.Comum;

namespace AtividadesJuridicas.UnitTests.Domain;

public class LembreteDePrazoTests
{
    private static TipoDeLembrete? Tipo(string prazo, string hoje, DiasUteis? dias = null)
    {
        var dia = DateOnly.Parse(hoje);
        var limite = (dias ?? new DiasUteis(null)).ProximoDiaUtil(dia);
        return LembreteDePrazo.Tipo(DateOnly.Parse(prazo), dia, limite);
    }

    [Theory]
    // Prazo na segunda, 21/12/2026.
    [InlineData("2026-12-21", "2026-12-17", null)] // quinta: ainda há a sexta útil no meio
    [InlineData("2026-12-21", "2026-12-18", TipoDeLembrete.Vespera)] // sexta
    [InlineData("2026-12-21", "2026-12-19", TipoDeLembrete.Vespera)] // sábado
    [InlineData("2026-12-21", "2026-12-20", TipoDeLembrete.Vespera)] // domingo
    [InlineData("2026-12-21", "2026-12-21", TipoDeLembrete.VenceHoje)]
    [InlineData("2026-12-21", "2026-12-22", TipoDeLembrete.Vencida)]
    // Prazo no sábado, 19/12/2026.
    [InlineData("2026-12-19", "2026-12-18", TipoDeLembrete.Vespera)]
    [InlineData("2026-12-19", "2026-12-19", TipoDeLembrete.VenceHoje)]
    [InlineData("2026-12-19", "2026-12-20", TipoDeLembrete.Vencida)]
    // Prazo numa quarta comum: só a terça é véspera.
    [InlineData("2026-12-16", "2026-12-14", null)]
    [InlineData("2026-12-16", "2026-12-15", TipoDeLembrete.Vespera)]
    public void Tipo_pela_data(string prazo, string hoje, TipoDeLembrete? esperado) =>
        Tipo(prazo, hoje).Should().Be(esperado);

    [Fact]
    public void Prazo_na_quinta_com_a_quarta_sem_expediente()
    {
        var dias = new DiasUteis(["2026-12-16"]);

        Tipo("2026-12-17", "2026-12-14", dias).Should().BeNull("segunda: a terça útil fica no meio");
        Tipo("2026-12-17", "2026-12-15", dias).Should().Be(TipoDeLembrete.Vespera);
        Tipo("2026-12-17", "2026-12-16", dias).Should().Be(TipoDeLembrete.Vespera);
    }

    [Fact]
    public void Prazo_depois_de_feriado_emendado()
    {
        // 25/12/2026 é sexta: o prazo de segunda, 28/12, avisa desde a quinta, 24/12.
        Tipo("2026-12-28", "2026-12-23").Should().BeNull();
        Tipo("2026-12-28", "2026-12-24").Should().Be(TipoDeLembrete.Vespera);
        Tipo("2026-12-28", "2026-12-25").Should().Be(TipoDeLembrete.Vespera);
    }
}
