using AngleSharp.Dom;
using AtividadesJuridicas.Application.Atividades;
using AtividadesJuridicas.Application.Comum;
using AtividadesJuridicas.Application.Documentos;
using AtividadesJuridicas.Application.Identidade;
using AtividadesJuridicas.Domain.Atividades;
using AtividadesJuridicas.Web.Components.Pages;
using Bunit;
using Microsoft.AspNetCore.Components;
using AtividadesJuridicas.Web.Components.Layout;
using AtividadesJuridicas.Web.Infra;
using Microsoft.Extensions.DependencyInjection;

namespace AtividadesJuridicas.IntegrationTests;

/// <summary>
/// Suspender, retomar, cancelar e reativar a atividade pelo diálogo que abre sobre a ficha (princípio 1 de
/// docs/principios-da-aplicacao.md). O diálogo em si (o showModal, o foco preso) é conferido em
/// <see cref="DialogoInterativoTests"/> e no navegador.
/// </summary>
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
        uint versao = 7u) => new(
        Id, "Minuta de acordo trabalhista", "Redigir a minuta.", Entrega, status, false, null, null, null, null,
        null, null, null, TipoAutor.Usuario, "Diana Diretora", AtorDaDiretoria.Id, "Diana Diretora",
        comResponsavel ? [new ResponsavelDetalhe(Beatriz, "Beatriz Lins", false, null, null)] : [],
        [], acoes, versao, 2, null, volta);

    // Quem abre a ficha (a Produção, num teste).
    private UsuarioAutenticado _ator = AtorDaDiretoria;

    /// <summary>A ficha com a atividade de cada leitura (a primeira, e as releituras depois de gravar).</summary>
    private IRenderedComponent<ComBarraSuperior<AtividadeFicha>> Ficha(params AtividadeDetalhe[] leituras)
    {
        var lidas = 0;
        Despachante
            .Responde<ObterMeuAcesso, UsuarioAutenticado?>(_ator)
            .Responde<ObterAtividade, Resultado<AtividadeDetalhe>>(_ =>
                Resultado<AtividadeDetalhe>.Ok(leituras[Math.Min(lidas++, leituras.Length - 1)]))
            .Responde<ListarComentariosDaAtividade, Resultado<IReadOnlyList<ComentarioDetalhe>>>(
                Resultado<IReadOnlyList<ComentarioDetalhe>>.Ok([]))
            .Responde<ListarDocumentosDaAtividade, Resultado<Pagina<DocumentoResumo>>>(
                Resultado<Pagina<DocumentoResumo>>.Ok(new([], 0, 1, 20)))
            .Responde<SuspenderAtividade, Resultado>(Resultado.Ok())
            .Responde<RetomarAtividade, Resultado>(Resultado.Ok())
            .Responde<CancelarAtividade, Resultado>(Resultado.Ok())
            .Responde<ReativarAtividade, Resultado>(Resultado.Ok());
        return Desenhar<ComBarraSuperior<AtividadeFicha>>(p => p.AddUnmatched(nameof(AtividadeFicha.Id), Id));
    }

    private static void Abrir<T>(IRenderedComponent<T> ficha, string seletor) where T : IComponent => ficha.Find(seletor).Click();

    private static IElement Dialogo<T>(IRenderedComponent<T> ficha) where T : IComponent => ficha.Find("dialog#mudanca-de-situacao");

    private static bool Aberto<T>(IRenderedComponent<T> ficha) where T : IComponent => ficha.FindAll("dialog").Count > 0;

    private static void Escrever<T>(IRenderedComponent<T> ficha, string motivo) where T : IComponent =>
        ficha.Find("dialog textarea.aj-campo").Change(motivo);

    private static void Enviar<T>(IRenderedComponent<T> ficha) where T : IComponent => ficha.Find("form#formulario-da-situacao").Submit();

    private static string Data<T>(IRenderedComponent<T> ficha) where T : IComponent =>
        ficha.Find("dialog input[type=date]").GetAttribute("value") ?? "";

    private static List<string> Rodape<T>(IRenderedComponent<T> ficha) where T : IComponent =>
        [.. ficha.FindAll("dialog .aj-dialogo__rodape button").Select(b => b.TextContent)];

    private const string Alterada = "A atividade foi alterada por outra pessoa. Recarregue e tente novamente.";

    private const string AvisoDeDataPassada = "Esta data já passou: a atividade volta atrasada.";

    [Fact]
    public void Suspender_abre_o_dialogo_exige_motivo_e_grava_sem_sair_da_ficha()
    {
        var ficha = Ficha(Atividade(StatusAtividade.EmAndamento, DaEmAndamento), Atividade(StatusAtividade.Suspensa, DaSuspensa));
        ficha.FindAll("dialog").Should().BeEmpty();

        Abrir(ficha, "#suspender-desktop");

        var dialogo = Dialogo(ficha);
        dialogo.GetAttribute("aria-labelledby").Should().Be("mudanca-de-situacao-titulo");
        ficha.Find("#mudanca-de-situacao-titulo").TextContent.Should().Be("Suspender atividade");
        ficha.Find("dialog .aj-dialogo__corpo .aj-ajuda").TextContent.Should().Be("Minuta de acordo trabalhista");
        dialogo.GetAttribute("aria-describedby").Should().Be("mudanca-de-situacao-atividade");
        ficha.Find("#mudanca-de-situacao-atividade").TextContent.Should().Be("Minuta de acordo trabalhista");
        ficha.FindAll("dialog input[type=date]").Should().BeEmpty();
        ficha.FindAll("dialog label.aj-rotulo small").Should().BeEmpty("o motivo é obrigatório ao suspender");
        dialogo.TextContent.Should().NotContain("Volta para");
        Rodape(ficha).Should().Equal("Voltar", "Suspender");
        ficha.Find("dialog button[type=submit]").GetAttribute("form").Should().Be("formulario-da-situacao");
        ficha.Find("dialog button[type=submit]").ClassName.Should().Be("aj-botao aj-botao--primario");

        Enviar(ficha);

        Dialogo(ficha).TextContent.Should().Contain("Informe o motivo.");
        Despachante.Recebidas.OfType<SuspenderAtividade>().Should().BeEmpty();

        Escrever(ficha, "  Aguardando documentos do cliente.  ");
        Enviar(ficha);

        ficha.WaitForAssertion(() => ficha.Find("p.aj-aviso--sucesso").TextContent.Should().Be("Atividade suspensa."));
        Despachante.Recebidas.OfType<SuspenderAtividade>().Should().ContainSingle()
            .Which.Should().Be(new SuspenderAtividade(Id, "Aguardando documentos do cliente."));
        Aberto(ficha).Should().BeFalse();
        Despachante.Recebidas.OfType<ObterAtividade>().Should().HaveCount(2, "a ficha relê a atividade depois de gravar");
        ficha.Find("#retomar-faixa").TextContent.Should().Be("Retomar");
    }

    [Fact]
    public void Cancelar_atividade_confirma_com_o_botao_destrutivo()
    {
        var ficha = Ficha(Atividade(StatusAtividade.EmAndamento, DaEmAndamento));
        Abrir(ficha, "#cancelar-atividade-desktop");

        ficha.Find("#mudanca-de-situacao-titulo").TextContent.Should().Be("Cancelar atividade");
        Rodape(ficha).Should().Equal("Voltar", "Cancelar atividade");
        ficha.Find("dialog button[type=submit]").ClassName.Should().Be("aj-botao aj-botao--secundario aj-botao--destrutivo");

        Enviar(ficha);
        Dialogo(ficha).TextContent.Should().Contain("Informe o motivo.");
        Escrever(ficha, "O cliente desistiu da ação.");
        Enviar(ficha);

        ficha.WaitForAssertion(() => ficha.Find("p.aj-aviso--sucesso").TextContent.Should().Be("Atividade cancelada."));
        Despachante.Recebidas.OfType<CancelarAtividade>().Should().ContainSingle()
            .Which.Should().Be(new CancelarAtividade(Id, "O cliente desistiu da ação."));
    }

    [Fact]
    public void Retomar_mostra_volta_para_a_data_atual_e_o_motivo_opcional()
    {
        var ficha = Ficha(Atividade(StatusAtividade.Suspensa, DaSuspensa, StatusAtividade.EmAndamento));

        Abrir(ficha, "#retomar-faixa");

        ficha.Find("#mudanca-de-situacao-titulo").TextContent.Should().Be("Retomar atividade");
        ficha.Find("dialog #volta-para").TextContent.Should().Be("Volta para: Em andamento");
        Data(ficha).Should().Be("2026-10-09");
        ficha.FindAll("dialog label.aj-rotulo").Last().QuerySelector("span")!.TextContent.Should().Be("Motivo (opcional)");
        ficha.Find("dialog label.aj-rotulo small").TextContent.Should().Be("(opcional)");
        Rodape(ficha).Should().Equal("Voltar", "Retomar");
    }

    // A volta para Criada sem responsáveis: o domínio aceita a data vazia e, com ela, apagaria a que a atividade tinha.
    // O campo vem preenchido com a data atual, como nas outras voltas.
    [Fact]
    public void Retomar_para_criada_sem_responsaveis_traz_a_data_preenchida()
    {
        var ficha = Ficha(Atividade(StatusAtividade.Suspensa, DaSuspensa, StatusAtividade.Criada, comResponsavel: false));
        Abrir(ficha, "#retomar-faixa");

        ficha.Find("dialog #volta-para").TextContent.Should().Be("Volta para: Criada");
        Data(ficha).Should().Be("2026-10-09");
        Enviar(ficha);

        ficha.WaitForAssertion(() => Despachante.Recebidas.OfType<RetomarAtividade>().Should().ContainSingle()
            .Which.DataEntrega.Should().Be(Entrega));
    }

    [Fact]
    public void Retomar_avisa_data_passada()
    {
        var ficha = Ficha(Atividade(StatusAtividade.Suspensa, DaSuspensa, StatusAtividade.EmAndamento));
        Abrir(ficha, "#retomar-faixa");

        ficha.Find("dialog input[type=date]").Change("2020-01-06");
        Dialogo(ficha).TextContent.Should().Contain(AvisoDeDataPassada);

        ficha.Find("dialog input[type=date]").Change("2099-01-05");
        Dialogo(ficha).TextContent.Should().NotContain(AvisoDeDataPassada);
    }

    [Fact]
    public void Retomar_pela_barra_do_mobile_sem_motivo_grava_com_a_versao()
    {
        var ficha = Ficha(Atividade(StatusAtividade.Suspensa, DaSuspensa, StatusAtividade.EmAndamento));
        Abrir(ficha, "#retomar-barra");
        ficha.Find("dialog input[type=date]").Change("2099-01-05");

        Enviar(ficha);

        ficha.WaitForAssertion(() => ficha.Find("p.aj-aviso--sucesso").TextContent.Should().Be("Atividade retomada."));
        Despachante.Recebidas.OfType<RetomarAtividade>().Should().ContainSingle()
            .Which.Should().Be(new RetomarAtividade(Id, new DateOnly(2099, 1, 5), null, 7u));
    }

    [Fact]
    public void Reativar_sem_motivo_recusa_e_com_motivo_grava_com_a_versao()
    {
        var ficha = Ficha(Atividade(StatusAtividade.Cancelada, DaCancelada, StatusAtividade.Feita));
        Abrir(ficha, "#reativar-faixa");
        ficha.Find("#mudanca-de-situacao-titulo").TextContent.Should().Be("Reativar atividade");
        ficha.Find("dialog #volta-para").TextContent.Should().Be("Volta para: Feita");

        Enviar(ficha);

        Dialogo(ficha).TextContent.Should().Contain("Informe o motivo.");
        Despachante.Recebidas.OfType<ReativarAtividade>().Should().BeEmpty();

        Escrever(ficha, "O cliente retomou o pedido.");
        Enviar(ficha);

        ficha.WaitForAssertion(() => ficha.Find("p.aj-aviso--sucesso").TextContent.Should().Be("Atividade reativada."));
        Despachante.Recebidas.OfType<ReativarAtividade>().Should().ContainSingle()
            .Which.Should().Be(new ReativarAtividade(Id, Entrega, "O cliente retomou o pedido.", 7u));
    }

    [Fact]
    public void Conflito_fica_no_dialogo_com_o_texto_digitado_e_ao_fechar_a_ficha_rele()
    {
        var ficha = Ficha(
            Atividade(StatusAtividade.Suspensa, DaSuspensa, StatusAtividade.EmAndamento),
            Atividade(StatusAtividade.Suspensa, DaSuspensa, StatusAtividade.EmAndamento, versao: 8u));
        Despachante.Responde<RetomarAtividade, Resultado>(Resultado.Falha(TipoErro.Conflito, Alterada));
        Abrir(ficha, "#retomar-faixa");
        Escrever(ficha, "O cliente mandou os documentos.");

        Enviar(ficha);

        ficha.WaitForAssertion(() => ficha.Find("dialog p.aj-aviso--erro").TextContent.Should().Contain(Alterada));
        Despachante.Recebidas.OfType<RetomarAtividade>().Should().ContainSingle().Which.VersaoEsperada.Should().Be(7u);
        ficha.Find("dialog textarea").GetAttribute("value").Should().Be("O cliente mandou os documentos.");
        ficha.FindAll("p.aj-aviso--sucesso").Should().BeEmpty();
        Despachante.Recebidas.OfType<ObterAtividade>().Should().ContainSingle("enquanto o diálogo está aberto, a ficha não relê");

        ficha.FindAll("dialog .aj-dialogo__rodape button").Single(b => b.TextContent == "Voltar").Click();

        Aberto(ficha).Should().BeFalse();
        ficha.WaitForAssertion(() => Despachante.Recebidas.OfType<ObterAtividade>().Should().HaveCount(2));

        // Aberto de novo depois da releitura, o diálogo começa do zero e envia a versão nova.
        Despachante.Responde<RetomarAtividade, Resultado>(Resultado.Ok());
        Abrir(ficha, "#retomar-faixa");
        ficha.Find("dialog textarea").GetAttribute("value").Should().BeNullOrEmpty();
        Enviar(ficha);
        ficha.WaitForAssertion(() => Despachante.Recebidas.OfType<RetomarAtividade>().Last().VersaoEsperada.Should().Be(8u));
    }

    [Theory]
    [InlineData("Voltar")]
    [InlineData("Fechar")]
    [InlineData("Esc")]
    public void Voltar_fechar_e_Esc_fecham_sem_gravar_e_devolvem_o_foco(string como)
    {
        var ficha = Ficha(Atividade(StatusAtividade.EmAndamento, DaEmAndamento));
        Abrir(ficha, "#suspender-desktop");
        Escrever(ficha, "Rascunho que não vai.");

        switch (como)
        {
            case "Voltar":
                ficha.FindAll("dialog .aj-dialogo__rodape button").Single(b => b.TextContent == "Voltar").Click();
                break;
            case "Fechar":
                ficha.Find("dialog button[aria-label='Fechar']").Click();
                break;
            default:
                // O Esc chega pelo cancel do <dialog>, que o módulo repassa ao componente.
                ficha.InvokeAsync(() => ficha.FindComponent<Dialogo>().Instance.PedirParaFecharAsync());
                break;
        }

        Aberto(ficha).Should().BeFalse();
        Despachante.Recebidas.OfType<SuspenderAtividade>().Should().BeEmpty();
        Despachante.Recebidas.OfType<ObterAtividade>().Should().ContainSingle("fechar sem recusa não relê a ficha");
        UltimoSeletorFocado().Should().Be(
            "#suspender-desktop, .aj-painel__botoes--faixa .aj-menu-acoes > [aria-label=\"Mais ações\"], .aj-barra-superior .aj-menu-acoes > [aria-label=\"Mais ações\"]");

        // Aberto de novo, o motivo começa vazio.
        Abrir(ficha, "#suspender-desktop");
        ficha.Find("dialog textarea").GetAttribute("value").Should().BeNullOrEmpty();
    }

    [Theory]
    [InlineData("#retomar-faixa", "#retomar-faixa, #retomar-barra")]
    [InlineData("#reativar-faixa", "#reativar-faixa, #reativar-barra")]
    [InlineData("#cancelar-atividade-desktop",
        "#cancelar-atividade-desktop, .aj-painel__botoes--faixa .aj-menu-acoes > [aria-label=\"Mais ações\"], .aj-barra-superior .aj-menu-acoes > [aria-label=\"Mais ações\"]")]
    public void O_foco_volta_ao_botao_que_abriu(string botao, string seletor)
    {
        var ficha = botao switch
        {
            "#retomar-faixa" => Ficha(Atividade(StatusAtividade.Suspensa, DaSuspensa, StatusAtividade.EmAndamento)),
            "#reativar-faixa" => Ficha(Atividade(StatusAtividade.Cancelada, DaCancelada, StatusAtividade.Feita)),
            _ => Ficha(Atividade(StatusAtividade.EmAndamento, DaEmAndamento)),
        };
        Abrir(ficha, botao);

        ficha.Find("dialog button[aria-label='Fechar']").Click();

        UltimoSeletorFocado().Should().Be(seletor);
    }

    [Theory]
    [InlineData(".aj-painel__botoes--faixa", "Suspender", "Suspender atividade")]
    [InlineData(".aj-painel__botoes--faixa", "Cancelar atividade", "Cancelar atividade")]
    [InlineData(".aj-barra-superior", "Suspender", "Suspender atividade")]
    [InlineData(".aj-barra-superior", "Cancelar atividade", "Cancelar atividade")]
    public void O_mais_acoes_do_tablet_e_o_do_mobile_abrem_o_mesmo_dialogo(string onde, string item, string titulo)
    {
        var ficha = Ficha(Atividade(StatusAtividade.EmAndamento, DaEmAndamento));

        ficha.Find($"{onde} button[aria-label='Mais ações']").Click();
        ficha.FindAll($"{onde} .aj-menu-acoes__item").Single(b => b.TextContent == item).Click();

        ficha.Find("#mudanca-de-situacao-titulo").TextContent.Should().Be(titulo);
    }

    [Fact]
    public void Abrir_o_dialogo_fecha_a_confirmacao_aberta_e_tira_o_recado()
    {
        Services.GetRequiredService<Recados>().Deixar("Responsáveis salvos.");
        var ficha = Ficha(Atividade(StatusAtividade.EmAndamento, DaEmAndamento));
        ficha.Markup.Should().Contain("Responsáveis salvos.");
        ficha.Find("#excluir-atividade-desktop").Click();
        ficha.FindAll("[role=alertdialog]").Should().ContainSingle();

        Abrir(ficha, "#suspender-desktop");

        ficha.FindAll("[role=alertdialog]").Should().BeEmpty();
        ficha.Markup.Should().NotContain("Responsáveis salvos.");
        Aberto(ficha).Should().BeTrue();
    }

    // O navegador fechou a caixa sozinho (o Esc ou o voltar do Android repetidos): antes do close vem o cancel, que pede
    // para fechar, e a ficha fecha o diálogo de verdade; o close que chega depois não faz nada, e o botão volta a abri-lo.
    [Fact]
    public void Fechado_pelo_navegador_a_ficha_fecha_e_o_botao_abre_de_novo()
    {
        var ficha = Ficha(Atividade(StatusAtividade.EmAndamento, DaEmAndamento));
        Abrir(ficha, "#suspender-desktop");
        var dialogo = ficha.FindComponent<Dialogo>();

        ficha.InvokeAsync(() => dialogo.Instance.PedirParaFecharAsync());
        ficha.InvokeAsync(() => dialogo.Instance.FechouPeloNavegadorAsync());

        Aberto(ficha).Should().BeFalse();
        Abrir(ficha, "#suspender-desktop");
        Aberto(ficha).Should().BeTrue();
    }

    // Durante o envio, nem o cancel nem o close fecham: a caixa volta a abrir, com o texto digitado.
    [Fact]
    public void Fechado_pelo_navegador_durante_o_envio_volta_a_abrir()
    {
        var modulo = JSInterop.SetupModule("./Components/Layout/Dialogo.razor.js");
        var ficha = Ficha(Atividade(StatusAtividade.EmAndamento, DaEmAndamento));
        var envio = new TaskCompletionSource<Resultado>();
        Despachante.RespondeDepois<SuspenderAtividade, Resultado>(envio.Task);
        Abrir(ficha, "#suspender-desktop");
        Escrever(ficha, "Aguardando o cliente.");
        Enviar(ficha);
        var dialogo = ficha.FindComponent<Dialogo>();

        ficha.InvokeAsync(() => dialogo.Instance.PedirParaFecharAsync());
        ficha.InvokeAsync(() => dialogo.Instance.FechouPeloNavegadorAsync());

        Aberto(ficha).Should().BeTrue();
        ficha.Find("dialog textarea").GetAttribute("value").Should().Be("Aguardando o cliente.");
        modulo.Invocations["reabrir"].Should().ContainSingle();
    }

    // Fechar depois de uma recusa relê a atividade: os botões ficam travados enquanto isso, e o foco só volta ao botão que
    // abriu depois da releitura (um botão desabilitado não recebe foco).
    [Fact]
    public void Fechar_depois_de_uma_recusa_trava_os_botoes_ate_reler()
    {
        var ficha = Ficha(Atividade(StatusAtividade.EmAndamento, DaEmAndamento));
        Despachante.Responde<SuspenderAtividade, Resultado>(Resultado.Falha(TipoErro.Validacao, "Não deu."));
        Abrir(ficha, "#suspender-desktop");
        Escrever(ficha, "Aguardando o cliente.");
        Enviar(ficha);
        ficha.WaitForAssertion(() => ficha.Find("dialog .aj-aviso--erro").TextContent.Should().Contain("Não deu."));
        var focadosAntes = SeletoresFocados.Count;
        var releitura = new TaskCompletionSource<Resultado<AtividadeDetalhe>>();
        Despachante.RespondeDepois<ObterAtividade, Resultado<AtividadeDetalhe>>(releitura.Task);

        ficha.FindAll("dialog .aj-dialogo__rodape button").Single(b => b.TextContent == "Voltar").Click();

        Aberto(ficha).Should().BeFalse();
        ficha.Find("#suspender-desktop").HasAttribute("disabled").Should().BeTrue();
        SeletoresFocados.Skip(focadosAntes).Should().NotContain(s => s.Contains("#suspender-desktop"));

        ficha.InvokeAsync(() => releitura.SetResult(Resultado<AtividadeDetalhe>.Ok(Atividade(StatusAtividade.EmAndamento, DaEmAndamento))));

        ficha.WaitForAssertion(() => ficha.Find("#suspender-desktop").HasAttribute("disabled").Should().BeFalse());
        ficha.WaitForAssertion(() => UltimoSeletorFocado().Should().Contain("#suspender-desktop"));
    }

    // O "voltar" do aparelho ou do navegador fecha só o diálogo: a pessoa continua na ficha (sem reler a atividade), como
    // no "Voltar" do próprio diálogo, e o foco volta ao botão que abriu.
    [Fact]
    public async Task O_voltar_do_aparelho_fecha_so_o_dialogo()
    {
        var ficha = Ficha(Atividade(StatusAtividade.EmAndamento, DaEmAndamento));
        Abrir(ficha, "#suspender-desktop");
        var leituras = Despachante.Recebidas.OfType<ObterAtividade>().Count();

        var fechou = await ficha.InvokeAsync(() => ficha.FindComponent<Dialogo>().Instance.VoltouPeloHistoricoAsync());

        fechou.Should().BeTrue();
        Aberto(ficha).Should().BeFalse();
        ficha.Find("#suspender-desktop").Should().NotBeNull();
        Despachante.Recebidas.OfType<ObterAtividade>().Should().HaveCount(leituras);
        ficha.WaitForAssertion(() => UltimoSeletorFocado().Should().Contain("#suspender-desktop"));
    }

    // Depois de gravar, enquanto a ficha relê a atividade, os botões ficam travados: um clique rápido não reabre o
    // diálogo com a atividade de antes.
    [Fact]
    public void Enquanto_a_ficha_rele_depois_de_gravar_os_botoes_ficam_travados()
    {
        var ficha = Ficha(Atividade(StatusAtividade.EmAndamento, DaEmAndamento));
        var releitura = new TaskCompletionSource<Resultado<AtividadeDetalhe>>();
        Despachante.RespondeDepois<ObterAtividade, Resultado<AtividadeDetalhe>>(releitura.Task);
        Abrir(ficha, "#suspender-desktop");
        Escrever(ficha, "Aguardando o cliente.");

        Enviar(ficha);

        ficha.WaitForAssertion(() => Aberto(ficha).Should().BeFalse());
        ficha.Find("#suspender-desktop").HasAttribute("disabled").Should().BeTrue();
        ficha.Find("#cancelar-atividade-desktop").HasAttribute("disabled").Should().BeTrue();

        ficha.InvokeAsync(() => releitura.SetResult(Resultado<AtividadeDetalhe>.Ok(Atividade(StatusAtividade.Suspensa, DaSuspensa))));

        ficha.WaitForAssertion(() => ficha.Find("p.aj-aviso--sucesso").TextContent.Should().Be("Atividade suspensa."));
        ficha.Find("#retomar-faixa").HasAttribute("disabled").Should().BeFalse();
    }

    [Fact]
    public void Gravou_mas_a_releitura_falhou()
    {
        var ficha = Ficha(Atividade(StatusAtividade.EmAndamento, DaEmAndamento));
        Despachante.Responde<ObterAtividade, Resultado<AtividadeDetalhe>>(
            Resultado<AtividadeDetalhe>.Falha(TipoErro.Validacao, "Falha de teste."));
        Abrir(ficha, "#suspender-desktop");
        Escrever(ficha, "Aguardando o cliente.");

        Enviar(ficha);

        ficha.WaitForAssertion(() => ficha.Find("p.aj-aviso--erro").TextContent
            .Should().Be("Atividade suspensa, mas não foi possível atualizar a ficha."));
        Aberto(ficha).Should().BeFalse();
    }

    [Fact]
    public void Recusa_sem_mensagem_e_depois_sucesso_no_mesmo_dialogo()
    {
        var ficha = Ficha(Atividade(StatusAtividade.EmAndamento, DaEmAndamento));
        Despachante.Responde<SuspenderAtividade, Resultado>(Resultado.Falha(TipoErro.Validacao, null!));
        Abrir(ficha, "#suspender-desktop");
        Escrever(ficha, "Aguardando o cliente.");

        Enviar(ficha);

        ficha.WaitForAssertion(() => ficha.Find("dialog p.aj-aviso--erro").TextContent.Should().Be("Não foi possível concluir a ação."));

        Despachante.Responde<SuspenderAtividade, Resultado>(Resultado.Ok());
        Enviar(ficha);

        ficha.WaitForAssertion(() => ficha.Find("p.aj-aviso--sucesso").TextContent.Should().Be("Atividade suspensa."));
        Aberto(ficha).Should().BeFalse();
    }

    [Fact]
    public void Acesso_encerrado_ao_gravar_tira_a_ficha_e_o_dialogo()
    {
        var ficha = Ficha(Atividade(StatusAtividade.EmAndamento, DaEmAndamento));
        Despachante.Responde<SuspenderAtividade, Resultado>(Resultado.Falha(TipoErro.AcessoNegado, "Acesso negado."));
        Abrir(ficha, "#suspender-desktop");
        Escrever(ficha, "Aguardando o cliente.");

        Enviar(ficha);

        ficha.WaitForAssertion(() => ficha.Markup.Should().Contain("Seu acesso foi encerrado. Entre novamente."));
        Aberto(ficha).Should().BeFalse();
    }

    [Fact]
    public void Producao_nao_ve_as_acoes_nem_o_dialogo()
    {
        _ator = AtorDaProducao;
        var ficha = Ficha(Atividade(StatusAtividade.Suspensa, new(false, false, false, false, false, false, false, false, false, false, false)));

        ficha.FindAll("#retomar-faixa, #suspender-desktop, #cancelar-atividade-desktop, #reativar-faixa").Should().BeEmpty();
        Aberto(ficha).Should().BeFalse();
    }

    // ---- Marca Urgente (#12) ----

    [Theory]
    [InlineData("#retomar-faixa", StatusAtividade.Suspensa, true)]
    [InlineData("#reativar-faixa", StatusAtividade.Cancelada, true)]
    [InlineData("#retomar-faixa", StatusAtividade.Suspensa, false)]
    public void Retomar_e_reativar_mostram_Urgente_pela_marca_guardada(string botao, StatusAtividade status, bool urgente)
    {
        var acoes = status == StatusAtividade.Suspensa ? DaSuspensa : DaCancelada;
        // MostraUrgente vale na suspensa, não na cancelada; a tela de volta olha a marca guardada.
        var ficha = Ficha(Atividade(status, acoes, StatusAtividade.EmAndamento) with
        {
            Urgente = urgente, MostraUrgente = urgente && status == StatusAtividade.Suspensa,
        });

        Abrir(ficha, botao);

        var volta = ficha.Find("dialog #volta-para");
        volta.QuerySelectorAll(".aj-etiqueta--urgente").Should().HaveCount(urgente ? 1 : 0);
        if (urgente) System.Text.RegularExpressions.Regex.Replace(volta.TextContent, "\\s+", " ").Should().Be("Volta para: Em andamento Urgente");
    }
}
