using AtividadesJuridicas.Application.Solicitacoes;
using AtividadesJuridicas.Domain.Atividades;

namespace AtividadesJuridicas.UnitTests.Application;

/// <summary>A precedência da situação que o cliente lê, numa função só (spec do relatório do cliente, seção 4).</summary>
public class SituacaoDaSolicitacaoParaOClienteTests
{
    [Theory]
    [InlineData(StatusAtividade.Concluida, true, SituacaoParaOCliente.Concluida)]
    [InlineData(StatusAtividade.Cancelada, false, SituacaoParaOCliente.Cancelada)]
    [InlineData(StatusAtividade.Suspensa, true, SituacaoParaOCliente.EmAndamento)]
    [InlineData(StatusAtividade.Criada, false, SituacaoParaOCliente.EmAndamento)]
    [InlineData(null, true, SituacaoParaOCliente.Cancelada)]
    [InlineData(null, false, SituacaoParaOCliente.AguardandoAnalise)]
    public void De_segue_a_precedencia_da_7(StatusAtividade? statusDaAtividade, bool canceladaPeloCliente, SituacaoParaOCliente esperada)
    {
        SituacaoDaSolicitacaoParaOCliente.De(statusDaAtividade, canceladaPeloCliente).Should().Be(esperada);
    }
}
