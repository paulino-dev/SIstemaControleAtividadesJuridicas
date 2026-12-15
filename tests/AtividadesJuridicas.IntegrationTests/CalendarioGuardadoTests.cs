using AtividadesJuridicas.Web.Components.Atividades;
using AtividadesJuridicas.Web.Infra;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;

namespace AtividadesJuridicas.IntegrationTests;

/// <summary>
/// O filtro do calendário de atividades guardado na conexão: continua enquanto se navega dentro da seção Atividades e
/// some ao sair dela. O clique no item "Atividades" do menu fica em <c>MainLayoutInterativoTests</c>.
/// </summary>
public class CalendarioGuardadoTests : TelaInterativa
{
    private static readonly Guid Id = Guid.Parse("0199a3f2-7c1e-7000-8000-0000000000a1");
    private static readonly FiltroDoCalendarioAplicado Filtro = new(null, true, PessoasDoCalendario.TodasAsPessoas, true);
    private static readonly PeriodoDoCalendario Periodo = PeriodoDoCalendario.Ler("semana", "2026-12-10", new DateOnly(2026, 12, 10));

    private NavigationManager Navegacao => Services.GetRequiredService<NavigationManager>();

    private CalendarioDeAtividadesGuardado Guardado => Services.GetRequiredService<CalendarioDeAtividadesGuardado>();

    private static readonly ListaGuardada Lista =
        new(FiltroDaLista.Nenhum with { SomenteUrgentes = true }, 2, "situacao=em-aberto&urgentes=sim");

    private void Guardar()
    {
        Guardado.Guardar(Filtro);
        Guardado.Guardar(Periodo);
        Guardado.Guardar(Lista);
    }

    [Fact]
    public void Fica_guardado_dentro_da_secao()
    {
        Guardar();

        foreach (var endereco in new[]
        {
            $"/atividades/{Id}?de=calendario", $"/atividades/{Id}/editar?de=calendario",
            $"/atividades/{Id}/devolver?de=calendario", "/atividades/nova?de=calendario", "/atividades",
            "/atividades/calendario?visao=mes",
        })
        {
            Navegacao.NavigateTo(endereco);
            Guardado.Filtro.Should().Be(Filtro, endereco);
            Guardado.Periodo.Should().Be(Periodo, endereco);
            Guardado.Lista.Should().Be(Lista, endereco);
        }
    }

    [Theory]
    [InlineData("/clientes")]
    [InlineData("/")]
    [InlineData("/atividadesx")]
    [InlineData("/agenda?de=atividades")]
    public void Sair_da_secao_apaga(string endereco)
    {
        Guardar();

        Navegacao.NavigateTo(endereco);

        Guardado.Filtro.Should().BeNull();
        Guardado.Periodo.Should().BeNull();
        Guardado.Lista.Should().BeNull();
    }

    [Fact]
    public void Limpar_apaga_tambem_a_lista()
    {
        Guardar();

        Guardado.Limpar();

        Guardado.Lista.Should().BeNull();
    }

    [Fact]
    public void Endereco_do_botao()
    {
        Guardado.Endereco.Should().Be("/atividades/calendario");

        Guardado.Guardar(Periodo);

        Guardado.Endereco.Should().Be("/atividades/calendario?visao=semana&data=2026-12-10");
    }
}
