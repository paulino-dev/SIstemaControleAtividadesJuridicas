using AtividadesJuridicas.Application.Relatorios.Cliente;
using AtividadesJuridicas.Domain.Atividades;

namespace AtividadesJuridicas.UnitTests.Application;

/// <summary>Quando uma atividade entra no relatório do cliente e em que situação (spec do relatório do cliente, seção 4).</summary>
public class AtividadeNoPeriodoTests
{
    // Novembro de 2026 no fuso do escritório (UTC−3): [01/11 00:00, 01/12 00:00).
    private static readonly DateTime Inicio = new(2026, 11, 1, 3, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime Fim = new(2026, 12, 1, 3, 0, 0, DateTimeKind.Utc);

    private static readonly DateTime Antes = new(2026, 10, 10, 12, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime Dentro = new(2026, 11, 10, 12, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime Depois = new(2026, 12, 10, 12, 0, 0, DateTimeKind.Utc);

    private static int _ordem;

    private static TransicaoLida T(DateTime quando, StatusAtividade status) => new(quando, ++_ordem, status);

    private static SituacaoNoPeriodo Avaliar(params TransicaoLida[] transicoes) =>
        AtividadeNoPeriodo.Avaliar(transicoes, Inicio, Fim);

    [Fact]
    public void Criada_antes_e_nao_encerrada_entra()
    {
        var avaliada = Avaliar(T(Antes, StatusAtividade.Criada), T(Antes.AddDays(1), StatusAtividade.EmAndamento));

        avaliada.Entra.Should().BeTrue();
        avaliada.SituacaoNoFim.Should().Be(StatusAtividade.EmAndamento);
        avaliada.CriadaEm.Should().Be(Antes);
        avaliada.ConcluidaEm.Should().BeNull();
        avaliada.ConcluidaNoPeriodo.Should().BeFalse();
    }

    [Fact]
    public void Criada_dentro_entra()
    {
        var avaliada = Avaliar(T(Dentro, StatusAtividade.Criada));

        avaliada.Entra.Should().BeTrue();
        avaliada.SituacaoNoFim.Should().Be(StatusAtividade.Criada);
        avaliada.CriadaEm.Should().Be(Dentro);
    }

    [Fact]
    public void Criada_exatamente_no_inicio_entra()
    {
        Avaliar(T(Inicio, StatusAtividade.Criada)).Entra.Should().BeTrue();
    }

    [Fact]
    public void Criada_exatamente_no_fim_nao_entra()
    {
        Avaliar(T(Fim, StatusAtividade.Criada)).Entra.Should().BeFalse();
    }

    [Fact]
    public void Concluida_antes_nao_entra()
    {
        Avaliar(T(Antes, StatusAtividade.Criada), T(Antes.AddDays(2), StatusAtividade.Concluida)).Entra.Should().BeFalse();
    }

    [Fact]
    public void Concluida_dentro_entra_com_data()
    {
        var avaliada = Avaliar(T(Antes, StatusAtividade.Criada), T(Dentro, StatusAtividade.Concluida));

        avaliada.Entra.Should().BeTrue();
        avaliada.SituacaoNoFim.Should().Be(StatusAtividade.Concluida);
        avaliada.ConcluidaEm.Should().Be(Dentro);
        avaliada.ConcluidaNoPeriodo.Should().BeTrue();
    }

    [Fact]
    public void Concluida_depois_do_fim_entra_sem_data()
    {
        var avaliada = Avaliar(
            T(Antes, StatusAtividade.Criada), T(Dentro, StatusAtividade.Feita), T(Depois, StatusAtividade.Concluida));

        avaliada.Entra.Should().BeTrue();
        avaliada.SituacaoNoFim.Should().Be(StatusAtividade.Feita);
        avaliada.ConcluidaEm.Should().BeNull();
        avaliada.ConcluidaNoPeriodo.Should().BeFalse();
    }

    [Fact]
    public void Cancelada_antes_nao_entra()
    {
        Avaliar(T(Antes, StatusAtividade.Criada), T(Antes.AddDays(1), StatusAtividade.Cancelada)).Entra.Should().BeFalse();
    }

    [Fact]
    public void Cancelada_dentro_entra()
    {
        var avaliada = Avaliar(T(Antes, StatusAtividade.Criada), T(Dentro, StatusAtividade.Cancelada));

        avaliada.Entra.Should().BeTrue();
        avaliada.SituacaoNoFim.Should().Be(StatusAtividade.Cancelada);
        avaliada.ConcluidaEm.Should().BeNull();
        avaliada.ConcluidaNoPeriodo.Should().BeFalse();
    }

    [Fact]
    public void Concluida_antes_e_reaberta_dentro_entra()
    {
        var avaliada = Avaliar(
            T(Antes, StatusAtividade.Criada), T(Antes.AddDays(1), StatusAtividade.Concluida), T(Dentro, StatusAtividade.Reaberta));

        avaliada.Entra.Should().BeTrue();
        avaliada.SituacaoNoFim.Should().Be(StatusAtividade.Reaberta);
        avaliada.ConcluidaEm.Should().BeNull();
    }

    [Fact]
    public void Concluida_antes_reaberta_e_concluida_de_novo_dentro_tem_a_data_da_ultima()
    {
        var avaliada = Avaliar(
            T(Antes, StatusAtividade.Criada), T(Antes.AddDays(1), StatusAtividade.Concluida),
            T(Dentro, StatusAtividade.Reaberta), T(Dentro.AddDays(1), StatusAtividade.Concluida));

        avaliada.Entra.Should().BeTrue();
        avaliada.ConcluidaEm.Should().Be(Dentro.AddDays(1));
        avaliada.ConcluidaNoPeriodo.Should().BeTrue();
    }

    [Fact]
    public void Suspensa_o_periodo_todo_entra()
    {
        var avaliada = Avaliar(T(Antes, StatusAtividade.Criada), T(Antes.AddDays(1), StatusAtividade.Suspensa));

        avaliada.Entra.Should().BeTrue();
        avaliada.SituacaoNoFim.Should().Be(StatusAtividade.Suspensa);
    }

    [Fact]
    public void Feita_e_concluida_no_mesmo_instante_seguem_a_ordem()
    {
        var instanteAntes = Antes.AddDays(3);
        var antes = AtividadeNoPeriodo.Avaliar(
            [new(Antes, 1, StatusAtividade.Criada), new(instanteAntes, 3, StatusAtividade.Feita), new(instanteAntes, 4, StatusAtividade.Concluida)],
            Inicio, Fim);
        antes.Entra.Should().BeFalse("a conclusão, de ordem maior, é a última antes do início");

        var dentro = AtividadeNoPeriodo.Avaliar(
            [new(Antes, 1, StatusAtividade.Criada), new(Dentro, 4, StatusAtividade.Concluida), new(Dentro, 3, StatusAtividade.Feita)],
            Inicio, Fim);
        dentro.Entra.Should().BeTrue();
        dentro.SituacaoNoFim.Should().Be(StatusAtividade.Concluida);
        dentro.ConcluidaEm.Should().Be(Dentro);
    }

    [Fact]
    public void Transicoes_fora_de_ordem_na_lista_sao_ordenadas()
    {
        var avaliada = AtividadeNoPeriodo.Avaliar(
            [new(Dentro, 3, StatusAtividade.Concluida), new(Antes, 1, StatusAtividade.Criada), new(Antes.AddDays(1), 2, StatusAtividade.EmAndamento)],
            Inicio, Fim);

        avaliada.Entra.Should().BeTrue();
        avaliada.CriadaEm.Should().Be(Antes);
        avaliada.SituacaoNoFim.Should().Be(StatusAtividade.Concluida);
        AtividadeNoPeriodo.SituacaoEm(
                [new(Dentro, 3, StatusAtividade.Concluida), new(Antes, 1, StatusAtividade.Criada)], Inicio)
            .Should().Be(StatusAtividade.Criada);
    }

    [Fact]
    public void Situacao_antes_da_primeira_transicao_e_nula()
    {
        AtividadeNoPeriodo.SituacaoEm([new(Dentro, 1, StatusAtividade.Criada)], Inicio).Should().BeNull();
        AtividadeNoPeriodo.SituacaoEm([new(Dentro, 1, StatusAtividade.Criada)], Dentro).Should().BeNull("o instante é exclusivo");
    }

    [Theory]
    [InlineData(StatusAtividade.Concluida, false)]
    [InlineData(StatusAtividade.Cancelada, false)]
    [InlineData(StatusAtividade.Suspensa, true)]
    [InlineData(StatusAtividade.Criada, true)]
    [InlineData(StatusAtividade.Reaberta, true)]
    public void Nao_encerrada(StatusAtividade status, bool esperado)
    {
        AtividadeNoPeriodo.NaoEncerrada(status).Should().Be(esperado);
    }

    [Fact]
    public void Sem_transicao_lanca_InvalidOperationException()
    {
        var avaliar = () => AtividadeNoPeriodo.Avaliar([], Inicio, Fim);

        avaliar.Should().Throw<InvalidOperationException>();
    }
}
