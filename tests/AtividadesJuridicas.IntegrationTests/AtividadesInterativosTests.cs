using System.Text.RegularExpressions;
using AngleSharp.Dom;
using AngleSharp.Html.Dom;
using AtividadesJuridicas.Application.Atividades;
using AtividadesJuridicas.Application.Comum;
using AtividadesJuridicas.Application.Identidade;
using AtividadesJuridicas.Domain.Atividades;
using AtividadesJuridicas.Domain.Identidade;
using AtividadesJuridicas.Web.Components.Atividades;
using AtividadesJuridicas.Web.Components.Pages;
using AtividadesJuridicas.Web.Infra;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;

namespace AtividadesJuridicas.IntegrationTests;

public class AtividadesInterativosTests : TelaInterativa
{
    private static readonly AtividadeResumo Contestacao = new(
        Guid.Parse("0199a3f2-7c1e-7000-8000-0000000000f1"), "Contestação — cobrança de ISS", StatusAtividade.EmAndamento,
        new DateOnly(2026, 10, 6), true, "Construtora Serra Azul Ltda.", "Serra Azul × Município — ISS", "Tributário",
        ["Pedro Produção"], "Diana Diretora", 2, false);

    private static readonly UsuarioResumo Diana = new(
        AtorDaDiretoria.Id, "Diana Diretora", "diana@x.com", AtorDaDiretoria.PerfilId, "Diretoria", TipoPerfil.Diretoria, null, true, null);

    private static readonly UsuarioResumo Pedro = new(
        AtorDaProducao.Id, "Pedro Produção", "pedro@x.com", AtorDaProducao.PerfilId, "Produção", TipoPerfil.Producao, null, true, null);

    // Uma atividade na página; o escopo do usuário tem 8, uma atrasada.
    private static PaginaDeAtividades Pagina() => new([Contestacao], 1, 1, 20, 8, 1);

    // Três páginas de 20 (45 atividades no escopo, uma atrasada), com o número que a consulta pediu.
    private static PaginaDeAtividades PaginaDeTres(int numero) => new([Contestacao], 45, numero, 20, 45, 1);

    private const string Painel = "form#filtros-de-atividades";
    private const string BotaoQueAbre = "button[aria-controls=filtros-de-atividades]";

    private IRenderedComponent<Atividades> Lista(UsuarioAutenticado ator)
    {
        Despachante
            .Responde<ObterMeuAcesso, UsuarioAutenticado?>(ator)
            .Responde<ListarUsuarios, Resultado<IReadOnlyList<UsuarioResumo>>>(Resultado<IReadOnlyList<UsuarioResumo>>.Ok([Diana, Pedro]))
            .Responde<ListarAtividades, Resultado<PaginaDeAtividades>>(Resultado<PaginaDeAtividades>.Ok(Pagina()));
        return Desenhar<Atividades>();
    }

    private IRenderedComponent<Atividades> ListaDeTresPaginas(UsuarioAutenticado ator)
    {
        Despachante
            .Responde<ObterMeuAcesso, UsuarioAutenticado?>(ator)
            .Responde<ListarUsuarios, Resultado<IReadOnlyList<UsuarioResumo>>>(Resultado<IReadOnlyList<UsuarioResumo>>.Ok([Diana, Pedro]))
            .Responde<ListarAtividades, Resultado<PaginaDeAtividades>>(c => Resultado<PaginaDeAtividades>.Ok(PaginaDeTres(c.Pagina)));
        return Desenhar<Atividades>();
    }

    private ListarAtividades UltimaConsulta => Despachante.Recebidas.OfType<ListarAtividades>().Last();

    // ---- Lista | Calendário (#6) ----

    private const string ListaOuCalendario = "[role=group][aria-label='Como ver as atividades']";

    private IRenderedComponent<ComBarraSuperior<Atividades>> ListaComBarra()
    {
        Despachante
            .Responde<ObterMeuAcesso, UsuarioAutenticado?>(AtorDaDiretoria)
            .Responde<ListarUsuarios, Resultado<IReadOnlyList<UsuarioResumo>>>(Resultado<IReadOnlyList<UsuarioResumo>>.Ok([Diana, Pedro]))
            .Responde<ListarAtividades, Resultado<PaginaDeAtividades>>(Resultado<PaginaDeAtividades>.Ok(Pagina()));
        Services.GetRequiredService<NavigationManager>().NavigateTo("/atividades");
        return Desenhar<ComBarraSuperior<Atividades>>();
    }

    [Fact]
    public void Lista_mostra_o_controle_com_Lista_pressionada()
    {
        var tela = ListaComBarra();

        var grupos = tela.FindAll(ListaOuCalendario);
        grupos.Should().HaveCount(2);
        foreach (var grupo in grupos)
        {
            grupo.ClassName.Should().Be("aj-segmentado aj-segmentado--recuado");
            grupo.QuerySelectorAll("button").Select(b => (b.TextContent, b.GetAttribute("aria-pressed")))
                .Should().Equal(("Lista", "true"), ("Calendário", "false"));
        }
        // Um no cabeçalho e outro na barra do mobile, antes da busca.
        tela.Find("header.aj-cabecalho").QuerySelectorAll(ListaOuCalendario).Should().ContainSingle();
        tela.Find("header.aj-barra-superior").QuerySelector(ListaOuCalendario)!.NextElementSibling!.ClassName
            .Should().Be("aj-barra-superior__busca");
    }

    [Fact]
    public void Calendario_leva_ao_ultimo_periodo_guardado()
    {
        var tela = ListaComBarra();
        Services.GetRequiredService<CalendarioDeAtividadesGuardado>()
            .Guardar(PeriodoDoCalendario.Ler("semana", "2026-12-10", new DateOnly(2026, 12, 14)));

        tela.Find(ListaOuCalendario).QuerySelectorAll("button").Single(b => b.TextContent == "Calendário").Click();

        Services.GetRequiredService<NavigationManager>().Uri.Should().EndWith("/atividades/calendario?visao=semana&data=2026-12-10");
    }

    [Fact]
    public void Calendario_sem_guardado_vai_a_rota()
    {
        var tela = ListaComBarra();

        tela.Find(ListaOuCalendario).QuerySelectorAll("button").Single(b => b.TextContent == "Calendário").Click();

        Services.GetRequiredService<NavigationManager>().Uri.Should().EndWith("/atividades/calendario");
    }

    [Fact]
    public void Lista_pressionada_nao_navega()
    {
        var tela = ListaComBarra();
        var navegacao = Services.GetRequiredService<NavigationManager>();
        navegacao.NavigateTo("/atividades?situacao=feita");

        tela.Find(ListaOuCalendario).QuerySelectorAll("button").Single(b => b.TextContent == "Lista").Click();

        navegacao.Uri.Should().EndWith("/atividades?situacao=feita");
    }

    private static IElement Chip(IRenderedComponent<Atividades> tela, string rotulo) =>
        tela.FindAll(".aj-chips button").Single(b => b.TextContent == rotulo);

    // Um campo pelo nome ("Situação", "Responsável", "Revisor"), na barra do desktop ou no painel de filtros.
    private static IElement Campo(IRenderedComponent<Atividades> tela, string formulario, string nome) =>
        tela.Find(formulario).QuerySelectorAll("label.aj-campo-filtro")
            .Single(l => l.QuerySelector("span")!.TextContent == nome).QuerySelector("select")!;

    private static IElement CampoDaBarra(IRenderedComponent<Atividades> tela, string nome) => Campo(tela, "form.aj-barra-filtros", nome);

    private static IElement CampoDoPainel(IRenderedComponent<Atividades> tela, string nome) => Campo(tela, "form#filtros-de-atividades", nome);

    // O valor que o navegador mostraria: a opção marcada ou, sem nenhuma, a primeira.
    private static string Escolhida(IElement select) => ((IHtmlSelectElement)select).Value ?? "";

    private static string Texto(IElement elemento) => Regex.Replace(elemento.TextContent, "\\s+", " ").Trim();

    [Fact]
    public void Chip_de_situacao_busca_na_hora_mantendo_a_busca_e_o_responsavel()
    {
        var tela = Lista(AtorDaDiretoria);
        // A busca e o responsável aplicados pelo "Buscar" da barra do desktop.
        tela.Find("form.aj-barra-filtros input[type=text]").Change("contestação");
        CampoDaBarra(tela, "Responsável").Change(Pedro.Id.ToString());
        tela.Find("form.aj-barra-filtros").Submit();

        Chip(tela, "Feitas").Click();

        var consulta = UltimaConsulta;
        consulta.Status.Should().Be(StatusAtividade.Feita);
        consulta.Prazo.Should().BeNull();
        consulta.Busca.Should().Be("contestação");
        consulta.ResponsavelId.Should().Be(Pedro.Id);
        consulta.Pagina.Should().Be(1);
        Chip(tela, "Feitas").GetAttribute("aria-pressed").Should().Be("true");
        Chip(tela, "Todas · 8").GetAttribute("aria-pressed").Should().Be("false");
        // O campo do desktop mostra o mesmo estado que o chip.
        CampoDaBarra(tela, "Situação").QuerySelector("option[selected]")!.TextContent.Should().Be("Feita");
        CampoDaBarra(tela, "Responsável").QuerySelector("option[selected]")!.TextContent.Should().Be("Pedro Produção");
    }

    [Fact]
    public void Atrasadas_liga_so_atrasadas_e_limpa_a_situacao_e_Todas_limpa_os_dois()
    {
        var tela = Lista(AtorDaDiretoria);
        Chip(tela, "Feitas").Click();

        Chip(tela, "Atrasadas · 1").Click();

        UltimaConsulta.Status.Should().BeNull();
        UltimaConsulta.Prazo.Should().Be(PrazoDoFiltro.Atrasadas);
        Chip(tela, "Atrasadas · 1").GetAttribute("aria-pressed").Should().Be("true");
        Chip(tela, "Feitas").GetAttribute("aria-pressed").Should().Be("false");
        Escolhida(CampoDaBarra(tela, "Prazo")).Should().Be("atrasadas");

        Chip(tela, "Concluídas").Click();

        UltimaConsulta.Status.Should().Be(StatusAtividade.Concluida);
        UltimaConsulta.Prazo.Should().BeNull();

        Chip(tela, "Todas · 8").Click();

        UltimaConsulta.Status.Should().BeNull();
        UltimaConsulta.Prazo.Should().BeNull();
        Chip(tela, "Todas · 8").GetAttribute("aria-pressed").Should().Be("true");
        Escolhida(CampoDaBarra(tela, "Prazo")).Should().BeEmpty();
    }

    [Fact]
    public void Painel_de_filtros_abre_filtrar_aplica_e_fecha_e_limpar_limpa_sem_tirar_a_busca()
    {
        var tela = Lista(AtorDaDiretoria);
        tela.Find("form.aj-linha-filtros input").Change("minuta");
        Texto(tela.Find("button[aria-controls=filtros-de-atividades]")).Should().Be("Mais filtros");
        tela.Find(Painel).HasAttribute("hidden").Should().BeTrue();

        tela.Find("button[aria-controls=filtros-de-atividades]").Click();

        tela.Find("button[aria-controls=filtros-de-atividades]").GetAttribute("aria-expanded").Should().Be("true");
        tela.Find(Painel).HasAttribute("hidden").Should().BeFalse();
        SeletoresFocados.Should().Equal(CamposDoPainel("filtros-de-atividades"));
        CampoDoPainel(tela, "Situação").QuerySelectorAll("option").Select(o => o.TextContent).Should().Equal(
            "Todas", "Em aberto", "Pendentes de conclusão (inclui as suspensas)", "Criada", "Em andamento", "Suspensa", "Cancelada",
            "Reaberta", "Para correção", "Corrigida", "Feita", "Concluída");
        CampoDoPainel(tela, "Situação").Change("criada");
        CampoDoPainel(tela, "Revisor").Change(Diana.Id.ToString());
        tela.Find("form#filtros-de-atividades").Submit();

        UltimaConsulta.Status.Should().Be(StatusAtividade.Criada);
        UltimaConsulta.RevisorId.Should().Be(Diana.Id);
        UltimaConsulta.Busca.Should().Be("minuta");
        tela.Find(Painel).HasAttribute("hidden").Should().BeTrue();
        tela.Find("button[aria-controls=filtros-de-atividades]").GetAttribute("aria-expanded").Should().Be("false");
        SeletoresFocados.Should().Equal(CamposDoPainel("filtros-de-atividades"), BotaoDoPainel("filtros-de-atividades"));

        tela.Find("button[aria-controls=filtros-de-atividades]").Click();
        Escolhida(CampoDoPainel(tela, "Situação")).Should().Be("criada");
        Escolhida(CampoDoPainel(tela, "Revisor")).Should().Be(Diana.Id.ToString());
        var consultas = Despachante.Recebidas.OfType<ListarAtividades>().Count();
        tela.Find("form#filtros-de-atividades").QuerySelectorAll("button").Single(b => b.TextContent == "Limpar").Click();

        Despachante.Recebidas.OfType<ListarAtividades>().Should().HaveCount(consultas);   // limpar não consulta
        CampoDoPainel(tela, "Situação").QuerySelector("option[selected]")!.TextContent.Should().Be("Todas");
        Escolhida(CampoDoPainel(tela, "Situação")).Should().BeEmpty();
        Escolhida(CampoDoPainel(tela, "Revisor")).Should().BeEmpty();
        tela.Find("form#filtros-de-atividades").Submit();
        UltimaConsulta.Status.Should().BeNull();
        UltimaConsulta.RevisorId.Should().BeNull();
        UltimaConsulta.ResponsavelId.Should().BeNull();
        UltimaConsulta.Prazo.Should().BeNull();
        UltimaConsulta.Busca.Should().Be("minuta");
    }

    [Fact]
    public void Producao_tem_o_botao_mais_filtros_e_o_painel_sem_responsavel_nem_revisor()
    {
        var tela = Lista(AtorDaProducao);
        Texto(tela.Find("button[aria-controls=filtros-de-atividades]")).Should().Be("Mais filtros");

        tela.Find("button[aria-controls=filtros-de-atividades]").Click();

        var painel = tela.Find("form#filtros-de-atividades").TextContent;
        painel.Should().Contain("Situação").And.Contain("Prazo").And.Contain("Só urgentes").And.Contain("Filtrar");
        painel.Should().NotContain("Responsável").And.NotContain("Revisor").And.NotContain("Só as minhas");
        Despachante.Recebidas.OfType<ListarUsuarios>().Should().BeEmpty();
    }

    [Fact]
    public void Diretoria_com_responsavel_escolhido_continua_vendo_o_total_do_escritorio_no_subtitulo()
    {
        var tela = Lista(AtorDaDiretoria);
        CampoDaBarra(tela, "Responsável").Change(Pedro.Id.ToString());

        tela.Find("form.aj-barra-filtros").Submit();

        UltimaConsulta.ResponsavelId.Should().Be(Pedro.Id);
        // O subtítulo é o escopo (NoEscopo); a paginação é o que casou com o filtro (Total).
        Texto(tela.Find("header.aj-cabecalho p.aj-subtitulo")).Should().Be("8 atividades · 1 atrasada");
        Texto(tela.Find(".aj-paginacao .aj-subtitulo")).Should().Be("Página 1 de 1 · 1 atividade");
    }

    [Fact]
    public void Falha_da_consulta_mostra_o_erro_sem_subtitulo_nem_numeros_e_tentar_de_novo_recarrega()
    {
        Despachante
            .Responde<ObterMeuAcesso, UsuarioAutenticado?>(AtorDaDiretoria)
            .Responde<ListarUsuarios, Resultado<IReadOnlyList<UsuarioResumo>>>(Resultado<IReadOnlyList<UsuarioResumo>>.Ok([Diana, Pedro]))
            .Responde<ListarAtividades, Resultado<PaginaDeAtividades>>(
                Resultado<PaginaDeAtividades>.Falha(TipoErro.Validacao, "Falha de teste."));
        var tela = Desenhar<Atividades>();

        tela.Markup.Should().Contain("Falha de teste.").And.Contain(">Tentar de novo</button>");
        tela.Markup.Should().NotContain("Nenhuma atividade.").And.NotContain("Página 1");
        tela.FindAll("header.aj-cabecalho p.aj-subtitulo").Should().BeEmpty();
        tela.FindAll(".aj-chips button").Take(2).Select(b => b.TextContent).Should().Equal("Todas", "Atrasadas");

        Despachante.Responde<ListarAtividades, Resultado<PaginaDeAtividades>>(Resultado<PaginaDeAtividades>.Ok(Pagina()));
        tela.FindAll("button").Single(b => b.TextContent == "Tentar de novo").Click();

        tela.WaitForAssertion(() => Texto(tela.Find("header.aj-cabecalho p.aj-subtitulo")).Should().Be("8 atividades · 1 atrasada"));
        tela.FindAll(".aj-chips button").Take(2).Select(b => b.TextContent).Should().Equal("Todas · 8", "Atrasadas · 1");
        tela.Markup.Should().Contain("Contestação — cobrança de ISS").And.NotContain("Falha de teste.");
    }

    [Fact]
    public void Clique_num_chip_com_outra_consulta_em_curso_nao_dispara_outra()
    {
        var tela = Lista(AtorDaDiretoria);
        var resposta = new TaskCompletionSource<Resultado<PaginaDeAtividades>>();
        Despachante.RespondeDepois<ListarAtividades, Resultado<PaginaDeAtividades>>(resposta.Task);

        Chip(tela, "Feitas").Click();
        Chip(tela, "Concluídas").Click();

        Despachante.Recebidas.OfType<ListarAtividades>().Should().HaveCount(2);   // a carga inicial e a de "Feitas"
        resposta.SetResult(Resultado<PaginaDeAtividades>.Ok(Pagina()));
        tela.WaitForAssertion(() => Chip(tela, "Feitas").GetAttribute("aria-pressed").Should().Be("true"));
        Chip(tela, "Concluídas").GetAttribute("aria-pressed").Should().Be("false");
        UltimaConsulta.Status.Should().Be(StatusAtividade.Feita);
    }

    // Abrir leva o foco ao primeiro campo do painel (a Situação); Esc com o foco num campo fecha sem consultar, devolve
    // os campos ao aplicado e o foco ao botão que abre o painel.
    [Fact]
    public void Painel_abre_com_o_foco_no_primeiro_campo_e_esc_fecha_sem_consultar_e_devolve_o_foco_ao_botao()
    {
        var tela = Lista(AtorDaDiretoria);
        tela.Find(Painel).HasAttribute("hidden").Should().BeTrue();

        tela.Find(BotaoQueAbre).Click();

        SeletoresFocados.Should().Equal(CamposDoPainel("filtros-de-atividades"));
        tela.Find(CamposDoPainel("filtros-de-atividades")).ParentElement!.QuerySelector("span")!.TextContent.Should().Be("Situação");
        var consultas = Despachante.Recebidas.OfType<ListarAtividades>().Count();
        CampoDoPainel(tela, "Situação").Change("criada");

        CampoDoPainel(tela, "Situação").KeyDown(new KeyboardEventArgs { Key = "Escape" });

        tela.Find(Painel).HasAttribute("hidden").Should().BeTrue();
        tela.Find(BotaoQueAbre).GetAttribute("aria-expanded").Should().Be("false");
        SeletoresFocados.Should().Equal(CamposDoPainel("filtros-de-atividades"), BotaoDoPainel("filtros-de-atividades"));
        Despachante.Recebidas.OfType<ListarAtividades>().Should().HaveCount(consultas);   // fechar não consulta
        Escolhida(CampoDoPainel(tela, "Situação")).Should().BeEmpty();   // de volta ao aplicado: nenhuma
    }

    // Review Focus 5: o que se escolhe no painel e não se aplica não vale na troca de página nem de chip, e o painel
    // reaberto mostra o filtro aplicado, e não o que ficou escolhido.
    [Fact]
    public void Filtro_escolhido_no_painel_e_nao_aplicado_nao_vale_na_troca_de_pagina_nem_de_chip_e_reabrir_mostra_o_aplicado()
    {
        var tela = ListaDeTresPaginas(AtorDaDiretoria);
        tela.Find(BotaoQueAbre).Click();
        CampoDoPainel(tela, "Responsável").Change(Pedro.Id.ToString());
        CampoDoPainel(tela, "Revisor").Change(Diana.Id.ToString());
        CampoDoPainel(tela, "Prazo").Change("atrasadas");
        tela.Find(BotaoQueAbre).Click();   // fecha sem filtrar

        tela.Find(".aj-so-tablet .aj-paginacao__proxima").Click();

        UltimaConsulta.Pagina.Should().Be(2);
        UltimaConsulta.ResponsavelId.Should().BeNull();
        UltimaConsulta.RevisorId.Should().BeNull();
        UltimaConsulta.Prazo.Should().BeNull();

        // Com o painel aberto e um revisor escolhido sem filtrar, o chip também consulta com o aplicado.
        tela.Find(BotaoQueAbre).Click();
        CampoDoPainel(tela, "Revisor").Change(Diana.Id.ToString());
        Chip(tela, "Feitas").Click();

        UltimaConsulta.Status.Should().Be(StatusAtividade.Feita);
        UltimaConsulta.Pagina.Should().Be(1);
        UltimaConsulta.RevisorId.Should().BeNull();

        // Fechado e reaberto, o painel mostra o aplicado: a situação do chip, nenhum responsável, nenhum revisor.
        tela.Find(BotaoQueAbre).Click();
        tela.Find(BotaoQueAbre).Click();
        Escolhida(CampoDoPainel(tela, "Situação")).Should().Be("feita");
        Escolhida(CampoDoPainel(tela, "Responsável")).Should().BeEmpty();
        Escolhida(CampoDoPainel(tela, "Revisor")).Should().BeEmpty();
        Escolhida(CampoDoPainel(tela, "Prazo")).Should().BeEmpty();
    }

    // A busca digitada e os campos da barra trocados sem "Buscar" não valem no chip nem na troca de página: a consulta
    // lê o filtro aplicado.
    [Fact]
    public void Busca_e_campos_trocados_sem_buscar_nao_valem_no_chip_nem_na_troca_de_pagina()
    {
        var tela = ListaDeTresPaginas(AtorDaDiretoria);
        tela.Find("form.aj-linha-filtros input").Change("contestação");
        CampoDaBarra(tela, "Responsável").Change(Pedro.Id.ToString());

        Chip(tela, "Feitas").Click();

        UltimaConsulta.Status.Should().Be(StatusAtividade.Feita);
        UltimaConsulta.Busca.Should().BeNull();
        UltimaConsulta.ResponsavelId.Should().BeNull();

        tela.Find(".aj-so-tablet .aj-paginacao__proxima").Click();

        UltimaConsulta.Pagina.Should().Be(2);
        UltimaConsulta.Status.Should().Be(StatusAtividade.Feita);
        UltimaConsulta.Busca.Should().BeNull();
        UltimaConsulta.ResponsavelId.Should().BeNull();

        // Aplicado pelo Enter da busca do tablet, vale: a busca e o responsável que estão nos campos.
        tela.Find("form.aj-linha-filtros").Submit();

        UltimaConsulta.Pagina.Should().Be(1);
        UltimaConsulta.Busca.Should().Be("contestação");
        UltimaConsulta.ResponsavelId.Should().Be(Pedro.Id);
        UltimaConsulta.Status.Should().Be(StatusAtividade.Feita);
    }

    private NavigationManager Navegacao => Services.GetRequiredService<NavigationManager>();

    private List<ListarAtividades> Consultas => [.. Despachante.Recebidas.OfType<ListarAtividades>()];

    // A lista aberta por um endereço com ?situacao=.
    private IRenderedComponent<Atividades> ListaEm(string endereco, UsuarioAutenticado ator)
    {
        Navegacao.NavigateTo(endereco);
        return Lista(ator);
    }

    private static IEnumerable<string> RotulosDosChips<T>(IRenderedComponent<T> tela, string grupo) where T : IComponent =>
        tela.FindAll($"{grupo} button").Skip(2).Select(b => b.TextContent);

    [Fact]
    public void Chips_do_tablet_e_do_mobile()
    {
        var tela = Lista(AtorDaDiretoria);

        RotulosDosChips(tela, ".aj-so-tablet .aj-chips").Should().Equal(
            "Em andamento", "Feitas", "Para correção", "Corrigidas", "Concluídas");
        // Os do mobile ficam na barra superior, que só existe com o layout.
        var comBarra = Desenhar<ComBarraSuperior<Atividades>>();
        RotulosDosChips(comBarra, ".aj-chips--barra").Should().Equal("Em andamento", "Feitas", "Para correção", "Concluídas");
    }

    [Fact]
    public void Url_com_situacao_abre_filtrada()
    {
        var tela = ListaEm("/atividades?situacao=suspensa", AtorDaDiretoria);

        Consultas.Should().ContainSingle();
        UltimaConsulta.Status.Should().Be(StatusAtividade.Suspensa);
        UltimaConsulta.Grupo.Should().BeNull();
        Escolhida(CampoDaBarra(tela, "Situação")).Should().Be("suspensa");
        Escolhida(CampoDoPainel(tela, "Situação")).Should().Be("suspensa");
        tela.FindAll(".aj-chips button").Should().OnlyContain(b => b.GetAttribute("aria-pressed") == "false");
    }

    [Fact]
    public void Url_em_aberto()
    {
        var tela = ListaEm("/atividades?situacao=em-aberto", AtorDaDiretoria);

        Consultas.Should().ContainSingle();
        UltimaConsulta.Grupo.Should().Be(GrupoDeSituacao.EmAberto);
        UltimaConsulta.Status.Should().BeNull();
        CampoDaBarra(tela, "Situação").QuerySelector("option[selected]")!.TextContent.Should().Be("Em aberto");
        Chip(tela, "Todas · 8").GetAttribute("aria-pressed").Should().Be("false");

        // Um chip de situação troca o grupo pela situação.
        Chip(tela, "Feitas").Click();

        UltimaConsulta.Status.Should().Be(StatusAtividade.Feita);
        UltimaConsulta.Grupo.Should().BeNull();
    }

    [Fact]
    public void Url_desconhecida_abre_Todas()
    {
        var tela = ListaEm("/atividades?situacao=xyz", AtorDaDiretoria);

        Consultas.Should().ContainSingle();
        UltimaConsulta.Status.Should().BeNull();
        UltimaConsulta.Grupo.Should().BeNull();
        Chip(tela, "Todas · 8").GetAttribute("aria-pressed").Should().Be("true");
        Escolhida(CampoDaBarra(tela, "Situação")).Should().BeEmpty();
    }

    [Fact]
    public void Painel_filtra_por_em_aberto()
    {
        var tela = Lista(AtorDaDiretoria);
        tela.Find(BotaoQueAbre).Click();

        CampoDoPainel(tela, "Situação").Change("em-aberto");
        tela.Find(Painel).Submit();

        UltimaConsulta.Grupo.Should().Be(GrupoDeSituacao.EmAberto);
        UltimaConsulta.Status.Should().BeNull();
        Chip(tela, "Todas · 8").GetAttribute("aria-pressed").Should().Be("false");
    }

    [Fact]
    public void Troca_de_url_com_a_pagina_aberta()
    {
        var tela = ListaDeTresPaginas(AtorDaDiretoria);
        tela.Find("form.aj-linha-filtros input").Change("contestação");
        tela.Find("form.aj-linha-filtros").Submit();
        Chip(tela, "Atrasadas · 1").Click();
        tela.Find(".aj-so-tablet .aj-paginacao__proxima").Click();
        tela.Find(BotaoQueAbre).Click();
        var antes = Consultas.Count;

        Navegacao.NavigateTo("/atividades?situacao=feita");

        tela.WaitForAssertion(() => Consultas.Should().HaveCount(antes + 1));
        UltimaConsulta.Status.Should().Be(StatusAtividade.Feita);
        UltimaConsulta.Busca.Should().BeNull();
        UltimaConsulta.Prazo.Should().BeNull();
        UltimaConsulta.Pagina.Should().Be(1);
        tela.Find(Painel).HasAttribute("hidden").Should().BeTrue();
        ((IHtmlInputElement)tela.Find("form.aj-linha-filtros input")).Value.Should().BeEmpty();
        Escolhida(CampoDaBarra(tela, "Situação")).Should().Be("feita");
        Chip(tela, "Feitas").GetAttribute("aria-pressed").Should().Be("true");
        Chip(tela, "Atrasadas · 1").GetAttribute("aria-pressed").Should().Be("false");

        Navegacao.NavigateTo("/atividades");

        tela.WaitForAssertion(() => Consultas.Should().HaveCount(antes + 2));
        UltimaConsulta.Status.Should().BeNull();
        UltimaConsulta.Grupo.Should().BeNull();
        Chip(tela, "Todas · 45").GetAttribute("aria-pressed").Should().Be("true");

        // O mesmo endereço não consulta de novo.
        Navegacao.NavigateTo("/atividades");
        tela.Render();

        Consultas.Should().HaveCount(antes + 2);
    }

    [Fact]
    public void Producao_com_url()
    {
        var tela = ListaEm("/atividades?situacao=feita", AtorDaProducao);

        Consultas.Should().ContainSingle();
        UltimaConsulta.Status.Should().Be(StatusAtividade.Feita);
        UltimaConsulta.ResponsavelId.Should().BeNull("o servidor prende a Produção ao próprio escopo");
        Despachante.Recebidas.OfType<ListarUsuarios>().Should().BeEmpty();
        Chip(tela, "Feitas").GetAttribute("aria-pressed").Should().Be("true");
    }

    // Outro endereço com uma consulta em curso: quando ela volta, a lista é consultada de novo com o filtro do endereço,
    // e não fica a lista velha sob o seletor novo.
    [Fact]
    public void Troca_de_url_com_uma_consulta_em_curso_consulta_de_novo_com_o_filtro_novo()
    {
        var tela = Lista(AtorDaDiretoria);
        var resposta = new TaskCompletionSource<Resultado<PaginaDeAtividades>>();
        Despachante.RespondeDepois<ListarAtividades, Resultado<PaginaDeAtividades>>(resposta.Task);
        Chip(tela, "Feitas").Click();

        Navegacao.NavigateTo("/atividades?situacao=em-aberto");
        resposta.SetResult(Resultado<PaginaDeAtividades>.Ok(Pagina()));

        tela.WaitForAssertion(() => Consultas.Should().HaveCount(3));
        UltimaConsulta.Grupo.Should().Be(GrupoDeSituacao.EmAberto);
        UltimaConsulta.Status.Should().BeNull();
        Chip(tela, "Feitas").GetAttribute("aria-pressed").Should().Be("false");
        CampoDaBarra(tela, "Situação").QuerySelector("option[selected]")!.TextContent.Should().Be("Em aberto");
    }

    // Outro endereço antes de o acesso chegar: a tela continua carregando (não diz que o acesso acabou) e consulta uma vez,
    // com o endereço mais recente.
    [Fact]
    public void Troca_de_url_antes_do_acesso_chegar_continua_carregando()
    {
        var acesso = new TaskCompletionSource<UsuarioAutenticado?>();
        Despachante
            .RespondeDepois<ObterMeuAcesso, UsuarioAutenticado?>(acesso.Task)
            .Responde<ListarUsuarios, Resultado<IReadOnlyList<UsuarioResumo>>>(Resultado<IReadOnlyList<UsuarioResumo>>.Ok([Diana, Pedro]))
            .Responde<ListarAtividades, Resultado<PaginaDeAtividades>>(Resultado<PaginaDeAtividades>.Ok(Pagina()));
        var tela = Desenhar<Atividades>();

        Navegacao.NavigateTo("/atividades?situacao=feita");

        tela.Markup.Should().Contain("Carregando…").And.NotContain("Seu acesso foi encerrado");
        acesso.SetResult(AtorDaDiretoria);
        tela.WaitForAssertion(() => Consultas.Should().ContainSingle());
        UltimaConsulta.Status.Should().Be(StatusAtividade.Feita);
        tela.Markup.Should().NotContain("Seu acesso foi encerrado");
    }

    // ---- Quadros do início (#12): prazo, urgentes, "Só as minhas", URL, chips, linha de filtros e etiqueta ----

    private static IElement Caixa(IRenderedComponent<Atividades> tela, string formulario, string rotulo) =>
        tela.Find(formulario).QuerySelectorAll("label.aj-opcao").Single(l => Texto(l) == rotulo).QuerySelector("input")!;

    private static IElement? LinhaDeFiltros(IRenderedComponent<Atividades> tela) =>
        tela.FindAll("p.aj-ajuda").FirstOrDefault(p => p.TextContent.Contains("atividade") && p.Id != "ajuda-de-minhas");

    [Fact]
    public void Seletor_de_prazo_tem_Todos_Vence_hoje_Atrasadas()
    {
        var tela = Lista(AtorDaProducao);

        CampoDaBarra(tela, "Prazo").QuerySelectorAll("option").Select(o => (o.GetAttribute("value"), o.TextContent))
            .Should().Equal(("", "Todos"), ("hoje", "Vence hoje"), ("atrasadas", "Atrasadas"));
        CampoDoPainel(tela, "Prazo").QuerySelectorAll("option").Should().HaveCount(3);
    }

    [Fact]
    public void So_as_minhas_so_para_a_diretoria_e_so_urgentes_para_todos()
    {
        var producao = Lista(AtorDaProducao);
        producao.Find("form.aj-barra-filtros").TextContent.Should().Contain("Só urgentes").And.NotContain("Só as minhas");
        producao.Find(Painel).TextContent.Should().Contain("Só urgentes").And.NotContain("Só as minhas");

        var diretoria = Lista(AtorDaDiretoria);
        Caixa(diretoria, "form.aj-barra-filtros", "Só as minhas").Should().NotBeNull();
        Caixa(diretoria, Painel, "Só as minhas").GetAttribute("aria-describedby").Should().Be("ajuda-de-minhas");
        diretoria.Find("#ajuda-de-minhas").TextContent.Should().Be("Em que você é responsável ou revisora, e as sem responsável.");
        // Na barra do desktop, além do title, o texto vai ao leitor de tela pelo aria-describedby.
        Caixa(diretoria, "form.aj-barra-filtros", "Só as minhas").GetAttribute("aria-describedby").Should().Be("ajuda-de-minhas-na-barra");
        diretoria.Find("#ajuda-de-minhas-na-barra").TextContent.Should().Be("Em que você é responsável ou revisora, e as sem responsável.");
    }

    // Enquanto a consulta de um filtro novo roda, a linha continua a da página à vista: o total antigo não se junta aos
    // filtros novos.
    [Fact]
    public void Linha_de_filtros_fica_com_a_pagina_a_vista_durante_a_consulta()
    {
        var tela = ListaEm("/atividades?urgentes=sim", AtorDaDiretoria);
        Texto(LinhaDeFiltros(tela)!).Should().Be("1 atividade · Só urgentes");
        var resposta = new TaskCompletionSource<Resultado<PaginaDeAtividades>>();
        Despachante.RespondeDepois<ListarAtividades, Resultado<PaginaDeAtividades>>(resposta.Task);

        Chip(tela, "Feitas").Click();

        Texto(LinhaDeFiltros(tela)!).Should().Be("1 atividade · Só urgentes");
        resposta.SetResult(Resultado<PaginaDeAtividades>.Ok(new([Contestacao], 3, 1, 20, 8, 1)));
        tela.WaitForAssertion(() => Texto(LinhaDeFiltros(tela)!).Should().StartWith("3 atividades · Feit"));
    }

    [Theory]
    [InlineData("/atividades?situacao=pendentes-de-conclusao", null, GrupoDeSituacao.NaoEncerradas, null, false, false)]
    [InlineData("/atividades?prazo=hoje", null, null, PrazoDoFiltro.Hoje, false, false)]
    [InlineData("/atividades?prazo=atrasadas", null, null, PrazoDoFiltro.Atrasadas, false, false)]
    [InlineData("/atividades?situacao=em-aberto&urgentes=sim", null, GrupoDeSituacao.EmAberto, null, true, false)]
    [InlineData("/atividades?prazo=atrasadas&minhas=sim", null, null, PrazoDoFiltro.Atrasadas, false, true)]
    [InlineData("/atividades?situacao=feita&prazo=ontem&urgentes=talvez", StatusAtividade.Feita, null, null, false, false)]
    public void Parametros_da_url_aplicam_e_marcam_os_controles(
        string endereco, StatusAtividade? status, GrupoDeSituacao? grupo, PrazoDoFiltro? prazo, bool urgentes, bool minhas)
    {
        var tela = ListaEm(endereco, AtorDaDiretoria);

        Consultas.Should().ContainSingle();
        UltimaConsulta.Should().Be(new ListarAtividades(
            status, Grupo: grupo, Prazo: prazo, SomenteUrgentes: urgentes, SomenteMinhas: minhas));
        Escolhida(CampoDaBarra(tela, "Prazo")).Should().Be(FiltroDaUrl.ValorDoSeletor(prazo));
        Caixa(tela, "form.aj-barra-filtros", "Só urgentes").HasAttribute("checked").Should().Be(urgentes);
        Caixa(tela, "form.aj-barra-filtros", "Só as minhas").HasAttribute("checked").Should().Be(minhas);
        Caixa(tela, Painel, "Só urgentes").HasAttribute("checked").Should().Be(urgentes);
        Chip(tela, "Atrasadas · 1").GetAttribute("aria-pressed").Should().Be(prazo == PrazoDoFiltro.Atrasadas ? "true" : "false");
    }

    [Fact]
    public void Minhas_na_url_e_ignorado_para_a_producao()
    {
        var tela = ListaEm("/atividades?minhas=sim", AtorDaProducao);

        UltimaConsulta.SomenteMinhas.Should().BeFalse();
        Chip(tela, "Todas · 8").GetAttribute("aria-pressed").Should().Be("true");
        LinhaDeFiltros(tela).Should().BeNull();
    }

    [Fact]
    public void Troca_de_parametro_com_a_pagina_aberta_reabre_a_tela_e_o_mesmo_endereco_nao_recarrega()
    {
        var tela = ListaEm("/atividades?situacao=em-aberto&urgentes=sim", AtorDaDiretoria);
        tela.Find("form.aj-linha-filtros input").Change("contrato");
        CampoDaBarra(tela, "Responsável").Change(Pedro.Id.ToString());
        tela.Find("form.aj-barra-filtros").Submit();
        var antes = Consultas.Count;

        // A mesma chave, com os parâmetros em outra ordem e um desconhecido: nada muda.
        Navegacao.NavigateTo("/atividades?urgentes=sim&situacao=em-aberto&prazo=ontem");
        tela.Render();
        Consultas.Should().HaveCount(antes);

        Navegacao.NavigateTo("/atividades?prazo=hoje&minhas=sim");

        tela.WaitForAssertion(() => Consultas.Should().HaveCount(antes + 1));
        UltimaConsulta.Should().Be(new ListarAtividades(Prazo: PrazoDoFiltro.Hoje, SomenteMinhas: true));
        Caixa(tela, "form.aj-barra-filtros", "Só urgentes").HasAttribute("checked").Should().BeFalse();
        Escolhida(CampoDaBarra(tela, "Responsável")).Should().BeEmpty();
    }

    [Fact]
    public void Chips_mantem_urgentes_e_minhas_e_Todas_so_pressionado_sem_filtro_do_painel()
    {
        var tela = ListaEm("/atividades?situacao=em-aberto&urgentes=sim&minhas=sim", AtorDaDiretoria);

        Chip(tela, "Feitas").Click();
        UltimaConsulta.Should().Be(new ListarAtividades(StatusAtividade.Feita, SomenteUrgentes: true, SomenteMinhas: true));

        Chip(tela, "Atrasadas · 1").Click();
        UltimaConsulta.Should().Be(new ListarAtividades(Prazo: PrazoDoFiltro.Atrasadas, SomenteUrgentes: true, SomenteMinhas: true));
        Chip(tela, "Atrasadas · 1").GetAttribute("aria-pressed").Should().Be("true");

        Chip(tela, "Todas · 8").Click();
        UltimaConsulta.Should().Be(new ListarAtividades(SomenteUrgentes: true, SomenteMinhas: true));
        Chip(tela, "Todas · 8").GetAttribute("aria-pressed").Should().Be("false", "\"Só urgentes\" e \"Só as minhas\" continuam");
        Texto(LinhaDeFiltros(tela)!).Should().Be("1 atividade · Só urgentes · Só as minhas");

        // Só com a busca, "Todas" fica pressionado: a busca tem campo próprio à vista.
        Navegacao.NavigateTo("/atividades");
        tela.Find("form.aj-barra-filtros input[type=text]").Change("contrato");
        tela.Find("form.aj-barra-filtros").Submit();
        Chip(tela, "Todas · 8").GetAttribute("aria-pressed").Should().Be("true");
        Texto(LinhaDeFiltros(tela)!).Should().Be("1 atividade · Busca: “contrato”");
    }

    [Fact]
    public void Painel_aplica_prazo_urgentes_e_minhas_e_limpar_desmarca()
    {
        var tela = Lista(AtorDaDiretoria);
        tela.Find(BotaoQueAbre).Click();
        CampoDoPainel(tela, "Situação").Change("pendentes-de-conclusao");
        CampoDoPainel(tela, "Prazo").Change("hoje");
        Caixa(tela, Painel, "Só urgentes").Change(true);
        Caixa(tela, Painel, "Só as minhas").Change(true);
        tela.Find(Painel).Submit();

        UltimaConsulta.Should().Be(new ListarAtividades(
            Grupo: GrupoDeSituacao.NaoEncerradas, Prazo: PrazoDoFiltro.Hoje, SomenteUrgentes: true, SomenteMinhas: true));
        Texto(LinhaDeFiltros(tela)!).Should().Be(
            "1 atividade · Pendentes de conclusão (inclui as suspensas) · Prazo: Vence hoje · Só urgentes · Só as minhas");

        tela.Find(BotaoQueAbre).Click();
        tela.Find(Painel).QuerySelectorAll("button").Single(b => b.TextContent == "Limpar").Click();
        tela.Find(Painel).Submit();

        UltimaConsulta.Should().Be(new ListarAtividades());
        LinhaDeFiltros(tela).Should().BeNull();
    }

    [Fact]
    public void Etiqueta_Urgente_na_tabela_e_no_cartao_so_com_MostraUrgente()
    {
        Despachante
            .Responde<ObterMeuAcesso, UsuarioAutenticado?>(AtorDaDiretoria)
            .Responde<ListarUsuarios, Resultado<IReadOnlyList<UsuarioResumo>>>(Resultado<IReadOnlyList<UsuarioResumo>>.Ok([Diana, Pedro]))
            .Responde<ListarAtividades, Resultado<PaginaDeAtividades>>(Resultado<PaginaDeAtividades>.Ok(new(
                [Contestacao with { MostraUrgente = true }, Contestacao with { Id = Guid.NewGuid(), Titulo = "Outra" }], 2, 1, 20, 8, 1)));
        var tela = Desenhar<Atividades>();

        var linhas = tela.FindAll("table.aj-tabela tbody tr");
        linhas[0].QuerySelectorAll(".aj-etiqueta--urgente").Select(Texto).Should().Equal("Urgente");
        linhas[0].QuerySelector(".aj-etiqueta--urgente svg").Should().NotBeNull();
        linhas[1].QuerySelectorAll(".aj-etiqueta--urgente").Should().BeEmpty();
        var cartoes = tela.FindAll(".aj-cartao--atividade");
        cartoes[0].QuerySelectorAll(".aj-cartao__etiquetas .aj-etiqueta--urgente").Should().ContainSingle();
        cartoes[1].QuerySelectorAll(".aj-etiqueta--urgente").Should().BeEmpty();
    }

    // ---- Volta da ficha para a lista filtrada (#12) ----

    // A lista aberta num endereço e levada à página 2; depois a tela é desmontada (vai-se à ficha).
    private async Task ListaDeixadaNaFicha(string endereco, Action<IRenderedComponent<Atividades>>? mudar = null)
    {
        Navegacao.NavigateTo(endereco);
        var tela = ListaDeTresPaginas(AtorDaDiretoria);
        mudar?.Invoke(tela);
        tela.Find(".aj-so-tablet .aj-paginacao__proxima").Click();
        await DisposeComponentsAsync();
        Navegacao.NavigateTo($"/atividades/{Contestacao.Id}");
    }

    [Fact]
    public async Task Volta_sem_parametros_restaura_o_guardado()
    {
        await ListaDeixadaNaFicha("/atividades?situacao=em-aberto&urgentes=sim");
        Navegacao.NavigateTo("/atividades");
        var antes = Consultas.Count;

        var tela = Desenhar<Atividades>();

        Consultas.Should().HaveCount(antes + 1);
        UltimaConsulta.Should().Be(new ListarAtividades(Grupo: GrupoDeSituacao.EmAberto, SomenteUrgentes: true, Pagina: 2));
        Caixa(tela, "form.aj-barra-filtros", "Só urgentes").HasAttribute("checked").Should().BeTrue();
        Escolhida(CampoDaBarra(tela, "Situação")).Should().Be("em-aberto");

        // O mesmo endereço, com a tela aberta, não consulta de novo.
        Navegacao.NavigateTo("/atividades");
        tela.Render();
        Consultas.Should().HaveCount(antes + 1);
    }

    [Fact]
    public async Task Volta_com_os_mesmos_parametros_restaura_o_guardado()
    {
        // Aberta pelo atalho das atrasadas, o usuário trocou para "Feitas" depois.
        await ListaDeixadaNaFicha("/atividades?prazo=atrasadas", tela => Chip(tela, "Feitas").Click());
        Navegacao.NavigateTo("/atividades?prazo=atrasadas");

        Desenhar<Atividades>();

        UltimaConsulta.Should().Be(new ListarAtividades(StatusAtividade.Feita, Pagina: 2));
    }

    [Fact]
    public async Task Parametros_diferentes_aplicam_a_url()
    {
        await ListaDeixadaNaFicha("/atividades?prazo=atrasadas", tela => Chip(tela, "Feitas").Click());
        Navegacao.NavigateTo("/atividades?situacao=em-aberto");

        Desenhar<Atividades>();

        UltimaConsulta.Should().Be(new ListarAtividades(Grupo: GrupoDeSituacao.EmAberto));
    }

    [Fact]
    public async Task Entrar_de_fora_da_secao_nao_restaura()
    {
        await ListaDeixadaNaFicha("/atividades?situacao=em-aberto&urgentes=sim");
        Navegacao.NavigateTo("/");
        Navegacao.NavigateTo("/atividades");

        Desenhar<Atividades>();

        UltimaConsulta.Should().Be(new ListarAtividades());
    }
}
