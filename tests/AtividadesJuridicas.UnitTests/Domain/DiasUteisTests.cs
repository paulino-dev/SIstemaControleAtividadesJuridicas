using AtividadesJuridicas.Domain.Comum;

namespace AtividadesJuridicas.UnitTests.Domain;

public class DiasUteisTests
{
    private static readonly DiasUteis SoNacionais = new(null);

    private static DateOnly D(int ano, int mes, int dia) => new(ano, mes, dia);

    [Theory]
    [InlineData(1, 1)]
    [InlineData(4, 21)]
    [InlineData(5, 1)]
    [InlineData(9, 7)]
    [InlineData(10, 12)]
    [InlineData(11, 2)]
    [InlineData(11, 15)]
    [InlineData(11, 20)]
    [InlineData(12, 25)]
    public void Feriados_fixos_nao_sao_uteis(int mes, int dia)
    {
        SoNacionais.EhDiaUtil(D(2026, mes, dia)).Should().BeFalse();
        SoNacionais.EhDiaUtil(D(2027, mes, dia)).Should().BeFalse();
    }

    [Theory]
    // 2026: Páscoa em 5/4.
    [InlineData(2026, 2, 16)]
    [InlineData(2026, 2, 17)]
    [InlineData(2026, 4, 3)]
    [InlineData(2026, 6, 4)]
    // 2027: Páscoa em 28/3.
    [InlineData(2027, 2, 8)]
    [InlineData(2027, 2, 9)]
    [InlineData(2027, 3, 26)]
    [InlineData(2027, 5, 27)]
    public void Moveis_calculados_pela_Pascoa(int ano, int mes, int dia) =>
        SoNacionais.EhDiaUtil(D(ano, mes, dia)).Should().BeFalse();

    [Fact]
    public void Dia_de_semana_comum_e_util_e_fim_de_semana_nao()
    {
        SoNacionais.EhDiaUtil(D(2026, 12, 17)).Should().BeTrue("quinta-feira sem feriado");
        SoNacionais.EhDiaUtil(D(2026, 2, 18)).Should().BeTrue("quarta-feira de cinzas não entra");
        SoNacionais.EhDiaUtil(D(2026, 12, 19)).Should().BeFalse("sábado");
        SoNacionais.EhDiaUtil(D(2026, 12, 20)).Should().BeFalse("domingo");
    }

    [Theory]
    [InlineData("2026-12-18", "2026-12-21")] // sexta → segunda
    [InlineData("2026-12-19", "2026-12-21")] // sábado → segunda
    [InlineData("2026-12-17", "2026-12-18")] // quinta → sexta
    [InlineData("2026-12-31", "2027-01-04")] // quinta, com 1º/1 na sexta → segunda
    [InlineData("2027-04-20", "2027-04-22")] // terça, com 21/4 na quarta → quinta
    [InlineData("2026-12-24", "2026-12-28")] // quinta, com 25/12 na sexta → segunda
    public void Proximo_dia_util_e_estritamente_depois(string de, string esperado) =>
        SoNacionais.ProximoDiaUtil(DateOnly.Parse(de)).Should().Be(DateOnly.Parse(esperado));

    [Fact]
    public void Formatos_da_configuracao()
    {
        var dias = new DiasUteis(["12-24", "2027-01-25", "2026-12-28/2026-12-30"]);

        dias.EhDiaUtil(D(2026, 12, 24)).Should().BeFalse("MM-DD vale todo ano");
        dias.EhDiaUtil(D(2027, 12, 24)).Should().BeFalse("MM-DD vale todo ano");
        dias.EhDiaUtil(D(2027, 1, 25)).Should().BeFalse("o dia do ano informado");
        dias.EhDiaUtil(D(2028, 1, 25)).Should().BeTrue("AAAA-MM-DD só vale no ano dele");
        dias.EhDiaUtil(D(2026, 12, 28)).Should().BeFalse("ponta inicial do intervalo");
        dias.EhDiaUtil(D(2026, 12, 29)).Should().BeFalse("meio do intervalo");
        dias.EhDiaUtil(D(2026, 12, 30)).Should().BeFalse("ponta final do intervalo");
        dias.EhDiaUtil(D(2026, 12, 31)).Should().BeTrue("depois do intervalo");
        dias.ProximoDiaUtil(D(2026, 12, 23)).Should().Be(D(2026, 12, 31));
    }

    [Fact]
    public void Configuracao_tolerante_a_repeticao_e_sobreposicao()
    {
        var dias = new DiasUteis([" 12-24 ", "12-24", "2026-12-21/2026-12-23", "2026-12-22/2026-12-23", "2026-12-28/2026-12-28", "12-25"]);

        dias.EhDiaUtil(D(2026, 12, 21)).Should().BeFalse();
        dias.EhDiaUtil(D(2026, 12, 24)).Should().BeFalse();
        dias.EhDiaUtil(D(2026, 12, 28)).Should().BeFalse("intervalo de um dia");
        dias.EhDiaUtil(D(2026, 12, 29)).Should().BeTrue();
    }

    [Theory]
    [InlineData("24/12")]
    [InlineData("2026-02-30")]
    [InlineData("02-30")]
    [InlineData("2027-01-06/2026-12-20")]
    [InlineData("2026-12-20/")]
    [InlineData("")]
    [InlineData("natal")]
    public void Entrada_invalida_e_recusada_com_a_entrada_na_mensagem(string entrada)
    {
        var criar = () => new DiasUteis([entrada]);

        criar.Should().Throw<ArgumentException>().Which.Message.Should().Contain($"\"{entrada}\"");
    }

    [Fact]
    public void Vinte_e_nove_de_fevereiro_anual_vale_nos_bissextos()
    {
        var dias = new DiasUteis(["02-29"]);

        dias.EhDiaUtil(D(2028, 2, 29)).Should().BeFalse();
    }
}
