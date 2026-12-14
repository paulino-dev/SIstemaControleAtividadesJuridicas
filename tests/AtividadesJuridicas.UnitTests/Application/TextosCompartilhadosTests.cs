using System.Globalization;
using AtividadesJuridicas.Application.Atividades;
using AtividadesJuridicas.Domain.Atividades;

namespace AtividadesJuridicas.UnitTests.Application;

/// <summary>Os textos que a tela e os relatórios mostram iguais, na Application (spec da exportação, seção 9).</summary>
public class TextosCompartilhadosTests
{
    [Fact]
    public void Status_tem_os_nomes_de_hoje()
    {
        Enum.GetValues<StatusAtividade>().Select(TextosDeSituacao.Status).Should().Equal(
            "Criada", "Em andamento", "Feita", "Para correção", "Corrigida", "Concluída", "Reaberta", "Suspensa", "Cancelada");
    }

    [Fact]
    public void StatusNoPlural_tem_os_nomes_de_hoje()
    {
        Enum.GetValues<StatusAtividade>().Select(TextosDeSituacao.StatusNoPlural).Should().Equal(
            "Criadas", "Em andamento", "Feitas", "Para correção", "Corrigidas", "Concluídas", "Reabertas", "Suspensas", "Canceladas");
    }

    [Fact]
    public void Textos_de_produtividade_nao_dependem_da_cultura_da_thread()
    {
        var antes = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("ar-SA");   // outros algarismos e outro calendário

            TextosDeProdutividade.Mes(new DateOnly(2026, 10, 1)).Should().Be("outubro/2026");
            TextosDeProdutividade.Coluna(2).Should().Be("Complexidade 2");
        }
        finally
        {
            CultureInfo.CurrentCulture = antes;
        }
    }
}
