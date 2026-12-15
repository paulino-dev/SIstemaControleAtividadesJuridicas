using AtividadesJuridicas.Web.Components.Pages;
using Bunit;
using Bunit.TestDoubles;
using Microsoft.Extensions.DependencyInjection;

namespace AtividadesJuridicas.IntegrationTests;

/// <summary>
/// O endereço antigo da tela de responsáveis: a escolha passou para o quadro da ficha, e o endereço só leva a ela,
/// substituindo a entrada no histórico (o voltar do navegador não cai de novo no redirecionamento).
/// </summary>
public class AtividadeResponsaveisInterativosTests : TelaInterativa
{
    private static readonly Guid Id = Guid.Parse("0199a3f2-7c1e-7000-8000-0000000000a1");
    private static readonly Guid Produtor = Guid.Parse("0199a3f2-7c1e-7000-8000-0000000000d1");

    private BunitNavigationManager Navegacao => Services.GetRequiredService<BunitNavigationManager>();

    [Fact]
    public void Redireciona_para_a_ficha_substituindo_o_historico()
    {
        Navegacao.NavigateTo($"/atividades/{Id}/responsaveis");

        Desenhar<AtividadeResponsaveis>(p => p.Add(x => x.Id, Id));

        var destino = Navegacao.History.First();
        destino.Uri.Should().Be($"/atividades/{Id}");
        destino.Options.ReplaceHistoryEntry.Should().BeTrue();
        Despachante.Recebidas.Should().BeEmpty();
    }

    [Fact]
    public void Redireciona_com_a_origem_de_produtores_e_o_mes()
    {
        Navegacao.NavigateTo($"/atividades/{Id}/responsaveis?de=produtores&produtor={Produtor}&mes=2026-10");

        Desenhar<AtividadeResponsaveis>(p => p.Add(x => x.Id, Id));

        Navegacao.History.First().Uri.Should().Be($"/atividades/{Id}?de=produtores&produtor={Produtor}&mes=2026-10");
    }

    [Fact]
    public void Redireciona_com_a_origem_do_calendario_e_o_periodo()
    {
        Navegacao.NavigateTo($"/atividades/{Id}/responsaveis?de=calendario&visao=semana&data=2026-12-10");

        Desenhar<AtividadeResponsaveis>(p => p.Add(x => x.Id, Id));

        Navegacao.History.First().Uri.Should().Be($"/atividades/{Id}?de=calendario&visao=semana&data=2026-12-10");
    }

    [Fact]
    public void Redireciona_do_calendario_descartando_a_data_invalida()
    {
        Navegacao.NavigateTo($"/atividades/{Id}/responsaveis?de=calendario&visao=mes&data=lixo");

        Desenhar<AtividadeResponsaveis>(p => p.Add(x => x.Id, Id));

        Navegacao.History.First().Uri.Should().Be($"/atividades/{Id}?de=calendario&visao=mes");
    }
}
