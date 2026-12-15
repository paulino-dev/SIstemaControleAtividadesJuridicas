using AtividadesJuridicas.Domain.Cadastros;
using AtividadesJuridicas.Domain.Comum;

namespace AtividadesJuridicas.UnitTests.Domain;

public class ProcessoConsultaTests
{
    private static readonly DateTime Agora = new(2026, 12, 14, 15, 0, 0, DateTimeKind.Utc);
    private static readonly DateOnly Dia = new(2026, 12, 14);
    private static readonly DateTime Consulta = new(2026, 12, 14, 12, 30, 0, DateTimeKind.Utc);

    private readonly Guid _processo = Guid.CreateVersion7();
    private readonly Guid _autor = Guid.CreateVersion7();
    private readonly Guid _corretor = Guid.CreateVersion7();

    private ProcessoConsulta Registrar(
        string texto = "Concluso para sentença.", DateTime? consultadaEm = null, DateOnly? movimentacao = null,
        DateOnly? dia = null, DateTime? agora = null) =>
        ProcessoConsulta.Registrar(_processo, _autor, consultadaEm ?? Consulta, movimentacao, dia ?? Dia, texto, agora ?? Agora);

    [Fact]
    public void Registrar_guarda_os_dados_e_comeca_na_versao_1()
    {
        var consulta = Registrar("  Concluso para sentença.\nAguardando.  ", movimentacao: new DateOnly(2026, 12, 10));

        consulta.ProcessoId.Should().Be(_processo);
        consulta.AutorId.Should().Be(_autor);
        consulta.RegistradaEm.Should().Be(Agora);
        consulta.ConsultadaEm.Should().Be(Consulta);
        consulta.UltimaMovimentacaoEm.Should().Be(new DateOnly(2026, 12, 10));
        consulta.Texto.Should().Be("Concluso para sentença.\nAguardando.");
        consulta.NumeroDaVersao.Should().Be(1);
        consulta.VersaoEscritaPor.Should().Be(_autor);
        consulta.VersaoEscritaEm.Should().Be(Agora);
        consulta.VersoesAnteriores.Should().BeEmpty();
    }

    [Fact]
    public void Registrar_trunca_a_consulta_ao_minuto()
    {
        var consulta = Registrar(consultadaEm: new DateTime(2026, 12, 14, 14, 37, 42, 123, DateTimeKind.Utc));

        consulta.ConsultadaEm.Should().Be(new DateTime(2026, 12, 14, 14, 37, 0, DateTimeKind.Utc));
        consulta.ConsultadaEm.Kind.Should().Be(DateTimeKind.Utc);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   \n ")]
    public void Registrar_recusa_texto_vazio(string texto)
    {
        var registrar = () => Registrar(texto);

        registrar.Should().Throw<ExcecaoDeDominio>().WithMessage("Escreva o andamento encontrado.");
    }

    [Fact]
    public void Registrar_aceita_4000_e_recusa_4001_caracteres()
    {
        Registrar(new string('a', ProcessoConsulta.TamanhoMaximoTexto)).Texto.Should().HaveLength(4000);

        var registrar = () => Registrar(new string('a', 4001));

        registrar.Should().Throw<ExcecaoDeDominio>().WithMessage("O andamento deve ter até 4.000 caracteres.");
    }

    [Fact]
    public void Registrar_recusa_consulta_futura()
    {
        Registrar(consultadaEm: Agora).ConsultadaEm.Should().Be(Agora);

        var registrar = () => Registrar(consultadaEm: Agora.AddMinutes(1));

        registrar.Should().Throw<ExcecaoDeDominio>().WithMessage("A data da consulta não pode estar no futuro.");
    }

    [Fact]
    public void Registrar_recusa_consulta_anterior_a_2000()
    {
        var registrar = () => Registrar(consultadaEm: new DateTime(1999, 12, 31, 23, 59, 0, DateTimeKind.Utc), dia: new DateOnly(1999, 12, 31));

        registrar.Should().Throw<ExcecaoDeDominio>().WithMessage("A data da consulta deve ser a partir do ano 2000.");
    }

    [Fact]
    public void Registrar_recusa_movimentacao_posterior_ao_dia_da_consulta()
    {
        Registrar(movimentacao: Dia).UltimaMovimentacaoEm.Should().Be(Dia);

        var registrar = () => Registrar(movimentacao: Dia.AddDays(1));

        registrar.Should().Throw<ExcecaoDeDominio>().WithMessage("A última movimentação não pode ser posterior à data da consulta.");
    }

    [Fact]
    public void Registrar_recusa_movimentacao_anterior_a_2000()
    {
        var registrar = () => Registrar(movimentacao: new DateOnly(1999, 12, 31));

        registrar.Should().Throw<ExcecaoDeDominio>().WithMessage("A data da última movimentação deve ser a partir do ano 2000.");
    }

    [Fact]
    public void Registrar_exige_utc()
    {
        var consultaLocal = () => Registrar(consultadaEm: DateTime.SpecifyKind(Consulta, DateTimeKind.Local));
        var agoraLocal = () => Registrar(agora: DateTime.SpecifyKind(Agora, DateTimeKind.Local));

        consultaLocal.Should().Throw<ArgumentException>();
        agoraLocal.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void Corrigir_sem_mudanca_devolve_false_e_nao_cria_versao()
    {
        var consulta = Registrar(movimentacao: new DateOnly(2026, 12, 10));

        var mudou = consulta.Corrigir(_corretor, Consulta.AddSeconds(42), new DateOnly(2026, 12, 10), Dia,
            "  Concluso para sentença.  ", Agora.AddHours(1));

        mudou.Should().BeFalse();
        consulta.NumeroDaVersao.Should().Be(1);
        consulta.VersaoEscritaPor.Should().Be(_autor);
        consulta.VersaoEscritaEm.Should().Be(Agora);
        consulta.VersoesAnteriores.Should().BeEmpty();
    }

    [Fact]
    public void Corrigir_guarda_a_versao_anterior_e_carimba_quem_corrigiu()
    {
        var consulta = Registrar(movimentacao: new DateOnly(2026, 12, 10));
        var depois = Agora.AddHours(2);

        var mudou = consulta.Corrigir(_corretor, Consulta.AddHours(-1), null, Dia, "Concluso para decisão.", depois);

        mudou.Should().BeTrue();
        var anterior = consulta.VersoesAnteriores.Should().ContainSingle().Subject;
        anterior.ConsultaId.Should().Be(consulta.Id);
        anterior.Numero.Should().Be(1);
        anterior.ConsultadaEm.Should().Be(Consulta);
        anterior.UltimaMovimentacaoEm.Should().Be(new DateOnly(2026, 12, 10));
        anterior.Texto.Should().Be("Concluso para sentença.");
        anterior.EscritaPor.Should().Be(_autor);
        anterior.EscritaEm.Should().Be(Agora);

        consulta.NumeroDaVersao.Should().Be(2);
        consulta.ConsultadaEm.Should().Be(Consulta.AddHours(-1));
        consulta.UltimaMovimentacaoEm.Should().BeNull();
        consulta.Texto.Should().Be("Concluso para decisão.");
        consulta.VersaoEscritaPor.Should().Be(_corretor);
        consulta.VersaoEscritaEm.Should().Be(depois);
        consulta.AutorId.Should().Be(_autor);
        consulta.RegistradaEm.Should().Be(Agora);
    }

    [Fact]
    public void Duas_correcoes_guardam_as_versoes_1_e_2()
    {
        var consulta = Registrar("Primeira.");

        consulta.Corrigir(_corretor, Consulta, null, Dia, "Segunda.", Agora.AddHours(1)).Should().BeTrue();
        consulta.Corrigir(_autor, Consulta, null, Dia, "Terceira.", Agora.AddHours(2)).Should().BeTrue();

        consulta.VersoesAnteriores.Select(v => (v.Numero, v.Texto, v.EscritaPor))
            .Should().BeEquivalentTo([(1, "Primeira.", _autor), (2, "Segunda.", _corretor)]);
        consulta.NumeroDaVersao.Should().Be(3);
        consulta.Texto.Should().Be("Terceira.");
    }

    [Fact]
    public void Corrigir_invalido_nao_altera_nada()
    {
        var consulta = Registrar();

        var corrigir = () => consulta.Corrigir(_corretor, Consulta.AddHours(-1), Dia.AddDays(1), Dia, "Outro texto.", Agora);

        corrigir.Should().Throw<ExcecaoDeDominio>();
        consulta.ConsultadaEm.Should().Be(Consulta);
        consulta.UltimaMovimentacaoEm.Should().BeNull();
        consulta.Texto.Should().Be("Concluso para sentença.");
        consulta.NumeroDaVersao.Should().Be(1);
        consulta.VersoesAnteriores.Should().BeEmpty();
    }
}
