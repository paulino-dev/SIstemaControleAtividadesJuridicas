using AtividadesJuridicas.Application.Relatorios.Cliente;
using AtividadesJuridicas.Application.Solicitacoes;
using AtividadesJuridicas.Domain.Atividades;
using AtividadesJuridicas.Domain.Solicitacoes;

namespace AtividadesJuridicas.UnitTests.Application;

/// <summary>A situação de uma solicitação no fim do período (spec do relatório do cliente, seção 4).</summary>
public class SolicitacaoNoPeriodoTests
{
    private static readonly DateTime Fim = new(2026, 12, 1, 3, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime Dentro = new(2026, 11, 10, 12, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime Depois = new(2026, 12, 10, 12, 0, 0, DateTimeKind.Utc);

    private static TransicaoLida[] Atividade(params (DateTime Quando, StatusAtividade Status)[] transicoes) =>
        transicoes.Select((t, i) => new TransicaoLida(t.Quando, i + 1, t.Status)).ToArray();

    [Fact]
    public void Sem_atividade_aguarda()
    {
        SolicitacaoNoPeriodo.ParaOCliente(null, null, Fim).Should().Be(SituacaoParaOCliente.AguardandoAnalise);
        SolicitacaoNoPeriodo.ParaADiretoria(null, null, Fim).Should().Be(SituacaoDaSolicitacao.Aguardando);
        SolicitacaoNoPeriodo.AtividadeExistiaNoFim(null, Fim).Should().BeFalse();
    }

    [Fact]
    public void Atividade_criada_depois_do_fim_nao_conta()
    {
        var atividade = Atividade((Depois, StatusAtividade.Criada));

        SolicitacaoNoPeriodo.AtividadeExistiaNoFim(atividade, Fim).Should().BeFalse();
        SolicitacaoNoPeriodo.ParaOCliente(atividade, null, Fim).Should().Be(SituacaoParaOCliente.AguardandoAnalise);
        SolicitacaoNoPeriodo.ParaADiretoria(atividade, null, Fim).Should().Be(SituacaoDaSolicitacao.Aguardando);
    }

    [Fact]
    public void Atividade_criada_depois_do_fim_com_cancelamento_dentro_fica_cancelada()
    {
        var atividade = Atividade((Depois, StatusAtividade.Criada));

        SolicitacaoNoPeriodo.ParaOCliente(atividade, Dentro, Fim).Should().Be(SituacaoParaOCliente.Cancelada);
        SolicitacaoNoPeriodo.ParaADiretoria(atividade, Dentro, Fim).Should().Be(SituacaoDaSolicitacao.Cancelada);
    }

    [Fact]
    public void Cancelamento_depois_do_fim_nao_conta()
    {
        SolicitacaoNoPeriodo.ParaOCliente(null, Depois, Fim).Should().Be(SituacaoParaOCliente.AguardandoAnalise);
        SolicitacaoNoPeriodo.ParaADiretoria(null, Depois, Fim).Should().Be(SituacaoDaSolicitacao.Aguardando);
    }

    [Fact]
    public void Concluida_dentro_fica_concluida()
    {
        var atividade = Atividade((Dentro, StatusAtividade.Criada), (Dentro.AddDays(2), StatusAtividade.Concluida));

        SolicitacaoNoPeriodo.ParaOCliente(atividade, null, Fim).Should().Be(SituacaoParaOCliente.Concluida);
        SolicitacaoNoPeriodo.ParaADiretoria(atividade, null, Fim).Should().Be(SituacaoDaSolicitacao.EmAtividade);
    }

    [Fact]
    public void Concluida_depois_do_fim_fica_em_andamento()
    {
        var atividade = Atividade((Dentro, StatusAtividade.Criada), (Depois, StatusAtividade.Concluida));

        SolicitacaoNoPeriodo.ParaOCliente(atividade, null, Fim).Should().Be(SituacaoParaOCliente.EmAndamento);
    }

    [Fact]
    public void Cancelada_dentro_fica_cancelada()
    {
        var atividade = Atividade((Dentro, StatusAtividade.Criada), (Dentro.AddDays(1), StatusAtividade.Cancelada));

        SolicitacaoNoPeriodo.ParaOCliente(atividade, null, Fim).Should().Be(SituacaoParaOCliente.Cancelada);
        SolicitacaoNoPeriodo.ParaADiretoria(atividade, null, Fim).Should().Be(SituacaoDaSolicitacao.EmAtividade);
    }

    [Fact]
    public void Cancelada_pelo_cliente_e_com_atividade_viva_segue_a_atividade()
    {
        var atividade = Atividade((Dentro, StatusAtividade.Criada), (Dentro.AddDays(1), StatusAtividade.Suspensa));

        SolicitacaoNoPeriodo.ParaOCliente(atividade, Dentro, Fim).Should().Be(SituacaoParaOCliente.EmAndamento);
        SolicitacaoNoPeriodo.ParaADiretoria(atividade, Dentro, Fim).Should().Be(SituacaoDaSolicitacao.EmAtividade);
    }
}
