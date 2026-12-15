using System.Globalization;
using AtividadesJuridicas.Application.Atividades;
using AtividadesJuridicas.Domain.Atividades;
using AtividadesJuridicas.Web.Components.Atividades;

namespace AtividadesJuridicas.IntegrationTests;

/// <summary>
/// A lógica do calendário de atividades, sem tela: o período lido do endereço, o filtro de pessoas e os textos. Hoje é
/// quinta-feira, 10/12/2026.
/// </summary>
public class CalendarioPuroTests
{
    private static readonly DateOnly Hoje = new(2026, 12, 10);
    private static readonly Guid Eu = Guid.NewGuid();
    private static readonly Guid Jonas = Guid.NewGuid();
    private static readonly Guid Inativa = Guid.NewGuid();
    private static readonly Guid Davi = Guid.NewGuid();
    private static readonly Guid[] Equipe = [Eu, Jonas, Inativa, Davi];

    private static readonly IReadOnlyDictionary<Guid, string> Nomes = new Dictionary<Guid, string>
    {
        [Eu] = "Raissa Araújo", [Jonas] = "Jonas Silva", [Inativa] = "Paula Antiga", [Davi] = "Davi Diretor",
    };

    private static DateOnly D(string data) => DateOnly.ParseExact(data, "yyyy-MM-dd", CultureInfo.InvariantCulture);

    private static AtividadeNoCalendario Atividade(
        StatusAtividade status = StatusAtividade.EmAndamento, bool atrasada = false, bool somenteRevisao = false) =>
        new(Guid.NewGuid(), "Contestação", status, Hoje, atrasada, somenteRevisao, null, null, [], null);

    // ---- Período ----

    [Fact]
    public void Ler_sem_visao_e_mes()
    {
        var periodo = PeriodoDoCalendario.Ler(null, null, Hoje);

        periodo.Visao.Should().BeNull();
        periodo.Efetiva.Should().Be(VisaoDoCalendario.Mes);
        periodo.InicioDaConsulta.Should().Be(D("2026-11-30"));
        periodo.FimDaConsulta.Should().Be(D("2027-01-04"));
        periodo.SemanasDoMes.Should().HaveCount(35);
        periodo.Consulta.Should().BeEmpty();
    }

    [Fact]
    public void Semana_consulta_os_sete_dias()
    {
        var periodo = PeriodoDoCalendario.Ler("semana", "2026-12-10", Hoje);

        periodo.Efetiva.Should().Be(VisaoDoCalendario.Semana);
        periodo.InicioDaConsulta.Should().Be(D("2026-12-07"));
        periodo.FimDaConsulta.Should().Be(D("2026-12-14"));
    }

    [Theory]
    [InlineData("dia")]
    [InlineData("xyz")]
    [InlineData("Mes")]
    public void Ler_dia_ou_desconhecida_vira_sem_visao(string visao) =>
        PeriodoDoCalendario.Ler(visao, null, Hoje).Visao.Should().BeNull();

    [Theory]
    [InlineData("2026-13-40")]
    [InlineData("1999-01-01")]
    [InlineData("10/12/2026")]
    public void Data_invalida_vira_hoje(string data)
    {
        var periodo = PeriodoDoCalendario.Ler("mes", data, Hoje);

        periodo.Data.Should().Be(Hoje);
        periodo.DataNoEndereco.Should().BeFalse();
    }

    [Fact]
    public void Semana_cruza_meses()
    {
        var periodo = PeriodoDoCalendario.Ler("semana", "2026-12-31", Hoje);

        periodo.Semana.Should().Equal(Enumerable.Range(0, 7).Select(i => D("2026-12-28").AddDays(i)));
        periodo.NoMes(D("2027-01-01")).Should().BeFalse();
        periodo.NoMes(D("2026-12-01")).Should().BeTrue();
    }

    [Fact]
    public void Andar()
    {
        var mes = PeriodoDoCalendario.Ler("mes", "2026-01-31", Hoje);
        mes.Proximo().Data.Should().Be(D("2026-02-28"));
        mes.Anterior().Data.Should().Be(D("2025-12-31"));

        var semana = PeriodoDoCalendario.Ler("semana", "2026-12-10", Hoje);
        semana.Proximo().Data.Should().Be(D("2026-12-17"));
        semana.Anterior().Data.Should().Be(D("2026-12-03"));

        // Sem visão, anda de mês em mês, como a visão que aparece.
        PeriodoDoCalendario.Ler(null, null, Hoje).Proximo().Data.Should().Be(D("2027-01-10"));
        PeriodoDoCalendario.Ler(null, null, Hoje).ParaHoje(D("2026-12-01")).Endereco
            .Should().Be("/atividades/calendario?data=2026-12-01");
    }

    [Theory]
    [InlineData("dia", "2026-12-10", "?data=2026-12-10")]
    [InlineData("mes", "lixo", "?visao=mes")]
    [InlineData("semana", "2026-12-10", "?visao=semana&data=2026-12-10")]
    [InlineData(null, null, "")]
    public void ConsultaDeOrigem_descarta_so_o_invalido(string? visao, string? data, string esperada) =>
        PeriodoDoCalendario.ConsultaDeOrigem(visao, data).Should().Be(esperada);

    [Fact]
    public void Endereco()
    {
        PeriodoDoCalendario.Ler("semana", "2026-12-10", Hoje).Endereco
            .Should().Be("/atividades/calendario?visao=semana&data=2026-12-10");
        PeriodoDoCalendario.Ler(null, null, Hoje).ComVisao(VisaoDoCalendario.Semana).Endereco
            .Should().Be("/atividades/calendario?visao=semana");
        PeriodoDoCalendario.Ler(null, null, Hoje).ComData(D("2026-12-03")).Endereco
            .Should().Be("/atividades/calendario?data=2026-12-03");
    }

    // ---- Pessoas ----

    [Fact]
    public void Minhas_e_Todas_sao_diferentes_com_um_usuario_so()
    {
        PessoasDoCalendario.Minhas(Eu).ParaConsulta.Should().Equal(Eu);
        PessoasDoCalendario.TodasAsPessoas.ParaConsulta.Should().BeNull();
        PessoasDoCalendario.Minhas(Eu).EhMinhas(Eu).Should().BeTrue();
        PessoasDoCalendario.TodasAsPessoas.EhMinhas(Eu).Should().BeFalse();
    }

    [Fact]
    public void Todas_mostra_tudo_marcado()
    {
        var todas = PessoasDoCalendario.TodasAsPessoas;

        todas.EstaMarcada(Jonas).Should().BeTrue();
        todas.SemResponsavelMarcado.Should().BeTrue();
        todas.Vazia.Should().BeFalse();
    }

    [Fact]
    public void Desmarcar_em_Todas_sai_de_Todas()
    {
        var depois = PessoasDoCalendario.TodasAsPessoas.Marcar(Jonas, false, Equipe);

        depois.Todas.Should().BeFalse();
        depois.Marcadas.Should().BeEquivalentTo([Eu, Inativa, Davi]);
        depois.SemResponsavel.Should().BeTrue();
        depois.EstaMarcada(Jonas).Should().BeFalse();
    }

    [Fact]
    public void Desmarcar_sem_responsavel_em_Todas_sai_de_Todas()
    {
        var depois = PessoasDoCalendario.TodasAsPessoas.MarcarSemResponsavel(false, Equipe);

        depois.Todas.Should().BeFalse();
        depois.Marcadas.Should().BeEquivalentTo(Equipe);
        depois.SemResponsavel.Should().BeFalse();
    }

    [Fact]
    public void Marcar_todas_a_mao_nao_volta_a_Todas()
    {
        var depois = PessoasDoCalendario.Minhas(Eu)
            .Marcar(Jonas, true, Equipe).Marcar(Inativa, true, Equipe).Marcar(Davi, true, Equipe)
            .MarcarSemResponsavel(true, Equipe);

        depois.Todas.Should().BeFalse();
        depois.ParaConsulta.Should().BeEquivalentTo(Equipe);
        depois.SemResponsavel.Should().BeTrue();
    }

    [Fact]
    public void Vazia()
    {
        var vazia = PessoasDoCalendario.Minhas(Eu).Marcar(Eu, false, Equipe);

        vazia.Vazia.Should().BeTrue();
        vazia.MarcarSemResponsavel(true, Equipe).Vazia.Should().BeFalse();
        vazia.MarcarSemResponsavel(true, Equipe).ParaConsulta.Should().BeEmpty();
    }

    public static TheoryData<string, string> CasosDoResumo => new()
    {
        { "todas", "Todas" },
        { "minhas", "Minhas" },
        { "jonas", "Jonas Silva" },
        { "sem-responsavel", "Sem responsável" },
        { "todas-menos-jonas", "Todas menos Jonas Silva" },
        { "duas-e-sem", "2 pessoas e sem responsável" },
        { "eu-e-sem", "1 pessoa e sem responsável" },
        { "duas", "2 pessoas" },
    };

    [Theory]
    [MemberData(nameof(CasosDoResumo))]
    public void Resumo(string caso, string esperado)
    {
        var nenhuma = PessoasDoCalendario.Minhas(Eu).Marcar(Eu, false, Equipe);
        var pessoas = caso switch
        {
            "todas" => PessoasDoCalendario.TodasAsPessoas,
            "minhas" => PessoasDoCalendario.Minhas(Eu),
            "jonas" => nenhuma.Marcar(Jonas, true, Equipe),
            "sem-responsavel" => nenhuma.MarcarSemResponsavel(true, Equipe),
            "todas-menos-jonas" => PessoasDoCalendario.TodasAsPessoas.Marcar(Jonas, false, Equipe),
            "duas-e-sem" => nenhuma.Marcar(Jonas, true, Equipe).Marcar(Inativa, true, Equipe).MarcarSemResponsavel(true, Equipe),
            "eu-e-sem" => PessoasDoCalendario.Minhas(Eu).MarcarSemResponsavel(true, Equipe),
            _ => nenhuma.Marcar(Jonas, true, Equipe).Marcar(Inativa, true, Equipe),
        };

        pessoas.Resumo(Eu, Nomes).Should().Be(esperado);
    }

    // ---- Textos ----

    [Fact]
    public void ResumoDoFiltro()
    {
        RotulosDoCalendario.ResumoDoFiltro("Minhas", RotulosDoCalendario.Area(null, false), false)
            .Should().Be("Pessoas: Minhas · Todas as áreas · Só em aberto");
        RotulosDoCalendario.ResumoDoFiltro(null, RotulosDoCalendario.Area("Trabalhista", false), true)
            .Should().Be("Área: Trabalhista · Com encerradas e suspensas");
        RotulosDoCalendario.Area(null, true).Should().Be("Sem área");
    }

    [Fact]
    public void ParaLeitor()
    {
        RotulosDoCalendario.ParaLeitor(Atividade(atrasada: true, somenteRevisao: true))
            .Should().Be("Em andamento, atrasada, revisão, ");
        RotulosDoCalendario.ParaLeitor(Atividade(StatusAtividade.Concluida)).Should().Be("Concluída, ");
    }

    [Fact]
    public void SufixoDaSituacao()
    {
        RotulosDoCalendario.SufixoDaSituacao(Atividade(atrasada: true)).Should().Be("atrasada");
        RotulosDoCalendario.SufixoDaSituacao(Atividade()).Should().Be("andamento");
        RotulosDoCalendario.SufixoDaSituacao(Atividade(StatusAtividade.Concluida)).Should().Be("concluida");
    }

    [Fact]
    public void RotuloDoMais_e_total()
    {
        RotulosDoCalendario.RotuloDoMais(Hoje, 1).Should().Be("Mais 1 atividade em quinta-feira, 10/12/2026");
        RotulosDoCalendario.RotuloDoMais(Hoje, 2).Should().Be("Mais 2 atividades em quinta-feira, 10/12/2026");
        RotulosDoCalendario.TotalDeAtividades(3).Should().Be("3 atividades");
    }

    // ---- A origem "calendario" das telas da atividade ----

    [Fact]
    public void Origem_do_calendario()
    {
        OrigemDaAtividade.Consulta("calendario", null, null, "semana", "2026-12-10")
            .Should().Be("?de=calendario&visao=semana&data=2026-12-10");
        OrigemDaAtividade.Voltar("calendario", null, null, "semana", "2026-12-10")
            .Should().Be(("/atividades/calendario?visao=semana&data=2026-12-10", "Calendário"));
        OrigemDaAtividade.Ficha(Eu, "calendario", null, null, "mes", "2026-12-10")
            .Should().Be($"/atividades/{Eu}?de=calendario&visao=mes&data=2026-12-10");
        OrigemDaAtividade.DoCalendario("calendario").Should().BeTrue();
        OrigemDaAtividade.DoCalendario("produtores").Should().BeFalse();
        OrigemDaAtividade.DoCalendario(null).Should().BeFalse();
    }

    [Fact]
    public void Origem_descarta_so_o_invalido()
    {
        OrigemDaAtividade.Consulta("calendario", null, null, "dia", "lixo").Should().Be("?de=calendario");
        OrigemDaAtividade.Voltar("calendario", null, null, "dia", "lixo").Should().Be(("/atividades/calendario", "Calendário"));
        OrigemDaAtividade.Consulta("calendario", null, null, "dia", "2026-12-10").Should().Be("?de=calendario&data=2026-12-10");
        OrigemDaAtividade.Consulta("calendario", null, null, "mes", "lixo").Should().Be("?de=calendario&visao=mes");
    }

    [Fact]
    public void Origem_de_produtores_nao_muda()
    {
        var produtor = Guid.NewGuid();

        OrigemDaAtividade.Consulta("produtores", produtor.ToString(), "2026-11", "semana", "2026-12-10")
            .Should().Be($"?de=produtores&produtor={produtor}&mes=2026-11");
        OrigemDaAtividade.Voltar("produtores", produtor.ToString(), "2026-11").Origem.Should().Be("Produtor");
        OrigemDaAtividade.Voltar("produtores", "lixo", null).Should().Be(("/produtores", "Produtores"));
    }

    [Fact]
    public void Sem_origem_nada_muda_na_consulta()
    {
        OrigemDaAtividade.Consulta(null, null, null).Should().BeEmpty();
        OrigemDaAtividade.Consulta(null, null, null, "mes", "2026-12-10").Should().BeEmpty();
        OrigemDaAtividade.Voltar(null, null, null).Should().Be(("/atividades", "Atividades"));
    }
}
