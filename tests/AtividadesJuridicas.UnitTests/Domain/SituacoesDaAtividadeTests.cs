using AtividadesJuridicas.Domain.Atividades;

namespace AtividadesJuridicas.UnitTests.Domain;

public class SituacoesDaAtividadeTests
{
    // Situação → (em aberto, encerrada, aguarda partes, aguarda revisão). Toda situação do enum tem uma linha.
    private static readonly Dictionary<StatusAtividade, (bool EmAberto, bool Encerrada, bool Partes, bool Revisao)> Tabela = new()
    {
        [StatusAtividade.Criada] = (true, false, false, false),
        [StatusAtividade.EmAndamento] = (true, false, true, false),
        [StatusAtividade.Feita] = (true, false, false, true),
        [StatusAtividade.ParaCorrecao] = (true, false, true, false),
        [StatusAtividade.Corrigida] = (true, false, false, true),
        [StatusAtividade.Reaberta] = (true, false, true, false),
        [StatusAtividade.Suspensa] = (false, false, false, false),
        [StatusAtividade.Concluida] = (false, true, false, false),
        [StatusAtividade.Cancelada] = (false, true, false, false),
    };

    public static TheoryData<StatusAtividade> TodasAsSituacoes => [.. Enum.GetValues<StatusAtividade>()];

    [Theory]
    [MemberData(nameof(TodasAsSituacoes))]
    public void Cada_situacao_pertence_aos_conjuntos_certos(StatusAtividade status)
    {
        Tabela.Should().ContainKey(status, "situação nova precisa de decisão explícita sobre cada conjunto");
        var (emAberto, encerrada, partes, revisao) = Tabela[status];

        status.EstaEmAberto().Should().Be(emAberto);
        status.EstaEncerrada().Should().Be(encerrada);
        status.AguardaPartes().Should().Be(partes);
        status.AguardaRevisao().Should().Be(revisao);
        SituacoesDaAtividade.EmAberto.Contains(status).Should().Be(emAberto);
        SituacoesDaAtividade.NaoEncerradas.Contains(status).Should().Be(!encerrada);
        SituacoesDaAtividade.AguardamPartes.Contains(status).Should().Be(partes);
        SituacoesDaAtividade.AguardamRevisao.Contains(status).Should().Be(revisao);
    }

    [Fact]
    public void Conjuntos_tem_exatamente_os_membros()
    {
        SituacoesDaAtividade.EmAberto.Should().BeEquivalentTo([
            StatusAtividade.Criada, StatusAtividade.EmAndamento, StatusAtividade.Feita,
            StatusAtividade.ParaCorrecao, StatusAtividade.Corrigida, StatusAtividade.Reaberta]);
        SituacoesDaAtividade.NaoEncerradas.Should().BeEquivalentTo(
            [.. SituacoesDaAtividade.EmAberto, StatusAtividade.Suspensa]);
        SituacoesDaAtividade.AguardamPartes.Should().BeEquivalentTo([
            StatusAtividade.EmAndamento, StatusAtividade.ParaCorrecao, StatusAtividade.Reaberta]);
        SituacoesDaAtividade.AguardamRevisao.Should().BeEquivalentTo([StatusAtividade.Feita, StatusAtividade.Corrigida]);
        SituacoesDaAtividade.EmAberto.Should().Contain(SituacoesDaAtividade.AguardamPartes)
            .And.Contain(SituacoesDaAtividade.AguardamRevisao);
    }

    [Fact]
    public void Valores_gravados_das_situacoes_novas()
    {
        ((int)StatusAtividade.Suspensa).Should().Be(8);
        ((int)StatusAtividade.Cancelada).Should().Be(9);
    }
}
