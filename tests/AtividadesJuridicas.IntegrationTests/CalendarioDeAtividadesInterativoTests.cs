using System.Globalization;
using System.Text.RegularExpressions;
using AngleSharp.Dom;
using AtividadesJuridicas.Application.Atividades;
using AtividadesJuridicas.Application.Cadastros;
using AtividadesJuridicas.Application.Comum;
using AtividadesJuridicas.Application.Identidade;
using AtividadesJuridicas.Domain.Identidade;
using AtividadesJuridicas.Web.Components.Agenda;
using AtividadesJuridicas.Web.Components.Atividades;
using AtividadesJuridicas.Web.Components.Layout;
using AtividadesJuridicas.Web.Components.Pages;
using AtividadesJuridicas.Web.Infra;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;

namespace AtividadesJuridicas.IntegrationTests;

public class CalendarioDeAtividadesInterativoTests : TelaInterativa
{
    private static readonly FusoDoEscritorio Fuso = new("America/Sao_Paulo");

    private static readonly UsuarioResumo Diana = new(
        AtorDaDiretoria.Id, "Diana Diretora", "diana@x.com", AtorDaDiretoria.PerfilId, "Diretoria", TipoPerfil.Diretoria, null, true, null);

    private static readonly UsuarioResumo Pedro = new(
        AtorDaProducao.Id, "Pedro Produção", "pedro@x.com", AtorDaProducao.PerfilId, "Produção", TipoPerfil.Producao, null, true, null);

    private static readonly UsuarioResumo Jonas = new(
        Guid.CreateVersion7(), "Jonas Silva", "jonas@x.com", AtorDaProducao.PerfilId, "Produção", TipoPerfil.Producao, null, true, null);

    private static readonly UsuarioResumo Paula = new(
        Guid.CreateVersion7(), "Paula Antiga", "paula@x.com", AtorDaProducao.PerfilId, "Produção", TipoPerfil.Producao, null, false, null);

    private static readonly UsuarioResumo Carla = new(
        Guid.CreateVersion7(), "Carla Cliente", "carla@x.com", Guid.CreateVersion7(), "Cliente", TipoPerfil.Cliente, null, true, null);

    private static readonly AreaAtuacaoResumo Trabalhista = new(Guid.CreateVersion7(), "Trabalhista", true);
    private static readonly AreaAtuacaoResumo Civel = new(Guid.CreateVersion7(), "Cível", false);

    private const string Painel = "form#filtros-do-calendario";
    private const string Desktop = ".aj-barra-filtros--dividida";
    private const string FormDoDesktop = "form.aj-barra-filtros__grupo";
    private const string Tablet = ".aj-barra-filtros--plana";
    private const string Mobile = ".aj-barra-superior__setas";
    private const string BotaoPessoas = ".aj-so-desktop button[aria-controls=filtros-do-calendario]";
    private const string BotaoFiltrosDoTablet = ".aj-so-tablet button[aria-controls=filtros-do-calendario]";
    private const string VisoesDoDesktop = ".aj-barra-filtros--dividida [aria-label='Visualização do calendário']";

    private static DateOnly Hoje() => DateOnly.FromDateTime(Fuso.ParaLocal(DateTime.UtcNow));

    private static string Dia(DateOnly dia) => dia.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    private NavigationManager Navegacao => Services.GetRequiredService<NavigationManager>();

    private CalendarioDeAtividadesGuardado Guardado => Services.GetRequiredService<CalendarioDeAtividadesGuardado>();

    private string Endereco => Navegacao.Uri;

    private List<ListarAtividadesDoCalendario> Consultas => [.. Despachante.Recebidas.OfType<ListarAtividadesDoCalendario>()];

    private static Resultado<IReadOnlyList<AtividadeNoCalendario>> Atividades(params AtividadeNoCalendario[] atividades) =>
        Resultado<IReadOnlyList<AtividadeNoCalendario>>.Ok(atividades);

    private static AtividadeNoCalendario Atividade(string titulo, DateOnly entrega) =>
        MesDoCalendarioTests.Atividade(titulo, entrega);

    private void Responder(UsuarioAutenticado? ator, Resultado<IReadOnlyList<AtividadeNoCalendario>> atividades) =>
        Despachante
            .Responde<ObterMeuAcesso, UsuarioAutenticado?>(ator)
            .Responde<ListarUsuarios, Resultado<IReadOnlyList<UsuarioResumo>>>(
                Resultado<IReadOnlyList<UsuarioResumo>>.Ok([Pedro, Paula, Diana, Carla, Jonas]))
            .Responde<ListarAreasAtuacao, Resultado<IReadOnlyList<AreaAtuacaoResumo>>>(
                Resultado<IReadOnlyList<AreaAtuacaoResumo>>.Ok([Trabalhista, Civel]))
            .Responde<ListarAtividadesDoCalendario, Resultado<IReadOnlyList<AtividadeNoCalendario>>>(atividades);

    private IRenderedComponent<ComBarraSuperior<AtividadesCalendario>> Calendario(
        string endereco, UsuarioAutenticado? ator = null, params AtividadeNoCalendario[] atividades)
    {
        Responder(ator ?? AtorDaDiretoria, Atividades(atividades));
        Navegacao.NavigateTo(endereco);
        return Desenhar<ComBarraSuperior<AtividadesCalendario>>();
    }

    private static string Texto(IElement elemento) => Regex.Replace(elemento.TextContent, "\\s+", " ").Trim();

    private static string Resumo<T>(IRenderedComponent<T> tela) where T : IComponent =>
        Texto(tela.FindAll("p.aj-ajuda").Should().ContainSingle().Which);

    private static string Subtitulo<T>(IRenderedComponent<T> tela) where T : IComponent =>
        Texto(tela.Find("header.aj-cabecalho p.aj-subtitulo"));

    private static IElement Botao<T>(IRenderedComponent<T> tela, string onde, string rotulo) where T : IComponent =>
        tela.Find($"{onde} button[aria-label='{rotulo}']");

    private static IElement Opcao<T>(IRenderedComponent<T> tela, string grupo, string texto) where T : IComponent =>
        tela.FindAll($"{grupo} .aj-segmentado__opcao").Single(b => b.TextContent == texto);

    private static IElement CampoArea<T>(IRenderedComponent<T> tela, string onde) where T : IComponent =>
        tela.Find(onde).QuerySelectorAll("label.aj-campo-filtro")
            .Single(l => l.QuerySelector("span")!.TextContent == "Área").QuerySelector("select")!;

    // A opção marcada do campo "Área". Com o valor "" do @bind, o bUnit não marca opção nenhuma; no navegador, o campo
    // mostra a opção de valor vazio, "Todas as áreas".
    private static string AreaEscolhida(IElement campo) =>
        campo.QuerySelector("option[selected]")?.TextContent ?? RotulosDoCalendario.TodasAsAreas;

    private static IElement CaixaDeEncerradas<T>(IRenderedComponent<T> tela, string onde) where T : IComponent =>
        tela.Find(onde).QuerySelectorAll("label.aj-opcao")
            .Single(l => Texto(l) == $"{RotulosDoCalendario.MostrarEncerradas} ({RotulosDoCalendario.DicaDasEncerradas})")
            .QuerySelector("input")!;

    private static IElement CaixaDaPessoa<T>(IRenderedComponent<T> tela, string rotulo) where T : IComponent =>
        tela.Find($"{Painel} fieldset.aj-conjunto").QuerySelectorAll("label.aj-opcao")
            .Single(l => Texto(l) == rotulo).QuerySelector("input")!;

    private static IElement AtalhoDePessoas<T>(IRenderedComponent<T> tela, string texto) where T : IComponent =>
        tela.Find($"{Painel} fieldset.aj-conjunto").QuerySelectorAll("button").Single(b => Texto(b) == texto);

    private static void Clicar<T>(IRenderedComponent<T> tela, string onde, string texto) where T : IComponent =>
        tela.Find(onde).QuerySelectorAll("button").Single(b => Texto(b) == texto).Click();

    // Cinco atividades em 10/12: a célula do Mês mostra três e o "+2".
    private static AtividadeNoCalendario[] CincoEm10() =>
    [
        Atividade("Primeira", new DateOnly(2026, 12, 10)), Atividade("Segunda", new DateOnly(2026, 12, 10)),
        Atividade("Terceira", new DateOnly(2026, 12, 10)), Atividade("Quarta", new DateOnly(2026, 12, 10)),
        Atividade("Quinta", new DateOnly(2026, 12, 10)),
    ];

    private const string MaisDoDia10 = "button[aria-label='Mais 2 atividades em quinta-feira, 10/12/2026']";

    // ---- Abertura e período ----

    [Fact]
    public void Abre_no_mes_de_hoje_com_Minhas()
    {
        var tela = Calendario("/atividades/calendario");
        var hoje = Hoje();
        var periodo = PeriodoDoCalendario.Ler(null, null, hoje);

        var consulta = Consultas.Should().ContainSingle().Which;
        consulta.De.Should().Be(periodo.InicioDaConsulta);
        consulta.Ate.Should().Be(periodo.FimDaConsulta);
        consulta.PessoaIds.Should().Equal(Diana.Id);
        consulta.SemResponsavel.Should().BeFalse();
        consulta.AreaAtuacaoId.Should().BeNull();
        consulta.SemArea.Should().BeFalse();
        consulta.IncluirEncerradasESuspensas.Should().BeFalse();
        Resumo(tela).Should().Be("Pessoas: Minhas · Todas as áreas · Só em aberto");
        Subtitulo(tela).Should().Be(RotulosDeAgenda.SubtituloDoMes(hoje));
        tela.Find("header.aj-cabecalho h1").TextContent.Should().Be("Atividades");
        tela.FindAll(".aj-mes").Should().ContainSingle();
        // O resumo fica logo antes do calendário.
        tela.Markup.IndexOf("aj-ajuda", StringComparison.Ordinal)
            .Should().BeLessThan(tela.Markup.IndexOf("aj-mes", StringComparison.Ordinal));
        // As pessoas são a equipe, sem clientes, em ordem alfabética, com os inativos marcados.
        tela.Find($"{Painel} fieldset.aj-conjunto legend").TextContent.Should().Be("Pessoas");
        tela.Find($"{Painel} fieldset.aj-conjunto").QuerySelectorAll("label.aj-opcao").Select(Texto).Should().Equal(
            "Diana Diretora", "Jonas Silva", "Paula Antiga (inativo)", "Pedro Produção", "Sem responsável");
        CaixaDaPessoa(tela, "Diana Diretora").HasAttribute("checked").Should().BeTrue();
        CaixaDaPessoa(tela, "Jonas Silva").HasAttribute("checked").Should().BeFalse();
        AtalhoDePessoas(tela, "Minhas").GetAttribute("aria-pressed").Should().Be("true");
        AtalhoDePessoas(tela, "Todas").GetAttribute("aria-pressed").Should().Be("false");
    }

    [Theory]
    [InlineData("/atividades/calendario?visao=dia")]
    [InlineData("/atividades/calendario?visao=xyz")]
    [InlineData("/atividades/calendario?data=lixo")]
    [InlineData("/atividades/calendario?visao=dia&data=1999-01-01")]
    public void Endereco_dia_ou_estranho_cai_no_mes(string endereco)
    {
        var tela = Calendario(endereco);
        var periodo = PeriodoDoCalendario.Ler(null, null, Hoje());

        var consulta = Consultas.Should().ContainSingle().Which;
        consulta.De.Should().Be(periodo.InicioDaConsulta);
        consulta.Ate.Should().Be(periodo.FimDaConsulta);
        tela.FindAll(".aj-mes").Should().ContainSingle();
        tela.FindAll(".aj-semana").Should().BeEmpty();
        tela.Find($"{VisoesDoDesktop} .aj-segmentado__opcao[aria-pressed=true]").TextContent.Should().Be("Mês");
    }

    [Fact]
    public void Setas_Hoje_e_visoes_navegam()
    {
        var tela = Calendario("/atividades/calendario?data=2026-12-10");

        Opcao(tela, VisoesDoDesktop, "Semana").Click();

        Endereco.Should().EndWith("/atividades/calendario?visao=semana&data=2026-12-10");
        Consultas.Should().HaveCount(2);
        Consultas[1].De.Should().Be(new DateOnly(2026, 12, 7));
        Consultas[1].Ate.Should().Be(new DateOnly(2026, 12, 14));
        Subtitulo(tela).Should().Be(RotulosDeAgenda.SubtituloDaSemana(new DateOnly(2026, 12, 7)));
        tela.FindAll(".aj-semana").Should().ContainSingle();

        Botao(tela, Desktop, "Próximo período").Click();
        Endereco.Should().EndWith("/atividades/calendario?visao=semana&data=2026-12-17");
        Consultas[^1].De.Should().Be(new DateOnly(2026, 12, 14));

        Botao(tela, Tablet, "Semana anterior").Click();
        Endereco.Should().EndWith("/atividades/calendario?visao=semana&data=2026-12-10");

        Botao(tela, Mobile, "Próxima semana").Click();
        Endereco.Should().EndWith("/atividades/calendario?visao=semana&data=2026-12-17");

        tela.Find($"{Desktop} .aj-segmentado__hoje").Click();
        Endereco.Should().EndWith($"/atividades/calendario?visao=semana&data={Dia(Hoje())}");

        // No Mês, as setas andam de mês em mês, e o mobile diz o mês.
        Navegacao.NavigateTo("/atividades/calendario?visao=mes&data=2026-12-10");
        Botao(tela, Mobile, "Próximo mês").Click();
        Endereco.Should().EndWith("/atividades/calendario?visao=mes&data=2027-01-10");
        Texto(tela.Find(".aj-barra-superior__periodo strong")).Should().Be("Janeiro 2027");
        Botao(tela, Tablet, "Mês anterior").Click();
        Endereco.Should().EndWith("/atividades/calendario?visao=mes&data=2026-12-10");
    }

    [Fact]
    public void Mais_N_leva_a_semana_e_foca_o_dia()
    {
        var tela = Calendario("/atividades/calendario?visao=mes&data=2026-12-10", AtorDaDiretoria, CincoEm10());

        tela.Find(MaisDoDia10).Click();

        Endereco.Should().EndWith("/atividades/calendario?visao=semana&data=2026-12-10");
        tela.WaitForAssertion(() => UltimoSeletorFocado().Should().Be(SemanaDoCalendario.SeletorDoDia(new DateOnly(2026, 12, 10))));
        tela.FindAll(".aj-semana").Should().ContainSingle();
        // A região do período fica calada: o título do dia focado já diz a data.
        Texto(tela.Find("p.aj-so-leitor[role=status]")).Should().BeEmpty();

        Botao(tela, Desktop, "Próximo período").Click();
        tela.WaitForAssertion(() => Texto(tela.Find("p.aj-so-leitor[role=status]"))
            .Should().Be(RotulosDeAgenda.SubtituloDaSemana(new DateOnly(2026, 12, 14))));
    }

    [Fact]
    public void Outra_navegacao_cancela_o_foco()
    {
        var tela = Calendario("/atividades/calendario?visao=mes&data=2026-12-10", AtorDaDiretoria, CincoEm10());
        var semana = new TaskCompletionSource<Resultado<IReadOnlyList<AtividadeNoCalendario>>>();
        Despachante.RespondeDepois<ListarAtividadesDoCalendario, Resultado<IReadOnlyList<AtividadeNoCalendario>>>(semana.Task);

        tela.Find(MaisDoDia10).Click();
        tela.Markup.Should().Contain("Carregando…");
        Botao(tela, Desktop, "Próximo período").Click();
        semana.SetResult(Atividades());

        tela.WaitForAssertion(() => tela.Markup.Should().NotContain("Carregando…"));
        SeletoresFocados.Should().NotContain(s => s.Contains("data-dia", StringComparison.Ordinal));
    }

    // ---- Filtros ----

    [Fact]
    public void Pessoas_no_painel_pelo_botao_do_desktop()
    {
        var tela = Calendario("/atividades/calendario?data=2026-12-10");
        var botao = tela.Find(BotaoPessoas);
        Texto(botao).Should().Be("Pessoas");
        botao.GetAttribute("aria-expanded").Should().Be("false");
        tela.Find(Painel).HasAttribute("hidden").Should().BeTrue();

        botao.Click();

        tela.Find(BotaoPessoas).GetAttribute("aria-expanded").Should().Be("true");
        tela.Find(Painel).HasAttribute("hidden").Should().BeFalse();
        UltimoSeletorFocado().Should().Be(CamposDoPainel("filtros-do-calendario"));
        // No painel, a área e a caixa só aparecem no tablet e no mobile: no desktop já estão na barra.
        tela.Find(Painel).QuerySelectorAll(".aj-tablet-mobile label").Select(l => l.ClassName)
            .Should().Equal("aj-campo-filtro", "aj-opcao");

        CaixaDaPessoa(tela, "Jonas Silva").KeyDown(new KeyboardEventArgs { Key = "Escape" });

        tela.Find(Painel).HasAttribute("hidden").Should().BeTrue();
        tela.Find(BotaoPessoas).GetAttribute("aria-expanded").Should().Be("false");
        UltimoSeletorFocado().Should().Be(BotaoDoPainel("filtros-do-calendario"));
        Consultas.Should().ContainSingle();
    }

    [Fact]
    public void Todas_desmarcar_Jonas_e_filtrar()
    {
        var tela = Calendario("/atividades/calendario?data=2026-12-10");
        tela.Find(BotaoPessoas).Click();

        AtalhoDePessoas(tela, "Todas").Click();
        AtalhoDePessoas(tela, "Todas").GetAttribute("aria-pressed").Should().Be("true");
        CaixaDaPessoa(tela, "Jonas Silva").HasAttribute("checked").Should().BeTrue();
        CaixaDaPessoa(tela, "Sem responsável").HasAttribute("checked").Should().BeTrue();
        CaixaDaPessoa(tela, "Jonas Silva").Change(false);
        AtalhoDePessoas(tela, "Todas").GetAttribute("aria-pressed").Should().Be("false");
        tela.Find(Painel).Submit();

        Consultas.Should().HaveCount(2);
        Consultas[1].PessoaIds.Should().BeEquivalentTo([Diana.Id, Paula.Id, Pedro.Id]);
        Consultas[1].SemResponsavel.Should().BeTrue();
        Resumo(tela).Should().Be("Pessoas: Todas menos Jonas Silva · Todas as áreas · Só em aberto");
        tela.Find(Painel).HasAttribute("hidden").Should().BeTrue();

        // "Todas" sem desmarcar ninguém não filtra por pessoa.
        tela.Find(BotaoPessoas).Click();
        AtalhoDePessoas(tela, "Todas").Click();
        tela.Find(Painel).Submit();
        Consultas[^1].PessoaIds.Should().BeNull();
        Consultas[^1].SemResponsavel.Should().BeFalse();
        Resumo(tela).Should().StartWith("Pessoas: Todas · ");
    }

    [Fact]
    public void Nenhuma_pessoa_nao_consulta()
    {
        var tela = Calendario("/atividades/calendario?data=2026-12-10");
        tela.Find(BotaoPessoas).Click();

        CaixaDaPessoa(tela, "Diana Diretora").Change(false);
        tela.Find(Painel).Submit();

        Texto(tela.Find($"{Painel} [role=alert]")).Should().Be("Marque ao menos uma pessoa.");
        tela.Find(Painel).HasAttribute("hidden").Should().BeFalse();
        Consultas.Should().ContainSingle();

        // O "Filtrar" da barra do desktop também recusa, e o painel fica aberto com o erro.
        tela.Find(FormDoDesktop).Submit();
        Consultas.Should().ContainSingle();
        tela.Find(Painel).HasAttribute("hidden").Should().BeFalse();

        CaixaDaPessoa(tela, "Pedro Produção").Change(true);
        tela.Find(Painel).Submit();
        Consultas.Should().HaveCount(2);
        Consultas[1].PessoaIds.Should().Equal(Pedro.Id);
        tela.FindAll($"{Painel} [role=alert]").Should().BeEmpty();
        Resumo(tela).Should().StartWith("Pessoas: Pedro Produção · ");
    }

    [Fact]
    public void Area_sem_area_e_inativa()
    {
        var tela = Calendario("/atividades/calendario?data=2026-12-10");

        CampoArea(tela, FormDoDesktop).QuerySelectorAll("option").Select(o => o.TextContent)
            .Should().Equal("Todas as áreas", "Sem área", "Cível (inativa)", "Trabalhista");
        CampoArea(tela, Painel).QuerySelectorAll("option").Select(o => o.TextContent)
            .Should().Equal("Todas as áreas", "Sem área", "Cível (inativa)", "Trabalhista");

        CampoArea(tela, FormDoDesktop).Change(CalendarioSemArea);
        tela.Find(FormDoDesktop).Submit();

        Consultas[^1].SemArea.Should().BeTrue();
        Consultas[^1].AreaAtuacaoId.Should().BeNull();
        Resumo(tela).Should().Be("Pessoas: Minhas · Sem área · Só em aberto");

        CampoArea(tela, FormDoDesktop).Change(Civel.Id.ToString());
        tela.Find(FormDoDesktop).Submit();

        Consultas[^1].SemArea.Should().BeFalse();
        Consultas[^1].AreaAtuacaoId.Should().Be(Civel.Id);
        Resumo(tela).Should().Be("Pessoas: Minhas · Área: Cível · Só em aberto");
    }

    // O valor da opção "Sem área" no campo.
    private const string CalendarioSemArea = "sem-area";

    [Fact]
    public void Caixa_de_encerradas()
    {
        var tela = Calendario("/atividades/calendario?data=2026-12-10");
        var caixa = CaixaDeEncerradas(tela, FormDoDesktop);
        caixa.ParentElement!.GetAttribute("title").Should().Be(RotulosDoCalendario.DicaDasEncerradas);
        caixa.HasAttribute("checked").Should().BeFalse();

        caixa.Change(true);
        tela.Find(FormDoDesktop).Submit();

        Consultas[^1].IncluirEncerradasESuspensas.Should().BeTrue();
        Resumo(tela).Should().EndWith("· Com encerradas e suspensas");
        CaixaDeEncerradas(tela, Painel).HasAttribute("checked").Should().BeTrue();
    }

    [Fact]
    public void Filtro_so_vale_no_Filtrar_e_sobrevive_ao_periodo()
    {
        var tela = Calendario("/atividades/calendario?visao=mes&data=2026-12-10");
        CampoArea(tela, FormDoDesktop).Change(Trabalhista.Id.ToString());
        tela.Find(FormDoDesktop).Submit();
        Consultas[^1].AreaAtuacaoId.Should().Be(Trabalhista.Id);

        // Escolher outra área sem filtrar não vale na troca de mês.
        CampoArea(tela, FormDoDesktop).Change(CalendarioSemArea);
        Botao(tela, Desktop, "Próximo período").Click();

        Consultas[^1].De.Should().Be(new DateOnly(2026, 12, 28));
        Consultas[^1].AreaAtuacaoId.Should().Be(Trabalhista.Id);
        Consultas[^1].SemArea.Should().BeFalse();
        Resumo(tela).Should().Be("Pessoas: Minhas · Área: Trabalhista · Só em aberto");
    }

    [Fact]
    public void Abrir_e_fechar_descarta_o_nao_aplicado()
    {
        var tela = Calendario("/atividades/calendario?data=2026-12-10");
        tela.Find(BotaoFiltrosDoTablet).Click();
        CaixaDaPessoa(tela, "Jonas Silva").Change(true);
        CampoArea(tela, Painel).Change(Trabalhista.Id.ToString());
        CaixaDeEncerradas(tela, Painel).Change(true);

        tela.Find(BotaoFiltrosDoTablet).Click();   // fecha sem filtrar
        tela.Find(BotaoFiltrosDoTablet).Click();   // reabre

        CaixaDaPessoa(tela, "Jonas Silva").HasAttribute("checked").Should().BeFalse();
        CaixaDaPessoa(tela, "Diana Diretora").HasAttribute("checked").Should().BeTrue();
        CaixaDeEncerradas(tela, Painel).HasAttribute("checked").Should().BeFalse();
        AreaEscolhida(CampoArea(tela, Painel)).Should().Be("Todas as áreas");
        Consultas.Should().ContainSingle();
    }

    [Fact]
    public void Limpar_volta_ao_padrao()
    {
        var tela = Calendario("/atividades/calendario?data=2026-12-10");
        tela.Find(BotaoFiltrosDoTablet).Click();
        AtalhoDePessoas(tela, "Todas").Click();
        CampoArea(tela, Painel).Change(Trabalhista.Id.ToString());
        CaixaDeEncerradas(tela, Painel).Change(true);
        tela.Find(Painel).Submit();
        Consultas.Should().HaveCount(2);

        tela.Find(BotaoFiltrosDoTablet).Click();
        Clicar(tela, $"{Painel} .aj-painel__acoes", "Limpar");

        Consultas.Should().HaveCount(2);   // limpar não consulta
        AtalhoDePessoas(tela, "Minhas").GetAttribute("aria-pressed").Should().Be("true");
        CaixaDeEncerradas(tela, Painel).HasAttribute("checked").Should().BeFalse();
        AreaEscolhida(CampoArea(tela, Painel)).Should().Be("Todas as áreas");

        tela.Find(Painel).Submit();
        Consultas.Should().HaveCount(3);
        Consultas[2].PessoaIds.Should().Equal(Diana.Id);
        Consultas[2].AreaAtuacaoId.Should().BeNull();
        Consultas[2].IncluirEncerradasESuspensas.Should().BeFalse();
        Resumo(tela).Should().Be("Pessoas: Minhas · Todas as áreas · Só em aberto");
    }

    [Fact]
    public void Producao_sem_pessoas()
    {
        var tela = Calendario("/atividades/calendario?data=2026-12-10", AtorDaProducao);

        tela.FindAll("fieldset.aj-conjunto").Should().BeEmpty();
        tela.FindAll(BotaoPessoas).Should().BeEmpty();
        Resumo(tela).Should().Be("Todas as áreas · Só em aberto");
        Consultas.Should().ContainSingle().Which.PessoaIds.Should().BeNull();
        Despachante.Recebidas.OfType<ListarUsuarios>().Should().BeEmpty();
        tela.FindAll("header.aj-cabecalho a.aj-botao--primario").Should().BeEmpty();
        // O painel do tablet e do mobile tem a área e a caixa.
        tela.Find(BotaoFiltrosDoTablet).Click();
        tela.Find(Painel).QuerySelectorAll("label").Select(l => l.ClassName).Should().Equal("aj-campo-filtro", "aj-opcao");
    }

    [Fact]
    public void Inativa_aparece_marcavel()
    {
        var tela = Calendario("/atividades/calendario?data=2026-12-10");
        tela.Find(BotaoPessoas).Click();
        AtalhoDePessoas(tela, "Todas").Click();

        CaixaDaPessoa(tela, "Paula Antiga (inativo)").Change(false);
        tela.Find(Painel).Submit();

        Consultas[^1].PessoaIds.Should().BeEquivalentTo([Diana.Id, Jonas.Id, Pedro.Id]);
        Consultas[^1].SemResponsavel.Should().BeTrue();
        Resumo(tela).Should().StartWith("Pessoas: Todas menos Paula Antiga · ");
    }

    // ---- Guardado, carga e estados ----

    [Fact]
    public void Restaura_o_filtro_guardado()
    {
        Guardado.Guardar(new FiltroDoCalendarioAplicado(
            Trabalhista.Id, false, new PessoasDoCalendario(false, new HashSet<Guid> { Jonas.Id }, false), false));

        var tela = Calendario("/atividades/calendario?data=2026-12-10");

        var consulta = Consultas.Should().ContainSingle().Which;
        consulta.PessoaIds.Should().Equal(Jonas.Id);
        consulta.AreaAtuacaoId.Should().Be(Trabalhista.Id);
        Resumo(tela).Should().Be("Pessoas: Jonas Silva · Área: Trabalhista · Só em aberto");
        AreaEscolhida(CampoArea(tela, FormDoDesktop)).Should().Be("Trabalhista");
    }

    // A página lê sempre o endereço: o período guardado só vale para quem gera o link ("Lista | Calendário"). Assim o
    // Voltar do navegador até o endereço sem período mostra o mês de hoje, e não o último período visto.
    [Fact]
    public void Sem_periodo_no_endereco_abre_o_mes_de_hoje_mesmo_com_periodo_guardado()
    {
        Guardado.Guardar(PeriodoDoCalendario.Ler("semana", "2026-12-10", Hoje()));

        var tela = Calendario("/atividades/calendario");
        var periodo = PeriodoDoCalendario.Ler(null, null, Hoje());

        Consultas.Should().ContainSingle().Which.De.Should().Be(periodo.InicioDaConsulta);
        tela.FindAll(".aj-mes").Should().ContainSingle();

        Botao(tela, Desktop, "Próximo período").Click();
        Navegacao.NavigateTo("/atividades/calendario");   // o Voltar do navegador

        Consultas[^1].De.Should().Be(periodo.InicioDaConsulta);
    }

    // No desktop a área e a caixa ficam na barra, fora do painel: abrir e fechar as pessoas não as desfaz.
    [Fact]
    public void Botao_Pessoas_do_desktop_mantem_a_area_e_a_caixa_da_barra()
    {
        var tela = Calendario("/atividades/calendario?data=2026-12-10");
        CampoArea(tela, FormDoDesktop).Change(Trabalhista.Id.ToString());
        CaixaDeEncerradas(tela, FormDoDesktop).Change(true);

        tela.Find(BotaoPessoas).Click();
        CaixaDaPessoa(tela, "Jonas Silva").Change(true);
        CaixaDaPessoa(tela, "Diana Diretora").KeyDown(new KeyboardEventArgs { Key = "Escape" });   // fecha: as pessoas voltam
        tela.Find(BotaoPessoas).Click();

        AreaEscolhida(CampoArea(tela, FormDoDesktop)).Should().Be("Trabalhista");
        CaixaDeEncerradas(tela, FormDoDesktop).HasAttribute("checked").Should().BeTrue();
        CaixaDaPessoa(tela, "Jonas Silva").HasAttribute("checked").Should().BeFalse();

        CaixaDaPessoa(tela, "Pedro Produção").Change(true);
        tela.Find(Painel).Submit();

        Consultas[^1].AreaAtuacaoId.Should().Be(Trabalhista.Id);
        Consultas[^1].IncluirEncerradasESuspensas.Should().BeTrue();
        Consultas[^1].PessoaIds.Should().BeEquivalentTo([Diana.Id, Pedro.Id]);
    }

    [Fact]
    public void Filtrar_e_trocar_periodo_guardam()
    {
        var tela = Calendario("/atividades/calendario?visao=mes&data=2026-12-10");
        CampoArea(tela, FormDoDesktop).Change(Trabalhista.Id.ToString());
        CaixaDeEncerradas(tela, FormDoDesktop).Change(true);
        tela.Find(FormDoDesktop).Submit();

        Guardado.Filtro.Should().NotBeNull();
        Guardado.Filtro!.AreaAtuacaoId.Should().Be(Trabalhista.Id);
        Guardado.Filtro.IncluirEncerradasESuspensas.Should().BeTrue();
        Guardado.Filtro.Pessoas!.EhMinhas(Diana.Id).Should().BeTrue();

        Botao(tela, Desktop, "Próximo período").Click();

        Guardado.Periodo!.Endereco.Should().Be("/atividades/calendario?visao=mes&data=2027-01-10");
    }

    [Fact]
    public void Resposta_antiga_descartada()
    {
        var tela = Calendario("/atividades/calendario?visao=semana&data=2026-12-10");
        var velha = new TaskCompletionSource<Resultado<IReadOnlyList<AtividadeNoCalendario>>>();
        var nova = new TaskCompletionSource<Resultado<IReadOnlyList<AtividadeNoCalendario>>>();

        Despachante.RespondeDepois<ListarAtividadesDoCalendario, Resultado<IReadOnlyList<AtividadeNoCalendario>>>(velha.Task);
        Botao(tela, Desktop, "Próximo período").Click();
        tela.Markup.Should().Contain("Carregando…");
        Despachante.RespondeDepois<ListarAtividadesDoCalendario, Resultado<IReadOnlyList<AtividadeNoCalendario>>>(nova.Task);
        Botao(tela, Desktop, "Próximo período").Click();

        nova.SetResult(Atividades(Atividade("Da semana nova", new DateOnly(2026, 12, 22))));
        velha.SetResult(Atividades(Atividade("Da semana velha", new DateOnly(2026, 12, 15))));

        tela.WaitForAssertion(() => tela.Markup.Should().Contain("Da semana nova"));
        tela.Markup.Should().NotContain("Da semana velha").And.NotContain("Carregando…");
        Consultas.Should().HaveCount(3);
    }

    [Fact]
    public void Erro_e_tentar_de_novo()
    {
        Responder(AtorDaDiretoria, Resultado<IReadOnlyList<AtividadeNoCalendario>>.Falha(TipoErro.Validacao, "Falha de teste."));
        Navegacao.NavigateTo("/atividades/calendario?visao=mes&data=2026-12-10");
        var tela = Desenhar<ComBarraSuperior<AtividadesCalendario>>();

        tela.FindComponents<EstadoDaLista>().Should().ContainSingle().Which.Instance.Erro.Should().Be("Falha de teste.");
        tela.FindAll(".aj-mes, .aj-semana, .aj-faixa-dias--mes").Should().BeEmpty();
        tela.FindAll(Desktop).Should().ContainSingle();

        Despachante.Responde<ListarAtividadesDoCalendario, Resultado<IReadOnlyList<AtividadeNoCalendario>>>(
            Atividades(Atividade("Contestação", new DateOnly(2026, 12, 10))));
        tela.FindAll("button").Single(b => b.TextContent == "Tentar de novo").Click();

        tela.WaitForAssertion(() => tela.FindAll(".aj-mes").Should().ContainSingle());
        tela.Markup.Should().Contain("Contestação").And.NotContain("Falha de teste.");
        Consultas.Should().HaveCount(2);
        Consultas[1].De.Should().Be(Consultas[0].De);
    }

    [Fact]
    public void Acesso_encerrado()
    {
        Responder(AtorDaDiretoria, Resultado<IReadOnlyList<AtividadeNoCalendario>>.Falha(TipoErro.AcessoNegado, "Acesso negado."));
        Navegacao.NavigateTo("/atividades/calendario?visao=mes&data=2026-12-10");

        var tela = Desenhar<ComBarraSuperior<AtividadesCalendario>>();

        tela.Markup.Should().Contain("Seu acesso foi encerrado. Entre novamente.");
        tela.FindAll(".aj-barra-filtros, .aj-barra-superior__periodo, .aj-mes, p.aj-ajuda").Should().BeEmpty();
    }

    [Fact]
    public void Recado_da_exclusao_aparece()
    {
        Services.GetRequiredService<Recados>().Deixar("Atividade excluída.");

        var tela = Calendario("/atividades/calendario?visao=mes&data=2026-12-10");

        Texto(tela.Find("p.aj-aviso.aj-aviso--sucesso")).Should().Be("Atividade excluída.");
        Services.GetRequiredService<Recados>().Retirar().Should().BeNull();

        Botao(tela, Desktop, "Próximo período").Click();
        tela.FindAll("p.aj-aviso.aj-aviso--sucesso").Should().BeEmpty();
    }

    [Fact]
    public void Nova_atividade_leva_a_origem()
    {
        var tela = Calendario("/atividades/calendario?visao=mes&data=2026-12-10");

        tela.Find("header.aj-cabecalho a.aj-botao--primario").GetAttribute("href")
            .Should().Be("/atividades/nova?de=calendario&visao=mes&data=2026-12-10");
    }

    [Fact]
    public void Cartao_leva_a_ficha_com_a_origem()
    {
        var atividade = Atividade("Contestação", new DateOnly(2026, 12, 10));
        var tela = Calendario("/atividades/calendario?visao=semana&data=2026-12-10", AtorDaDiretoria, atividade);

        tela.FindAll($"a[href='/atividades/{atividade.Id}?de=calendario&visao=semana&data=2026-12-10']").Should().NotBeEmpty();
    }

    // ---- Lista | Calendário ----

    private const string ListaOuCalendario = "[role=group][aria-label='Como ver as atividades']";

    [Fact]
    public void No_calendario_Lista_volta_a_lista_e_o_filtro_fica()
    {
        var tela = Calendario("/atividades/calendario?visao=mes&data=2026-12-10");
        var grupos = tela.FindAll(ListaOuCalendario);
        grupos.Should().HaveCount(2);
        grupos.Select(g => g.QuerySelector("button[aria-pressed=true]")!.TextContent).Should().Equal("Calendário", "Calendário");
        // Na barra do mobile, antes das visões.
        tela.Find("header.aj-barra-superior").QuerySelector(ListaOuCalendario)!.NextElementSibling!
            .GetAttribute("aria-label").Should().Be("Visualização");
        CampoArea(tela, FormDoDesktop).Change(Trabalhista.Id.ToString());
        tela.Find(FormDoDesktop).Submit();

        // O botão da página atual não navega.
        tela.Find(ListaOuCalendario).QuerySelectorAll("button").Single(b => b.TextContent == "Calendário").Click();
        Endereco.Should().EndWith("/atividades/calendario?visao=mes&data=2026-12-10");

        Guardado.Endereco.Should().Be("/atividades/calendario?visao=mes&data=2026-12-10");
        tela.Find(ListaOuCalendario).QuerySelectorAll("button").Single(b => b.TextContent == "Lista").Click();

        Endereco.Should().EndWith("/atividades");
        Guardado.Filtro.Should().NotBeNull();
        Guardado.Filtro!.AreaAtuacaoId.Should().Be(Trabalhista.Id);
    }

    [Fact]
    public void Falha_das_pessoas_ou_das_areas_avisa_e_consulta_mesmo_assim()
    {
        Responder(AtorDaDiretoria, Atividades());
        Despachante
            .Responde<ListarUsuarios, Resultado<IReadOnlyList<UsuarioResumo>>>(
                Resultado<IReadOnlyList<UsuarioResumo>>.Falha(TipoErro.Validacao, "Sem usuários."))
            .Responde<ListarAreasAtuacao, Resultado<IReadOnlyList<AreaAtuacaoResumo>>>(
                Resultado<IReadOnlyList<AreaAtuacaoResumo>>.Falha(TipoErro.Validacao, "Sem áreas."));
        Navegacao.NavigateTo("/atividades/calendario?visao=mes&data=2026-12-10");

        var tela = Desenhar<ComBarraSuperior<AtividadesCalendario>>();

        tela.Markup.Should().Contain("Sem usuários.").And.Contain("Sem áreas.");
        Consultas.Should().ContainSingle().Which.PessoaIds.Should().Equal(Diana.Id);
        tela.FindAll(".aj-mes").Should().ContainSingle();
    }
}
