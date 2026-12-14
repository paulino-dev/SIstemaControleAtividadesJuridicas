using System.Text.RegularExpressions;
using AngleSharp.Dom;
using AtividadesJuridicas.Application.Agenda;
using AtividadesJuridicas.Application.Comum;
using AtividadesJuridicas.Application.Identidade;
using AtividadesJuridicas.Web.Components.Inicio;
using Bunit;

namespace AtividadesJuridicas.IntegrationTests;

/// <summary>O bloco "Audiências e reuniões da semana" da tela inicial, com o despachante falso.</summary>
public class AudienciasDaSemanaTests : TelaInterativa
{
    private static readonly Guid AudienciaId = Guid.Parse("0199a3f2-7c1e-7000-8000-0000000000a7");
    private static readonly DateOnly Segunda = new(2026, 12, 14);
    private static readonly DateOnly Quarta = new(2026, 12, 16);

    // Quarta, 16/12/2026, às 10:30 no fuso do escritório (UTC−3).
    private static readonly ProximaAudiencia Completa = new(
        AudienciaId, "Audiência de instrução", new DateTime(2026, 12, 16, 13, 30, 0, DateTimeKind.Utc), "Fórum Central, sala 3",
        "Ação de cobrança — Fulano x Banco", ["Ana Souza", "Bruno Lima"]);

    private static ResumoDaSemana Resumo(
        DateOnly? segunda = null, DateOnly? hoje = null, int audiencias = 3, int reunioes = 1, ProximaAudiencia? proxima = null,
        bool semProxima = false) =>
        new(segunda ?? Segunda, hoje ?? Quarta, audiencias, reunioes, semProxima ? null : proxima ?? Completa);

    private void Responder(ResumoDaSemana resumo) =>
        Despachante.Responde<ObterResumoDaSemana, Resultado<ResumoDaSemana>>(Resultado<ResumoDaSemana>.Ok(resumo));

    private int _perdasDeAcesso;

    private IRenderedComponent<AudienciasDaSemana> Bloco(UsuarioAutenticado? ator = null) =>
        Desenhar<AudienciasDaSemana>(p => p
            .Add(b => b.Ator, ator ?? AtorDaProducao)
            .Add(b => b.AoPerderAcesso, () => _perdasDeAcesso++));

    private static string Texto(IElement elemento) => Regex.Replace(elemento.TextContent, "\\s+", " ").Trim();

    private static IElement Linha(IRenderedComponent<AudienciasDaSemana> bloco, string rotulo) =>
        bloco.FindAll(".aj-linha").Single(l => l.QuerySelector(".aj-linha__titulo")?.TextContent == rotulo);

    private int Consultas => Despachante.Recebidas.OfType<ObterResumoDaSemana>().Count();

    [Fact]
    public void Mostra_titulo_apoio_e_os_dois_numeros_com_atalhos()
    {
        Responder(Resumo());

        var bloco = Bloco();

        bloco.Find("section.aj-painel.aj-painel--medio .aj-painel__cabecalho h2").TextContent.Should().Be("Audiências e reuniões da semana");
        var abrir = bloco.Find(".aj-painel__cabecalho a");
        abrir.TextContent.Should().Be("Abrir agenda");
        abrir.GetAttribute("href").Should().Be("/agenda?visao=semana&data=2026-12-14");

        var audiencias = Linha(bloco, "Audiências");
        audiencias.TagName.Should().Be("A");
        audiencias.ClassList.Should().Contain(["aj-linha", "aj-linha--link"]);
        audiencias.GetAttribute("href").Should().Be("/agenda?visao=semana&data=2026-12-14&tipo=audiencia");
        audiencias.QuerySelector(".aj-linha__lado strong")!.TextContent.Should().Be("3");
        audiencias.QuerySelector(".aj-linha__lado .aj-so-leitor")!.TextContent.Should().Be(", ainda nesta semana, abrir na agenda");
        Texto(audiencias).Should().Be("Audiências 3, ainda nesta semana, abrir na agenda");

        var reunioes = Linha(bloco, "Reuniões");
        reunioes.TagName.Should().Be("A");
        reunioes.GetAttribute("href").Should().Be("/agenda?visao=semana&data=2026-12-14&tipo=reuniao");
        reunioes.QuerySelector(".aj-linha__lado strong")!.TextContent.Should().Be("1");
        Texto(reunioes).Should().Be("Reuniões 1, ainda nesta semana, abrir na agenda");

        Despachante.Recebidas.OfType<ObterResumoDaSemana>().Should().ContainSingle();
    }

    [Fact]
    public void Atalhos_levam_a_segunda_contada_e_nao_a_de_hoje()
    {
        // O bloco aberto no domingo, antes da virada: a segunda que o servidor contou é a de 07/12, não a da semana de hoje.
        Responder(Resumo(segunda: new DateOnly(2026, 12, 7), hoje: new DateOnly(2026, 12, 13)));

        var bloco = Bloco();

        bloco.Find(".aj-painel__cabecalho a").GetAttribute("href").Should().Be("/agenda?visao=semana&data=2026-12-07");
        Linha(bloco, "Audiências").GetAttribute("href").Should().Be("/agenda?visao=semana&data=2026-12-07&tipo=audiencia");
        Linha(bloco, "Reuniões").GetAttribute("href").Should().Be("/agenda?visao=semana&data=2026-12-07&tipo=reuniao");
    }

    [Fact]
    public void Zero_continua_link()
    {
        Responder(Resumo(audiencias: 0, reunioes: 0));

        var bloco = Bloco();

        foreach (var rotulo in new[] { "Audiências", "Reuniões" })
        {
            var linha = Linha(bloco, rotulo);
            linha.TagName.Should().Be("A");
            linha.HasAttribute("href").Should().BeTrue();
            linha.QuerySelector(".aj-linha__lado strong")!.TextContent.Should().Be("0");
        }
    }

    [Fact]
    public void Apoio_do_domingo_e_da_diretoria()
    {
        Responder(Resumo());
        Bloco().Find(".aj-painel__cabecalho + p.aj-ajuda").TextContent.Should().Be("De agora até domingo, 20/12/2026");

        Responder(Resumo());
        Bloco(AtorDaDiretoria).Find(".aj-painel__cabecalho + p.aj-ajuda").TextContent
            .Should().Be("Todo o escritório · de agora até domingo, 20/12/2026");

        Responder(Resumo(hoje: new DateOnly(2026, 12, 20)));
        Bloco().Find(".aj-painel__cabecalho + p.aj-ajuda").TextContent.Should().Be("Hoje, até o fim do dia");

        Responder(Resumo(hoje: new DateOnly(2026, 12, 20)));
        Bloco(AtorDaDiretoria).Find(".aj-painel__cabecalho + p.aj-ajuda").TextContent.Should().Be("Todo o escritório · hoje, até o fim do dia");
    }

    [Fact]
    public void Textos_livres_da_proxima_audiencia_quebram_mesmo_sem_espaco()
    {
        // Um link de audiência virtual colado no Local não tem espaço: sem a quebra em qualquer ponto, ele sai do
        // painel e a tela rola na horizontal no celular. A data é do sistema e não precisa.
        Responder(Resumo());

        var linhas = Linha(Bloco(), "Próxima audiência").QuerySelectorAll(".aj-linha__texto > .aj-ajuda").ToList();

        linhas.Skip(1).Should().HaveCount(4).And.OnlyContain(l => l.ClassList.Contains("aj-texto-livre"));
    }

    [Fact]
    public void Proxima_audiencia_com_todas_as_linhas()
    {
        Responder(Resumo());

        var bloco = Bloco();

        var proxima = Linha(bloco, "Próxima audiência");
        proxima.TagName.Should().Be("DIV");
        proxima.ClassList.Should().NotContain("aj-linha--link");
        var linhas = proxima.QuerySelectorAll(".aj-linha__texto > .aj-ajuda").Select(Texto).ToList();
        linhas.Should().Equal(
            "quarta-feira, 16/12/2026 às 10:30",
            "Audiência de instrução",
            "Ação de cobrança — Fulano x Banco",
            "Fórum Central, sala 3",
            "Ana Souza, Bruno Lima");
        var titulo = proxima.QuerySelector("a")!;
        titulo.TextContent.Should().Be("Audiência de instrução");
        titulo.GetAttribute("href").Should().Be($"/agenda/{AudienciaId}?visao=semana&data=2026-12-14");
    }

    [Fact]
    public void Ficha_da_proxima_em_outra_semana_abre_na_semana_dela()
    {
        // Terça, 05/01/2027, às 09:00 locais: a ficha volta à semana que começa em 04/01/2027.
        Responder(Resumo(proxima: Completa with { InicioEm = new DateTime(2027, 1, 5, 12, 0, 0, DateTimeKind.Utc) }));

        var proxima = Linha(Bloco(), "Próxima audiência");

        proxima.QuerySelector("a")!.GetAttribute("href").Should().Be($"/agenda/{AudienciaId}?visao=semana&data=2027-01-04");
        Texto(proxima.QuerySelector(".aj-linha__texto > .aj-ajuda")!).Should().Be("terça-feira, 05/01/2027 às 09:00");
    }

    [Fact]
    public void Proxima_audiencia_sem_processo_local_nem_participantes_nao_mostra_essas_linhas()
    {
        Responder(Resumo(proxima: Completa with { Local = null, ProcessoTitulo = null, Participantes = [] }));

        var proxima = Linha(Bloco(), "Próxima audiência");

        proxima.QuerySelectorAll(".aj-linha__texto > .aj-ajuda").Select(Texto).Should().Equal(
            "quarta-feira, 16/12/2026 às 10:30", "Audiência de instrução");
    }

    [Fact]
    public void Participante_sem_nome_aparece_como_usuario_nao_encontrado()
    {
        Responder(Resumo(proxima: Completa with { Participantes = ["Ana Souza", ""] }));

        var proxima = Linha(Bloco(), "Próxima audiência");

        proxima.QuerySelectorAll(".aj-linha__texto > .aj-ajuda").Select(Texto).Last().Should().Be("Ana Souza, Usuário não encontrado");
    }

    [Fact]
    public void Sem_proxima_mostra_nenhuma_audiencia_marcada()
    {
        Responder(Resumo(semProxima: true));

        var proxima = Linha(Bloco(), "Próxima audiência");

        proxima.QuerySelectorAll(".aj-linha__texto > .aj-ajuda").Select(Texto).Should().Equal("Nenhuma audiência marcada");
        proxima.QuerySelectorAll("a").Should().BeEmpty();
    }

    [Fact]
    public void Falha_esperada_mostra_tentar_de_novo_e_consulta_de_novo()
    {
        var respostas = new Queue<Resultado<ResumoDaSemana>>(
            [Resultado<ResumoDaSemana>.Falha(TipoErro.Validacao, "Não foi possível contar."), Resultado<ResumoDaSemana>.Ok(Resumo())]);
        Despachante.Responde<ObterResumoDaSemana, Resultado<ResumoDaSemana>>(_ => respostas.Dequeue());

        var bloco = Bloco();

        bloco.Find("h2").TextContent.Should().Be("Audiências e reuniões da semana");
        bloco.Find(".aj-aviso--erro").TextContent.Should().Contain("Não foi possível contar.");
        bloco.FindAll(".aj-linhas").Should().BeEmpty();

        bloco.FindAll("button").Single(b => b.TextContent == "Tentar de novo").Click();

        bloco.WaitForAssertion(() => Linha(bloco, "Audiências").QuerySelector("strong")!.TextContent.Should().Be("3"));
        Consultas.Should().Be(2);
        bloco.FindAll(".aj-aviso--erro").Should().BeEmpty();
        _perdasDeAcesso.Should().Be(0);
    }

    [Fact]
    public void Acesso_negado_chama_ao_perder_acesso()
    {
        Despachante.Responde<ObterResumoDaSemana, Resultado<ResumoDaSemana>>(
            Resultado<ResumoDaSemana>.Falha(TipoErro.AcessoNegado, "Acesso negado."));

        var bloco = Bloco();

        _perdasDeAcesso.Should().Be(1);
        bloco.FindAll(".aj-aviso--erro").Should().BeEmpty();
        bloco.FindAll(".aj-linhas").Should().BeEmpty();
    }

    [Fact]
    public void Carregando_nao_e_anunciado()
    {
        var pendente = new TaskCompletionSource<Resultado<ResumoDaSemana>>();
        Despachante.RespondeDepois<ObterResumoDaSemana, Resultado<ResumoDaSemana>>(pendente.Task);

        var bloco = Bloco();

        var carregando = bloco.FindAll("p").Single(p => p.TextContent == "Carregando…");
        carregando.HasAttribute("role").Should().BeFalse();
        bloco.FindAll("[role=status]").Should().BeEmpty();
        bloco.Find("h2").TextContent.Should().Be("Audiências e reuniões da semana");

        pendente.SetResult(Resultado<ResumoDaSemana>.Ok(Resumo()));

        bloco.WaitForAssertion(() => bloco.FindAll("p").Should().NotContain(p => p.TextContent == "Carregando…"));
    }
}
