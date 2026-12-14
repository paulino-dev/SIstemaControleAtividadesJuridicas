using AtividadesJuridicas.Domain.Atividades;

namespace AtividadesJuridicas.UnitTests.Domain;

public class SituacoesDaAtividadeTests
{
    [Theory]
    [InlineData(StatusAtividade.Criada, true, false)]
    [InlineData(StatusAtividade.EmAndamento, true, false)]
    [InlineData(StatusAtividade.Feita, true, false)]
    [InlineData(StatusAtividade.ParaCorrecao, true, false)]
    [InlineData(StatusAtividade.Corrigida, true, false)]
    [InlineData(StatusAtividade.Reaberta, true, false)]
    [InlineData(StatusAtividade.Suspensa, false, false)]
    [InlineData(StatusAtividade.Concluida, false, true)]
    [InlineData(StatusAtividade.Cancelada, false, true)]
    public void Cada_situacao_no_conjunto_certo(StatusAtividade status, bool emAberto, bool encerrada)
    {
        status.EstaEmAberto().Should().Be(emAberto);
        status.EstaEncerrada().Should().Be(encerrada);
        SituacoesDaAtividade.EmAberto.Contains(status).Should().Be(emAberto);
        SituacoesDaAtividade.NaoEncerradas.Contains(status).Should().Be(!encerrada);
    }

    [Fact]
    public void Conjuntos_tem_exatamente_os_membros()
    {
        SituacoesDaAtividade.EmAberto.Should().BeEquivalentTo([
            StatusAtividade.Criada, StatusAtividade.EmAndamento, StatusAtividade.Feita,
            StatusAtividade.ParaCorrecao, StatusAtividade.Corrigida, StatusAtividade.Reaberta]);
        SituacoesDaAtividade.NaoEncerradas.Should().BeEquivalentTo(
            [.. SituacoesDaAtividade.EmAberto, StatusAtividade.Suspensa]);
    }

    [Fact]
    public void Valores_gravados_das_situacoes_novas()
    {
        ((int)StatusAtividade.Suspensa).Should().Be(8);
        ((int)StatusAtividade.Cancelada).Should().Be(9);
    }
}
