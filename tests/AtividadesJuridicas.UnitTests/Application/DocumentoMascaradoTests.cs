using AtividadesJuridicas.Application.Relatorios.Cliente;

namespace AtividadesJuridicas.UnitTests.Application;

/// <summary>A máscara do documento na versão para o cliente (spec do relatório do cliente, seção 5).</summary>
public class DocumentoMascaradoTests
{
    [Fact]
    public void Cpf_esconde_os_tres_primeiros_e_os_verificadores()
    {
        DocumentoMascarado.Cpf("28574196355").Should().Be("***.741.963-**");
    }

    [Fact]
    public void Cnpj_esconde_os_dois_primeiros_e_os_verificadores()
    {
        DocumentoMascarado.Cnpj("12345678000190").Should().Be("**.345.678/0001-**");
    }

    [Theory]
    [InlineData("285741963")]
    [InlineData("2857419635x")]
    public void Cpf_com_digitos_errados_lanca(string digitos)
    {
        var mascarar = () => DocumentoMascarado.Cpf(digitos);

        mascarar.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void Cnpj_com_digitos_errados_lanca()
    {
        var mascarar = () => DocumentoMascarado.Cnpj("1234567800019");

        mascarar.Should().Throw<ArgumentException>();
    }
}
