using AtividadesJuridicas.Application.Agenda;
using AtividadesJuridicas.Application.Atividades;
using AtividadesJuridicas.Application.Cadastros;
using AtividadesJuridicas.Application.Solicitacoes;
using AtividadesJuridicas.Domain.Agenda;
using AtividadesJuridicas.Domain.Cadastros;
using AtividadesJuridicas.Domain.Solicitacoes;

namespace AtividadesJuridicas.UnitTests.Application;

/// <summary>
/// Os rótulos que o relatório do cliente usa e a tela já mostrava, na Application com os textos de hoje (spec do
/// relatório do cliente, seção 3).
/// </summary>
public class TextosDoRelatorioTests
{
    [Fact]
    public void Situacao_do_processo_tem_os_nomes_de_hoje()
    {
        Enum.GetValues<StatusProcesso>().Select(TextosDeProcesso.Situacao).Should().Equal(
            "Ativo", "Suspenso", "Arquivado", "Encerrado");
    }

    [Fact]
    public void Situacao_do_processo_no_plural()
    {
        Enum.GetValues<StatusProcesso>().Select(TextosDeProcesso.SituacaoNoPlural).Should().Equal(
            "Ativos", "Suspensos", "Arquivados", "Encerrados");
    }

    [Fact]
    public void Polo_tem_os_nomes_de_hoje()
    {
        Enum.GetValues<PoloProcessual>().Select(TextosDeProcesso.Polo).Should().Equal("Ativo", "Passivo", "Terceiro");
    }

    [Theory]
    [InlineData(null, "Sem número")]
    [InlineData("   ", "Sem número")]
    [InlineData("0001234-56.2026.8.06.0001", "0001234-56.2026.8.06.0001")]
    public void Numero_do_processo(string? numero, string esperado)
    {
        TextosDeProcesso.Numero(numero).Should().Be(esperado);
    }

    [Fact]
    public void Urgencia_tem_os_nomes_de_hoje()
    {
        Enum.GetValues<UrgenciaDaSolicitacao>().Select(TextosDeSolicitacao.Urgencia).Should().Equal("Baixa", "Média", "Alta");
    }

    [Fact]
    public void Situacao_da_solicitacao_para_o_cliente()
    {
        Enum.GetValues<SituacaoParaOCliente>().Select(TextosDeSolicitacao.ParaOCliente).Should().Equal(
            "Aguardando análise", "Cancelada", "Em andamento", "Concluída");
    }

    [Fact]
    public void Situacao_da_solicitacao_para_a_diretoria()
    {
        Enum.GetValues<SituacaoDaSolicitacao>().Select(TextosDeSolicitacao.ParaADiretoria).Should().Equal(
            "Aguardando", "Cancelada", "Distribuída");
    }

    [Fact]
    public void Andamento_tem_os_nomes_de_hoje()
    {
        Enum.GetValues<SituacaoDoAndamento>().Select(TextosDoAndamento.Da).Should().Equal(
            "Em andamento", "Concluída", "Cancelada");
    }

    [Fact]
    public void Tipo_de_evento_tem_os_nomes_de_hoje()
    {
        Enum.GetValues<TipoEvento>().Select(TextosDeAgenda.Tipo).Should().Equal("Audiência", "Reunião", "Prazo", "Outro");
    }
}
