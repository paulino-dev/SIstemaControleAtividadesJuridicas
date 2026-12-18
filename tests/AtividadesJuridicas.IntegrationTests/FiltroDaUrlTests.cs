using AtividadesJuridicas.Application.Atividades;
using AtividadesJuridicas.Domain.Atividades;
using AtividadesJuridicas.Web.Components.Atividades;

namespace AtividadesJuridicas.IntegrationTests;

/// <summary>O endereço da lista de atividades e o filtro que ele aplica, nos dois sentidos (issue #12).</summary>
public class FiltroDaUrlTests
{
    private static readonly Guid Jonas = Guid.Parse("0199a3f2-7c1e-7000-8000-0000000000a1");

    /// <summary>Os quatro parâmetros de um endereço montado por <see cref="FiltroDaUrl.Endereco"/>.</summary>
    private static (string? Situacao, string? Prazo, string? Urgentes, string? Minhas) Parametros(string endereco)
    {
        var consulta = endereco.Contains('?') ? endereco[(endereco.IndexOf('?') + 1)..] : "";
        var pares = consulta.Split('&', StringSplitOptions.RemoveEmptyEntries)
            .Select(p => p.Split('=')).ToDictionary(p => p[0], p => p[1]);
        return (pares.GetValueOrDefault("situacao"), pares.GetValueOrDefault("prazo"), pares.GetValueOrDefault("urgentes"),
            pares.GetValueOrDefault("minhas"));
    }

    public static TheoryData<QuadroDeAtividades, bool> Quadros()
    {
        var dados = new TheoryData<QuadroDeAtividades, bool>();
        foreach (var quadro in MapaDosQuadros.Todos)
        {
            dados.Add(quadro, false);
            dados.Add(quadro, true);
        }
        return dados;
    }

    [Theory]
    [MemberData(nameof(Quadros))]
    public void Ida_e_volta_de_cada_quadro(QuadroDeAtividades quadro, bool minhas)
    {
        var consulta = MapaDosQuadros.Consulta(quadro, minhas);
        var (situacao, prazo, urgentes, comMinhas) = Parametros(FiltroDaUrl.Endereco(consulta));

        FiltroDaUrl.Ler(situacao, prazo, urgentes, comMinhas).Consulta(1).Should().Be(consulta);
    }

    [Fact]
    public void Enderecos_exatos()
    {
        FiltroDaUrl.Endereco(MapaDosQuadros.Consulta(QuadroDeAtividades.EmAberto, false))
            .Should().Be("/atividades?situacao=em-aberto");
        FiltroDaUrl.Endereco(MapaDosQuadros.Consulta(QuadroDeAtividades.EmAbertoUrgentes, false))
            .Should().Be("/atividades?situacao=em-aberto&urgentes=sim");
        FiltroDaUrl.Endereco(MapaDosQuadros.Consulta(QuadroDeAtividades.PrazoHoje, true))
            .Should().Be("/atividades?prazo=hoje&minhas=sim");
        FiltroDaUrl.Endereco(MapaDosQuadros.Consulta(QuadroDeAtividades.Atrasadas, true))
            .Should().Be("/atividades?prazo=atrasadas&minhas=sim");
        FiltroDaUrl.Endereco(MapaDosQuadros.Consulta(QuadroDeAtividades.PendentesDeConclusao, false))
            .Should().Be("/atividades?situacao=pendentes-de-conclusao");
        FiltroDaUrl.Endereco(new ListarAtividades()).Should().Be("/atividades");
    }

    [Fact]
    public void Valor_desconhecido_e_ausente()
    {
        FiltroDaUrl.Ler("xyz", "ontem", "talvez", "nao").Should().Be(FiltroDaLista.Nenhum);
        FiltroDaUrl.Chave("xyz", "ontem", "talvez", "nao").Should().BeEmpty();
    }

    [Fact]
    public void Chave_normaliza_a_ordem_e_ignora_o_desconhecido()
    {
        FiltroDaUrl.Chave("em-aberto", null, "sim", null).Should().Be("situacao=em-aberto&urgentes=sim");
        FiltroDaUrl.Chave("em-aberto", "ontem", "sim", "talvez").Should().Be("situacao=em-aberto&urgentes=sim");
        FiltroDaUrl.Chave(null, "hoje", null, "sim").Should().Be("prazo=hoje&minhas=sim");
    }

    [Fact]
    public void Ler_aplica_os_quatro()
    {
        FiltroDaUrl.Ler("pendentes-de-conclusao", "hoje", "sim", "sim").Should().Be(FiltroDaLista.Nenhum with
        {
            Situacao = FiltroDeSituacao.Pendentes, Prazo = PrazoDoFiltro.Hoje, SomenteUrgentes = true, SomenteMinhas = true,
        });
        FiltroDaUrl.Ler("feita", null, null, null).Situacao.Should().Be(FiltroDeSituacao.De(StatusAtividade.Feita));
    }

    [Fact]
    public void Todas_so_sem_filtro_do_painel()
    {
        FiltroDaLista.Nenhum.TemFiltroDoPainel.Should().BeFalse();
        (FiltroDaLista.Nenhum with { Busca = "contrato" }).TemFiltroDoPainel.Should().BeFalse();
        (FiltroDaLista.Nenhum with { Busca = "contrato" }).TemAlgumFiltro.Should().BeTrue();
        (FiltroDaLista.Nenhum with { SomenteUrgentes = true }).TemFiltroDoPainel.Should().BeTrue();
        (FiltroDaLista.Nenhum with { SomenteMinhas = true }).TemFiltroDoPainel.Should().BeTrue();
        (FiltroDaLista.Nenhum with { RevisorId = Jonas }).TemFiltroDoPainel.Should().BeTrue();
        (FiltroDaLista.Nenhum with { Prazo = PrazoDoFiltro.Hoje }).TemFiltroDoPainel.Should().BeTrue();
    }

    [Fact]
    public void Linha_de_filtros_aplicados()
    {
        string? Nome(Guid id) => id == Jonas ? "Jonas Silva" : null;

        TextosDeAtividade.FiltrosAplicados(12, FiltroDaLista.Nenhum with
        {
            Situacao = FiltroDeSituacao.Aberto, SomenteUrgentes = true, SomenteMinhas = true,
        }, Nome).Should().Be("12 atividades · Em aberto · Só urgentes · Só as minhas");
        TextosDeAtividade.FiltrosAplicados(3, FiltroDaLista.Nenhum with { Prazo = PrazoDoFiltro.Atrasadas, ResponsavelId = Jonas }, Nome)
            .Should().Be("3 atividades · Prazo: Atrasadas · Responsável: Jonas Silva");
        TextosDeAtividade.FiltrosAplicados(1, FiltroDaLista.Nenhum with { Busca = " contrato " }, Nome)
            .Should().Be("1 atividade · Busca: “contrato”");
        TextosDeAtividade.FiltrosAplicados(0, FiltroDaLista.Nenhum with { Prazo = PrazoDoFiltro.Hoje, RevisorId = Guid.Empty }, Nome)
            .Should().Be("0 atividades · Prazo: Vence hoje · Revisor: —");
    }
}
