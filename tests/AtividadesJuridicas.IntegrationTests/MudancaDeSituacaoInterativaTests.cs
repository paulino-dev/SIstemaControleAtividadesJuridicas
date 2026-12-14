using AtividadesJuridicas.Application.Atividades;
using AtividadesJuridicas.Application.Comum;
using AtividadesJuridicas.Application.Identidade;
using AtividadesJuridicas.Domain.Atividades;
using AtividadesJuridicas.Web.Components.Pages;
using AtividadesJuridicas.Web.Infra;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;

namespace AtividadesJuridicas.IntegrationTests;

/// <summary>As telas de suspender, retomar, cancelar e reativar a atividade.</summary>
public class MudancaDeSituacaoInterativaTests : TelaInterativa
{
    private static readonly Guid Id = Guid.Parse("0199a3f2-7c1e-7000-8000-0000000000a7");
    private static readonly Guid Beatriz = Guid.Parse("0199a3f2-7c1e-7000-8000-00000000b001");
    private static readonly DateOnly Entrega = new(2026, 10, 9);

    // Editar, DefinirResponsaveis, TrocarRevisor, ConcluirMinhaParte, AprovarOuDevolver, Reabrir, Excluir,
    // Suspender, Retomar, Cancelar, Reativar.
    private static readonly AcoesDaAtividade DaEmAndamento = new(true, true, true, false, false, false, true, true, false, true, false);
    private static readonly AcoesDaAtividade DaSuspensa = new(true, false, true, false, false, false, true, false, true, true, false);
    private static readonly AcoesDaAtividade DaCancelada = new(false, false, false, false, false, false, true, false, false, false, true);

    private static AtividadeDetalhe Atividade(
        StatusAtividade status, AcoesDaAtividade acoes, StatusAtividade? volta = null, bool comResponsavel = true,
        DateOnly? entrega = null) => new(
        Id, "Minuta de acordo trabalhista", "Redigir a minuta.", entrega ?? Entrega, status, false, null, null, null, null,
        null, null, null, TipoAutor.Usuario, "Diana Diretora", AtorDaDiretoria.Id, "Diana Diretora",
        comResponsavel ? [new ResponsavelDetalhe(Beatriz, "Beatriz Lins", false, null, null)] : [],
        [], acoes, 7u, 2, null, volta);

    private IRenderedComponent<ComBarraSuperior<T>> Tela<T>(AtividadeDetalhe detalhe) where T : IComponent
    {
        Despachante
            .Responde<ObterMeuAcesso, UsuarioAutenticado?>(AtorDaDiretoria)
            .Responde<ObterAtividade, Resultado<AtividadeDetalhe>>(Resultado<AtividadeDetalhe>.Ok(detalhe))
            .Responde<SuspenderAtividade, Resultado>(Resultado.Ok())
            .Responde<RetomarAtividade, Resultado>(Resultado.Ok())
            .Responde<CancelarAtividade, Resultado>(Resultado.Ok())
            .Responde<ReativarAtividade, Resultado>(Resultado.Ok());
        return Desenhar<ComBarraSuperior<T>>(p => p.AddUnmatched("Id", Id));
    }

    private IRenderedComponent<ComBarraSuperior<AtividadeRetomar>> Retomar(StatusAtividade volta = StatusAtividade.EmAndamento, bool comResponsavel = true) =>
        Tela<AtividadeRetomar>(Atividade(StatusAtividade.Suspensa, DaSuspensa, volta, comResponsavel));

    private IRenderedComponent<ComBarraSuperior<AtividadeReativar>> Reativar() =>
        Tela<AtividadeReativar>(Atividade(StatusAtividade.Cancelada, DaCancelada, StatusAtividade.Feita));

    private static void Escrever<T>(IRenderedComponent<T> tela, string motivo) where T : IComponent =>
        tela.Find("textarea.aj-campo").Change(motivo);

    private static void Enviar<T>(IRenderedComponent<T> tela) where T : IComponent => tela.Find("form#formulario-da-situacao").Submit();

    private string Destino => Services.GetRequiredService<NavigationManager>().Uri;

    private string? Recado => Services.GetRequiredService<Recados>().Retirar()?.Texto;

    private static string Data<T>(IRenderedComponent<T> tela) where T : IComponent => tela.Find("input[type=date]").GetAttribute("value") ?? "";

    private const string Alterada = "A atividade foi alterada por outra pessoa. Recarregue e tente novamente.";

    private const string AvisoDeDataPassada = "Esta data já passou: a atividade volta atrasada.";

    [Fact]
    public void Suspender_exige_motivo_e_volta_com_recado()
    {
        var tela = Tela<AtividadeSuspender>(Atividade(StatusAtividade.EmAndamento, DaEmAndamento));
        tela.Find("h1.aj-titulo").TextContent.Should().Be("Suspender atividade");
        tela.FindAll("button[type=submit]").Should().HaveCount(3).And.OnlyContain(b => b.TextContent == "Suspender");
        tela.FindAll("input[type=date]").Should().BeEmpty();
        tela.Markup.Should().NotContain("Volta para");

        Enviar(tela);

        tela.Markup.Should().Contain("Informe o motivo.");
        Despachante.Recebidas.OfType<SuspenderAtividade>().Should().BeEmpty();

        Escrever(tela, "  Aguardando documentos do cliente.  ");
        Enviar(tela);

        tela.WaitForAssertion(() => Destino.Should().EndWith($"/atividades/{Id}"));
        Despachante.Recebidas.OfType<SuspenderAtividade>().Should().ContainSingle()
            .Which.Should().Be(new SuspenderAtividade(Id, "Aguardando documentos do cliente."));
        Recado.Should().Be("Atividade suspensa.");
    }

    [Fact]
    public void Cancelar_atividade()
    {
        var tela = Tela<AtividadeCancelar>(Atividade(StatusAtividade.EmAndamento, DaEmAndamento));
        tela.Find("h1.aj-titulo").TextContent.Should().Be("Cancelar atividade");
        tela.FindAll("button[type=submit]").Should().HaveCount(3).And.OnlyContain(b => b.TextContent == "Cancelar atividade");

        Enviar(tela);
        tela.Markup.Should().Contain("Informe o motivo.");
        Escrever(tela, "O cliente desistiu da ação.");
        Enviar(tela);

        tela.WaitForAssertion(() => Destino.Should().EndWith($"/atividades/{Id}"));
        Despachante.Recebidas.OfType<CancelarAtividade>().Should().ContainSingle()
            .Which.Should().Be(new CancelarAtividade(Id, "O cliente desistiu da ação."));
        Recado.Should().Be("Atividade cancelada.");
    }

    [Fact]
    public void Retomar_mostra_volta_para_e_data_atual()
    {
        var tela = Retomar();

        tela.Find("h1.aj-titulo").TextContent.Should().Be("Retomar atividade");
        tela.Find("#volta-para").TextContent.Should().Be("Volta para: Em andamento");
        Data(tela).Should().Be("2026-10-09");
        tela.FindAll("button[type=submit]").Should().HaveCount(3).And.OnlyContain(b => b.TextContent == "Retomar");
    }

    // A volta para Criada sem responsáveis: o domínio aceita a data vazia e, com ela, apagaria a que a atividade tinha.
    // O campo vem preenchido com a data atual, como nas outras voltas.
    [Fact]
    public void Retomar_para_criada_sem_responsaveis_traz_a_data_preenchida()
    {
        var tela = Retomar(StatusAtividade.Criada, comResponsavel: false);

        tela.Find("#volta-para").TextContent.Should().Be("Volta para: Criada");
        Data(tela).Should().Be("2026-10-09");
        Enviar(tela);

        tela.WaitForAssertion(() => Despachante.Recebidas.OfType<RetomarAtividade>().Should().ContainSingle()
            .Which.DataEntrega.Should().Be(Entrega));
    }

    [Fact]
    public void Retomar_avisa_data_passada()
    {
        var tela = Retomar();

        tela.Find("input[type=date]").Change("2020-01-06");
        tela.Markup.Should().Contain(AvisoDeDataPassada);

        tela.Find("input[type=date]").Change("2099-01-05");
        tela.Markup.Should().NotContain(AvisoDeDataPassada);
    }

    [Fact]
    public void Retomar_sem_motivo_grava()
    {
        var tela = Retomar();
        tela.Find("input[type=date]").Change("2099-01-05");

        Enviar(tela);

        tela.WaitForAssertion(() => Destino.Should().EndWith($"/atividades/{Id}"));
        Despachante.Recebidas.OfType<RetomarAtividade>().Should().ContainSingle()
            .Which.Should().Be(new RetomarAtividade(Id, new DateOnly(2099, 1, 5), null, 7u));
        Recado.Should().Be("Atividade retomada.");
    }

    [Fact]
    public void Reativar_sem_motivo_recusa()
    {
        var tela = Reativar();
        tela.Find("h1.aj-titulo").TextContent.Should().Be("Reativar atividade");
        tela.Find("#volta-para").TextContent.Should().Be("Volta para: Feita");

        Enviar(tela);

        tela.Markup.Should().Contain("Informe o motivo.");
        Despachante.Recebidas.OfType<ReativarAtividade>().Should().BeEmpty();

        Escrever(tela, "O cliente retomou o pedido.");
        Enviar(tela);

        tela.WaitForAssertion(() => Destino.Should().EndWith($"/atividades/{Id}"));
        Despachante.Recebidas.OfType<ReativarAtividade>().Should().ContainSingle()
            .Which.Should().Be(new ReativarAtividade(Id, Entrega, "O cliente retomou o pedido.", 7u));
        Recado.Should().Be("Atividade reativada.");
    }

    [Fact]
    public void Retomar_com_versao_velha_mostra_conflito()
    {
        var tela = Retomar();
        Despachante.Responde<RetomarAtividade, Resultado>(Resultado.Falha(TipoErro.Conflito, Alterada));

        Enviar(tela);

        tela.WaitForAssertion(() => tela.Find("p.aj-aviso--erro").TextContent.Should().Contain(Alterada));
        Despachante.Recebidas.OfType<RetomarAtividade>().Should().ContainSingle().Which.VersaoEsperada.Should().Be(7u);
        Destino.Should().NotEndWith($"/atividades/{Id}");
    }

    [Fact]
    public void Acao_que_nao_vale_mais()
    {
        // Retomar uma atividade que já está em andamento.
        var tela = Tela<AtividadeRetomar>(Atividade(StatusAtividade.EmAndamento, DaEmAndamento));

        tela.Markup.Should().Contain("Esta atividade não permite mais essa ação.");
        tela.FindAll("form#formulario-da-situacao").Should().BeEmpty();
        tela.FindAll("button[type=submit]").Should().BeEmpty();
    }

    [Fact]
    public void Producao_ve_acesso_negado_sem_consultar_a_atividade()
    {
        Despachante.Responde<ObterMeuAcesso, UsuarioAutenticado?>(AtorDaProducao);

        var tela = Desenhar<ComBarraSuperior<AtividadeSuspender>>(p => p.AddUnmatched("Id", Id));

        tela.Markup.Should().Contain("Acesso negado.");
        Despachante.Recebidas.Should().ContainSingle().Which.Should().BeOfType<ObterMeuAcesso>();
    }

    [Fact]
    public void Cancelar_aberto_de_produtores_volta_para_a_ficha_com_a_origem()
    {
        var produtor = Guid.Parse("0199a3f2-7c1e-7000-8000-0000000000d1");
        Services.GetRequiredService<NavigationManager>().NavigateTo($"/atividades/{Id}/cancelar?de=produtores&produtor={produtor}");
        var tela = Tela<AtividadeCancelar>(Atividade(StatusAtividade.EmAndamento, DaEmAndamento));
        var ficha = $"/atividades/{Id}?de=produtores&produtor={produtor}";
        tela.FindAll("a.aj-botao").Where(a => a.TextContent == "Voltar").Should().HaveCount(3)
            .And.OnlyContain(a => a.GetAttribute("href") == ficha);
        Escrever(tela, "O cliente desistiu da ação.");

        Enviar(tela);

        tela.WaitForAssertion(() => Destino.Should().EndWith(ficha));
    }
}
