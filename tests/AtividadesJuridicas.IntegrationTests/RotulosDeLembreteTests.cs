using AtividadesJuridicas.Application.Lembretes;
using AtividadesJuridicas.Domain.Atividades;
using AtividadesJuridicas.Web.Components.Notificacoes;

namespace AtividadesJuridicas.IntegrationTests;

/// <summary>Os textos dos lembretes de prazo (issue #11), sem tela.</summary>
public class RotulosDeLembreteTests
{
    // Sexta-feira, 18/12/2026.
    private static readonly DateOnly Sexta = new(2026, 12, 18);

    private static LembreteDoDia Lembrete(DateOnly prazo, TipoDeLembrete tipo) =>
        new(Guid.NewGuid(), "Contestação", null, prazo, 1, tipo, Math.Max(0, Sexta.DayNumber - prazo.DayNumber),
            RazaoDoLembrete.PartePendente, true);

    [Theory]
    [InlineData(-1, TipoDeLembrete.Vencida, "Venceu ontem")]
    [InlineData(-3, TipoDeLembrete.Vencida, "Venceu há 3 dias")]
    [InlineData(0, TipoDeLembrete.VenceHoje, "Vence hoje")]
    [InlineData(1, TipoDeLembrete.Vespera, "Vence amanhã")]
    [InlineData(2, TipoDeLembrete.Vespera, "Vence no domingo, 20/12")]
    [InlineData(3, TipoDeLembrete.Vespera, "Vence na segunda-feira, 21/12")]
    public void Prazo(int dias, TipoDeLembrete tipo, string esperado) =>
        RotulosDeLembrete.Prazo(Lembrete(Sexta.AddDays(dias), tipo), Sexta).Should().Be(esperado);

    [Fact]
    public void Prazo_no_sabado_visto_na_quinta()
    {
        var quinta = Sexta.AddDays(-1);
        var lembrete = Lembrete(Sexta.AddDays(1), TipoDeLembrete.Vespera);

        RotulosDeLembrete.Prazo(lembrete, quinta).Should().Be("Vence no sábado, 19/12");
    }

    [Theory]
    [InlineData(RazaoDoLembrete.NaoDistribuida, "Ainda não distribuída")]
    [InlineData(RazaoDoLembrete.PartePendente, "Sua parte está pendente")]
    [InlineData(RazaoDoLembrete.AguardaRevisao, "Aguarda a sua revisão")]
    [InlineData(RazaoDoLembrete.SemNinguemAtivo, "Sem ninguém ativo para agir")]
    public void Razao(RazaoDoLembrete razao, string esperado) => RotulosDeLembrete.Razao(razao).Should().Be(esperado);

    [Theory]
    [InlineData(1, "1")]
    [InlineData(99, "99")]
    [InlineData(100, "99+")]
    [InlineData(250, "99+")]
    public void Contador(int novos, string esperado) => RotulosDeLembrete.Contador(novos).Should().Be(esperado);

    [Theory]
    [InlineData(1, ", 1 notificação nova")]
    [InlineData(3, ", 3 notificações novas")]
    [InlineData(120, ", 120 notificações novas")]
    public void ParaLeitor(int novos, string esperado) => RotulosDeLembrete.ParaLeitor(novos).Should().Be(esperado);

    [Theory]
    [InlineData(0, 0, "Nenhum lembrete")]
    [InlineData(1, 1, "1 lembrete · 1 novo")]
    [InlineData(5, 2, "5 lembretes · 2 novos")]
    [InlineData(3, 0, "3 lembretes · nenhum novo")]
    public void Subtitulo(int total, int novos, string esperado) =>
        RotulosDeLembrete.Subtitulo(total, novos).Should().Be(esperado);
}
