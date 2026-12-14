using System.Globalization;
using AngleSharp.Dom;
using AtividadesJuridicas.Application.Cadastros;
using AtividadesJuridicas.Application.Comum;
using AtividadesJuridicas.Web.Infra;
using Bunit;
using PainelDeConsultas = AtividadesJuridicas.Web.Components.Processos.ConsultasDoProcesso;

namespace AtividadesJuridicas.IntegrationTests;

/// <summary>
/// O painel "Consultas e atualizações" da ficha do processo, clicando: a lista (data, autor, "registrada em",
/// movimentação, texto, correção e versões anteriores), o registro e a correção no mesmo formulário, o conflito com
/// "Salvar por cima", "Mostrar todas" e os estados da lista.
/// </summary>
public class ConsultasDoProcessoInterativasTests : TelaInterativa
{
    private static readonly Guid Processo = Guid.Parse("0199a3f2-7c1e-7000-8000-0000000009a1");
    private static readonly FusoDoEscritorio Fuso = new("America/Sao_Paulo");

    // 12:40 UTC são 09:40 no escritório; registrada dois dias depois, às 08:15 do escritório.
    private static readonly ConsultaDoProcessoDetalhe DaAna = new(
        Guid.Parse("0199a3f2-7c1e-7000-8000-0000000009c1"), new DateTime(2026, 12, 12, 12, 40, 0, DateTimeKind.Utc),
        new DateOnly(2026, 12, 10), "Concluso para sentença desde 10/12.\nAguardando a decisão.",
        Guid.Parse("0199a3f2-7c1e-7000-8000-0000000009e1"), "Ana Souza", new DateTime(2026, 12, 14, 11, 15, 0, DateTimeKind.Utc),
        1, "Ana Souza", new DateTime(2026, 12, 14, 11, 15, 0, DateTimeKind.Utc), PodeCorrigir: true);

    // Registrada no mesmo minuto da consulta; corrigida duas vezes, a última por Carla em 14/12 às 11:05 do escritório.
    private static readonly ConsultaDoProcessoDetalhe DaCarla = new(
        Guid.Parse("0199a3f2-7c1e-7000-8000-0000000009c2"), new DateTime(2026, 12, 5, 13, 0, 0, DateTimeKind.Utc),
        null, "Sem movimentação nova.",
        Guid.Parse("0199a3f2-7c1e-7000-8000-0000000009e2"), "Beto Reis", new DateTime(2026, 12, 5, 13, 0, 30, DateTimeKind.Utc),
        3, "Carla Lima", new DateTime(2026, 12, 14, 14, 5, 0, DateTimeKind.Utc), PodeCorrigir: false);

    private static readonly VersaoDaConsultaDetalhe Versao2DaCarla = new(2, new DateTime(2026, 12, 5, 13, 0, 0, DateTimeKind.Utc),
        new DateOnly(2026, 12, 4), "Texto da segunda versão.", "Beto Reis", new DateTime(2026, 12, 10, 12, 0, 0, DateTimeKind.Utc));
    private static readonly VersaoDaConsultaDetalhe Versao1DaCarla = new(1, new DateTime(2026, 12, 5, 13, 0, 0, DateTimeKind.Utc),
        null, "Texto da primeira versão.", "Beto Reis", new DateTime(2026, 12, 5, 13, 0, 30, DateTimeKind.Utc));

    // O que o servidor tem: a lista lê daqui; registrar e corrigir mudam aqui.
    private readonly List<ConsultaDoProcessoDetalhe> _noServidor = [DaAna, DaCarla];
    private readonly Dictionary<Guid, List<VersaoDaConsultaDetalhe>> _versoes = new() { [DaCarla.Id] = [Versao2DaCarla, Versao1DaCarla] };

    public ConsultasDoProcessoInterativasTests()
    {
        Despachante
            .Responde<ListarConsultasDoProcesso, Resultado<ListaDeConsultasDoProcesso>>(pedido => Resultado<ListaDeConsultasDoProcesso>.Ok(
                new ListaDeConsultasDoProcesso(pedido.Todas ? [.. _noServidor] : [.. _noServidor.Take(10)], _noServidor.Count)))
            .Responde<ListarVersoesDaConsulta, Resultado<IReadOnlyList<VersaoDaConsultaDetalhe>>>(pedido =>
                Resultado<IReadOnlyList<VersaoDaConsultaDetalhe>>.Ok([.. _versoes.GetValueOrDefault(pedido.ConsultaId) ?? []]))
            .Responde<RegistrarConsultaDoProcesso, Resultado<Guid>>(pedido =>
            {
                var agora = new DateTime(2026, 12, 14, 15, 0, 0, DateTimeKind.Utc);
                _noServidor.Insert(0, new ConsultaDoProcessoDetalhe(Guid.NewGuid(), pedido.ConsultadaEm, pedido.UltimaMovimentacaoEm,
                    pedido.Texto, AtorDaDiretoria.Id, AtorDaDiretoria.Nome, agora, 1, AtorDaDiretoria.Nome, agora, true));
                return Resultado<Guid>.Ok(Guid.NewGuid());
            })
            .Responde<CorrigirConsultaDoProcesso, Resultado<bool>>(Corrigir);
    }

    // O servidor de mentira corrige como o de verdade: versão vista desatualizada é conflito; nada mudou é Ok(false).
    private Resultado<bool> Corrigir(CorrigirConsultaDoProcesso pedido)
    {
        var indice = _noServidor.FindIndex(c => c.Id == pedido.ConsultaId);
        var atual = _noServidor[indice];
        if (pedido.NumeroDaVersaoVista != atual.NumeroDaVersao)
            return Resultado<bool>.Falha(TipoErro.Conflito, ConsultasDoProcessoOpcoes.Alterada);
        if (pedido.ConsultadaEm == atual.ConsultadaEm && pedido.UltimaMovimentacaoEm == atual.UltimaMovimentacaoEm &&
            pedido.Texto == atual.Texto)
            return Resultado<bool>.Ok(false);

        var lista = _versoes.TryGetValue(atual.Id, out var anteriores) ? anteriores : _versoes[atual.Id] = [];
        lista.Insert(0, new VersaoDaConsultaDetalhe(atual.NumeroDaVersao, atual.ConsultadaEm, atual.UltimaMovimentacaoEm,
            atual.Texto, atual.VersaoEscritaPorNome, atual.VersaoEscritaEm));
        _noServidor[indice] = atual with
        {
            ConsultadaEm = pedido.ConsultadaEm, UltimaMovimentacaoEm = pedido.UltimaMovimentacaoEm, Texto = pedido.Texto,
            NumeroDaVersao = atual.NumeroDaVersao + 1, VersaoEscritaPorNome = AtorDaDiretoria.Nome,
            VersaoEscritaEm = new DateTime(2026, 12, 14, 16, 0, 0, DateTimeKind.Utc),
        };
        return Resultado<bool>.Ok(true);
    }

    private IRenderedComponent<PainelDeConsultas> Painel(
        Action<int>? aoContar = null, Action? naoEncontrado = null, Action? acessoEncerrado = null) =>
        Desenhar<PainelDeConsultas>(p => p
            .Add(c => c.ProcessoId, Processo)
            .Add(c => c.AoContar, (int quantas) => aoContar?.Invoke(quantas))
            .Add(c => c.OnProcessoNaoEncontrado, () => naoEncontrado?.Invoke())
            .Add(c => c.OnAcessoEncerrado, () => acessoEncerrado?.Invoke()));

    private static IReadOnlyList<IElement> Consultas(IRenderedComponent<PainelDeConsultas> painel) =>
        painel.FindAll("li.aj-consulta");

    private static IElement Botao(IRenderedComponent<PainelDeConsultas> painel, string texto) =>
        painel.FindAll("button").Single(b => b.TextContent.Trim() == texto);

    private static IElement BotaoEm(IElement onde, string texto) =>
        onde.QuerySelectorAll("button").Single(b => b.TextContent.Trim() == texto);

    private static IElement Campo(IRenderedComponent<PainelDeConsultas> painel, string nome) =>
        painel.Find($".aj-consulta__formulario [name='{nome}']");

    // O valor que o Blazor liga ao campo: o bUnit o escreve como atributo "value" ou como conteúdo.
    private static string Valor(IElement campo) => campo.GetAttribute("value") ?? campo.TextContent;

    private static IElement ConsultaComTexto(IRenderedComponent<PainelDeConsultas> painel, string trecho) =>
        Consultas(painel).Single(c => c.TextContent.Contains(trecho, StringComparison.Ordinal));

    private static List<ConsultaDoProcessoDetalhe> Muitas(int quantas) =>
        [.. Enumerable.Range(1, quantas).Select(i => DaAna with
        {
            Id = Guid.NewGuid(), ConsultadaEm = DaAna.ConsultadaEm.AddDays(-i), Texto = $"Consulta número {i}.",
        })];

    [Fact]
    public void Lista_mostra_data_autor_movimentacao_e_texto_com_quebras()
    {
        var painel = Painel();

        painel.Find("section").ClassList.Should().Contain("aj-painel");
        painel.Find("section > h2").TextContent.Should().Be("Consultas e atualizações");
        var itens = Consultas(painel);
        itens.Should().HaveCount(2);

        var cabeca = itens[0].QuerySelector(".aj-consulta__cabeca")!.TextContent;
        cabeca.Should().Contain("12/12/2026 09:40").And.Contain("Ana Souza");
        itens[0].QuerySelector(".aj-consulta__movimentacao")!.TextContent.Should().Be("Última movimentação: 10/12/2026");
        itens[0].QuerySelector(".aj-comentario__texto")!.TextContent
            .Should().Be("Concluso para sentença desde 10/12.\nAguardando a decisão.");

        itens[1].QuerySelector(".aj-consulta__cabeca")!.TextContent.Should().Contain("05/12/2026 10:00").And.Contain("Beto Reis");
        itens[1].QuerySelector(".aj-consulta__movimentacao").Should().BeNull();
    }

    [Fact]
    public void Autor_nulo_aparece_como_autor_nao_identificado()
    {
        _noServidor.Clear();
        _noServidor.Add(DaAna with { AutorNome = null });

        var painel = Painel();

        Consultas(painel)[0].QuerySelector(".aj-consulta__cabeca")!.TextContent.Should().Contain("Autor não identificado");
    }

    [Fact]
    public void Registrada_em_so_quando_difere_da_consulta()
    {
        var painel = Painel();

        var itens = Consultas(painel);
        itens[0].QuerySelector(".aj-consulta__cabeca")!.TextContent.Should().Contain("registrada em 14/12/2026 08:15");
        itens[1].QuerySelector(".aj-consulta__cabeca")!.TextContent.Should().NotContain("registrada em");
    }

    [Fact]
    public void Corrigida_mostra_quem_e_quando_e_o_botao_de_versoes()
    {
        var painel = Painel();

        var itens = Consultas(painel);
        itens[1].QuerySelector(".aj-consulta__correcao")!.TextContent.Should().Contain("Corrigida em 14/12/2026 11:05 por Carla Lima");
        BotaoEm(itens[1], "Ver versões anteriores (2)").Should().NotBeNull();

        itens[0].QuerySelector(".aj-consulta__correcao").Should().BeNull();
        itens[0].TextContent.Should().NotContain("Corrigida").And.NotContain("Ver versões anteriores");
    }

    [Fact]
    public void Versoes_abrem_e_fecham()
    {
        var painel = Painel();

        BotaoEm(Consultas(painel)[1], "Ver versões anteriores (2)").Click();

        painel.WaitForAssertion(() => painel.FindAll(".aj-consulta__versoes > li").Should().HaveCount(2));
        Despachante.Recebidas.OfType<ListarVersoesDaConsulta>().Should().ContainSingle()
            .Which.Should().Be(new ListarVersoesDaConsulta(DaCarla.Id));
        var versoes = painel.FindAll(".aj-consulta__versoes > li");
        versoes[0].TextContent.Should().Contain("Versão 2 · escrita por Beto Reis em 10/12/2026 09:00")
            .And.Contain("05/12/2026 10:00").And.Contain("Última movimentação: 04/12/2026").And.Contain("Texto da segunda versão.");
        versoes[1].TextContent.Should().Contain("Versão 1 · escrita por Beto Reis em 05/12/2026 10:00")
            .And.Contain("Texto da primeira versão.").And.NotContain("Última movimentação");

        BotaoEm(Consultas(painel)[1], "Ocultar versões anteriores").Click();

        painel.FindAll(".aj-consulta__versoes").Should().BeEmpty();
        BotaoEm(Consultas(painel)[1], "Ver versões anteriores (2)").Should().NotBeNull();
    }

    [Fact]
    public void Corrigir_so_com_PodeCorrigir()
    {
        var painel = Painel();

        var itens = Consultas(painel);
        BotaoEm(itens[0], "Corrigir").Should().NotBeNull();
        itens[1].QuerySelectorAll("button").Should().NotContain(b => b.TextContent.Trim() == "Corrigir");
    }

    [Fact]
    public void Formulario_abre_com_a_data_e_a_hora_do_escritorio()
    {
        var painel = Painel();
        var antes = Fuso.ParaLocal(DateTime.UtcNow);

        Botao(painel, "Registrar consulta").Click();

        var depois = Fuso.ParaLocal(DateTime.UtcNow);
        var data = DateOnly.ParseExact(Valor(Campo(painel, "data-da-consulta")), "yyyy-MM-dd", CultureInfo.InvariantCulture);
        var hora = TimeOnly.ParseExact(Valor(Campo(painel, "hora-da-consulta")), "HH:mm", CultureInfo.InvariantCulture);
        var preenchido = data.ToDateTime(hora);
        preenchido.Should().BeOnOrAfter(antes.AddMinutes(-1)).And.BeOnOrBefore(depois);
        Valor(Campo(painel, "ultima-movimentacao")).Should().BeEmpty();
        Valor(Campo(painel, "andamento")).Should().BeEmpty();
        Campo(painel, "andamento").GetAttribute("maxlength").Should().Be("4000");
        Botao(painel, "Registrar").Should().NotBeNull();
        Botao(painel, "Cancelar").Should().NotBeNull();
    }

    [Fact]
    public void Sem_data_ou_hora_nao_envia()
    {
        var painel = Painel();
        Botao(painel, "Registrar consulta").Click();
        Campo(painel, "hora-da-consulta").Change("");
        Campo(painel, "andamento").Input("Sem novidade.");

        Botao(painel, "Registrar").Click();

        painel.Markup.Should().Contain("Informe a data e a hora da consulta.");
        Despachante.Recebidas.OfType<RegistrarConsultaDoProcesso>().Should().BeEmpty();

        Campo(painel, "hora-da-consulta").Change("10:00");
        Campo(painel, "data-da-consulta").Change("");
        Botao(painel, "Registrar").Click();

        Despachante.Recebidas.OfType<RegistrarConsultaDoProcesso>().Should().BeEmpty();
        Valor(Campo(painel, "andamento")).Should().Be("Sem novidade.");
    }

    [Fact]
    public void Registrar_envia_em_utc_avisa_e_recarrega()
    {
        var contagens = new List<int>();
        var painel = Painel(aoContar: contagens.Add);
        Botao(painel, "Registrar consulta").Click();
        Campo(painel, "data-da-consulta").Change("2026-12-13");
        Campo(painel, "hora-da-consulta").Change("15:20");
        Campo(painel, "ultima-movimentacao").Change("2026-12-11");
        Campo(painel, "andamento").Input("Juntada de petição.");

        Botao(painel, "Registrar").Click();

        painel.WaitForAssertion(() => painel.Markup.Should().Contain("Consulta registrada."));
        Despachante.Recebidas.OfType<RegistrarConsultaDoProcesso>().Should().ContainSingle().Which.Should().Be(
            new RegistrarConsultaDoProcesso(Processo, Fuso.ParaUtc(new DateTime(2026, 12, 13, 15, 20, 0)),
                new DateOnly(2026, 12, 11), "Juntada de petição."));
        Despachante.Recebidas.OfType<RegistrarConsultaDoProcesso>().Single().ConsultadaEm.Kind.Should().Be(DateTimeKind.Utc);
        painel.FindAll(".aj-consulta__formulario").Should().BeEmpty();
        Consultas(painel).Should().HaveCount(3);
        Consultas(painel)[0].QuerySelector(".aj-comentario__texto")!.TextContent.Should().Be("Juntada de petição.");
        contagens.Should().Equal(2, 3);
    }

    [Fact]
    public void Cancelar_fecha_o_formulario_e_descarta_o_texto()
    {
        var painel = Painel();
        Botao(painel, "Registrar consulta").Click();
        Campo(painel, "andamento").Input("Rascunho.");

        Botao(painel, "Cancelar").Click();

        painel.FindAll(".aj-consulta__formulario").Should().BeEmpty();
        Botao(painel, "Registrar consulta").Click();
        Valor(Campo(painel, "andamento")).Should().BeEmpty();
    }

    [Fact]
    public void Registrada_mas_recarga_falhou()
    {
        var chamadas = 0;
        Despachante.Responde<ListarConsultasDoProcesso, Resultado<ListaDeConsultasDoProcesso>>(_ => ++chamadas == 1
            ? Resultado<ListaDeConsultasDoProcesso>.Ok(new ListaDeConsultasDoProcesso([.. _noServidor], _noServidor.Count))
            : Resultado<ListaDeConsultasDoProcesso>.Falha(TipoErro.Validacao, "Falhou."));
        var painel = Painel();
        Botao(painel, "Registrar consulta").Click();
        Campo(painel, "andamento").Input("Juntada de petição.");

        Botao(painel, "Registrar").Click();

        painel.WaitForAssertion(() =>
            painel.Markup.Should().Contain("Consulta registrada, mas não foi possível atualizar a lista."));
    }

    [Fact]
    public void Falha_ao_registrar_mostra_a_mensagem_e_mantem_o_formulario()
    {
        Despachante.Responde<RegistrarConsultaDoProcesso, Resultado<Guid>>(
            Resultado<Guid>.Falha(TipoErro.Validacao, "Escreva o andamento encontrado."));
        var painel = Painel();
        Botao(painel, "Registrar consulta").Click();
        Campo(painel, "ultima-movimentacao").Change("2026-12-11");

        Botao(painel, "Registrar").Click();

        painel.WaitForAssertion(() => painel.Markup.Should().Contain("Escreva o andamento encontrado."));
        Valor(Campo(painel, "ultima-movimentacao")).Should().Be("2026-12-11");
    }

    [Fact]
    public void Correcao_abre_preenchida_com_a_versao_vigente()
    {
        var painel = Painel();

        BotaoEm(Consultas(painel)[0], "Corrigir").Click();

        Valor(Campo(painel, "data-da-consulta")).Should().Be("2026-12-12");
        Valor(Campo(painel, "hora-da-consulta")).Should().Be("09:40");
        Valor(Campo(painel, "ultima-movimentacao")).Should().Be("2026-12-10");
        Valor(Campo(painel, "andamento")).Should().Be(DaAna.Texto);
        Botao(painel, "Salvar correção").Should().NotBeNull();
        Botao(painel, "Cancelar").Should().NotBeNull();
        painel.FindAll(".aj-consulta__formulario").Should().ContainSingle();
    }

    [Fact]
    public void Correcao_sem_mudanca_avisa_nada_foi_alterado()
    {
        var painel = Painel();
        BotaoEm(Consultas(painel)[0], "Corrigir").Click();

        Botao(painel, "Salvar correção").Click();

        painel.WaitForAssertion(() => painel.Markup.Should().Contain("Nada foi alterado."));
        Despachante.Recebidas.OfType<CorrigirConsultaDoProcesso>().Should().ContainSingle().Which.Should().Be(
            new CorrigirConsultaDoProcesso(DaAna.Id, 1, DaAna.ConsultadaEm, DaAna.UltimaMovimentacaoEm, DaAna.Texto));
        painel.FindAll(".aj-consulta__formulario").Should().BeEmpty();
    }

    [Fact]
    public void Correcao_com_mudanca_avisa_e_recarrega()
    {
        var painel = Painel();
        BotaoEm(Consultas(painel)[0], "Corrigir").Click();
        Campo(painel, "andamento").Input("Texto corrigido.");

        Botao(painel, "Salvar correção").Click();

        painel.WaitForAssertion(() => painel.Markup.Should().Contain("Consulta corrigida."));
        painel.FindAll(".aj-consulta__formulario").Should().BeEmpty();
        Consultas(painel)[0].QuerySelector(".aj-comentario__texto")!.TextContent.Should().Be("Texto corrigido.");
        Despachante.Recebidas.OfType<ListarConsultasDoProcesso>().Should().HaveCount(2);
    }

    [Fact]
    public void Conflito_mantem_o_texto_mostra_a_atual_e_salva_por_cima()
    {
        var painel = Painel();
        BotaoEm(Consultas(painel)[0], "Corrigir").Click();
        Campo(painel, "andamento").Input("Minha correção.");
        // Outra pessoa corrige antes.
        _noServidor[0] = DaAna with { Texto = "Texto do colega.", NumeroDaVersao = 2, VersaoEscritaPorNome = "Carla Lima" };

        Botao(painel, "Salvar correção").Click();

        painel.WaitForAssertion(() => painel.Markup.Should().Contain(ConsultasDoProcessoOpcoes.Alterada));
        painel.Find(".aj-consulta__atual").TextContent.Should().Contain("Texto do colega.");
        Valor(Campo(painel, "andamento")).Should().Be("Minha correção.");
        Botao(painel, "Descartar minha correção").Should().NotBeNull();

        Botao(painel, "Salvar por cima").Click();

        painel.WaitForAssertion(() => painel.Markup.Should().Contain("Consulta corrigida."));
        var pedidos = Despachante.Recebidas.OfType<CorrigirConsultaDoProcesso>().ToList();
        pedidos.Should().HaveCount(2);
        pedidos[0].NumeroDaVersaoVista.Should().Be(1);
        pedidos[1].NumeroDaVersaoVista.Should().Be(2);
        pedidos[1].Texto.Should().Be("Minha correção.");
        painel.FindAll(".aj-consulta__formulario").Should().BeEmpty();
        Consultas(painel)[0].QuerySelector(".aj-comentario__texto")!.TextContent.Should().Be("Minha correção.");
    }

    // A releitura do conflito falhou: o formulário (com o texto digitado) continua à vista, com como sair dele.
    [Fact]
    public void Conflito_com_falha_na_releitura_mantem_o_formulario_a_vista()
    {
        var chamadas = 0;
        Despachante.Responde<ListarConsultasDoProcesso, Resultado<ListaDeConsultasDoProcesso>>(_ => ++chamadas == 1
            ? Resultado<ListaDeConsultasDoProcesso>.Ok(new ListaDeConsultasDoProcesso([.. _noServidor], _noServidor.Count))
            : Resultado<ListaDeConsultasDoProcesso>.Falha(TipoErro.Validacao, "Falhou."));
        var painel = Painel();
        BotaoEm(Consultas(painel)[0], "Corrigir").Click();
        Campo(painel, "andamento").Input("Minha correção.");
        _noServidor[0] = DaAna with { Texto = "Texto do colega.", NumeroDaVersao = 2 };

        Botao(painel, "Salvar correção").Click();

        painel.WaitForAssertion(() => painel.Markup.Should().Contain("Esta consulta foi corrigida por outra pessoa"));
        Valor(Campo(painel, "andamento")).Should().Be("Minha correção.");
        Botao(painel, "Cancelar").Click();
        painel.FindAll(".aj-consulta__formulario").Should().BeEmpty();
        Botao(painel, "Registrar consulta").HasAttribute("disabled").Should().BeFalse();
    }

    // No conflito, a correção do colega virou versão anterior: as versões abertas daquela consulta são relidas.
    [Fact]
    public void Versoes_abertas_sao_relidas_no_conflito()
    {
        _noServidor[1] = DaCarla with { PodeCorrigir = true };
        var painel = Painel();
        BotaoEm(ConsultaComTexto(painel, "Sem movimentação nova."), "Ver versões anteriores (2)").Click();
        painel.WaitForAssertion(() => painel.FindAll(".aj-consulta__versoes > li").Should().HaveCount(2));
        BotaoEm(ConsultaComTexto(painel, "Sem movimentação nova."), "Corrigir").Click();
        Campo(painel, "andamento").Input("Minha correção.");
        // Outra pessoa corrige antes: a versão 3 vira anterior.
        _versoes[DaCarla.Id].Insert(0, new VersaoDaConsultaDetalhe(3, DaCarla.ConsultadaEm, null, DaCarla.Texto,
            DaCarla.VersaoEscritaPorNome, DaCarla.VersaoEscritaEm));
        _noServidor[1] = _noServidor[1] with { Texto = "Texto do colega.", NumeroDaVersao = 4 };

        Botao(painel, "Salvar correção").Click();

        painel.WaitForAssertion(() => painel.FindAll(".aj-consulta__versoes > li").Should().HaveCount(3));
        Valor(Campo(painel, "andamento")).Should().Be("Minha correção.");
    }

    [Fact]
    public void Descartar_minha_correcao_fecha_o_formulario()
    {
        var painel = Painel();
        BotaoEm(Consultas(painel)[0], "Corrigir").Click();
        Campo(painel, "andamento").Input("Minha correção.");
        _noServidor[0] = DaAna with { Texto = "Texto do colega.", NumeroDaVersao = 2 };
        Botao(painel, "Salvar correção").Click();
        painel.WaitForAssertion(() => Botao(painel, "Descartar minha correção").Should().NotBeNull());

        Botao(painel, "Descartar minha correção").Click();

        painel.FindAll(".aj-consulta__formulario").Should().BeEmpty();
        painel.FindAll(".aj-consulta__atual").Should().BeEmpty();
        Consultas(painel)[0].QuerySelector(".aj-comentario__texto")!.TextContent.Should().Be("Texto do colega.");
        Despachante.Recebidas.OfType<CorrigirConsultaDoProcesso>().Should().ContainSingle();
    }

    [Fact]
    public void Um_formulario_por_vez()
    {
        var painel = Painel();

        Botao(painel, "Registrar consulta").Click();

        Botao(painel, "Registrar consulta").HasAttribute("disabled").Should().BeTrue();
        BotaoEm(Consultas(painel)[0], "Corrigir").HasAttribute("disabled").Should().BeTrue();

        Botao(painel, "Cancelar").Click();
        BotaoEm(Consultas(painel)[0], "Corrigir").HasAttribute("disabled").Should().BeFalse();
        BotaoEm(Consultas(painel)[0], "Corrigir").Click();

        Botao(painel, "Registrar consulta").HasAttribute("disabled").Should().BeTrue();
        painel.FindAll(".aj-consulta__formulario").Should().ContainSingle();
    }

    [Fact]
    public void Corrigir_das_outras_fica_desabilitado_durante_uma_correcao()
    {
        _noServidor[1] = DaCarla with { PodeCorrigir = true };
        var painel = Painel();

        BotaoEm(Consultas(painel)[0], "Corrigir").Click();

        BotaoEm(ConsultaComTexto(painel, "Sem movimentação nova."), "Corrigir").HasAttribute("disabled").Should().BeTrue();
    }

    [Fact]
    public void Mostrar_todas_e_o_modo_continua_depois_de_registrar()
    {
        _noServidor.Clear();
        _noServidor.AddRange(Muitas(12));
        var painel = Painel();
        Consultas(painel).Should().HaveCount(10);

        Botao(painel, "Mostrar todas (12)").Click();

        painel.WaitForAssertion(() => Consultas(painel).Should().HaveCount(12));
        Despachante.Recebidas.OfType<ListarConsultasDoProcesso>().Last().Should().Be(new ListarConsultasDoProcesso(Processo, true));
        painel.FindAll("button").Should().NotContain(b => b.TextContent.StartsWith("Mostrar todas", StringComparison.Ordinal));

        Botao(painel, "Registrar consulta").Click();
        Campo(painel, "andamento").Input("Nova.");
        Botao(painel, "Registrar").Click();

        painel.WaitForAssertion(() => Consultas(painel).Should().HaveCount(13));
        Despachante.Recebidas.OfType<ListarConsultasDoProcesso>().Last().Todas.Should().BeTrue();
    }

    [Fact]
    public void Versoes_abertas_sao_relidas_depois_da_correcao()
    {
        _noServidor[1] = DaCarla with { PodeCorrigir = true };
        var painel = Painel();
        BotaoEm(ConsultaComTexto(painel, "Sem movimentação nova."), "Ver versões anteriores (2)").Click();
        painel.WaitForAssertion(() => painel.FindAll(".aj-consulta__versoes > li").Should().HaveCount(2));

        BotaoEm(ConsultaComTexto(painel, "Sem movimentação nova."), "Corrigir").Click();
        Campo(painel, "andamento").Input("Agora há movimentação.");
        Botao(painel, "Salvar correção").Click();

        painel.WaitForAssertion(() => painel.FindAll(".aj-consulta__versoes > li").Should().HaveCount(3));
        Despachante.Recebidas.OfType<ListarVersoesDaConsulta>().Should().HaveCount(2);
        painel.FindAll(".aj-consulta__versoes > li")[0].TextContent.Should().Contain("Versão 3").And.Contain("Sem movimentação nova.");
        BotaoEm(ConsultaComTexto(painel, "Agora há movimentação."), "Ocultar versões anteriores").Should().NotBeNull();
    }

    [Fact]
    public void Vazio_mostra_nenhuma_consulta_registrada()
    {
        _noServidor.Clear();

        var painel = Painel();

        painel.Find(".aj-estado-lista").TextContent.Should().Contain("Nenhuma consulta registrada.");
        Botao(painel, "Registrar consulta").Should().NotBeNull();
    }

    [Fact]
    public void Erro_na_lista_nao_finge_vazio_e_tentar_de_novo_le_outra_vez()
    {
        var chamadas = 0;
        Despachante.Responde<ListarConsultasDoProcesso, Resultado<ListaDeConsultasDoProcesso>>(_ => ++chamadas == 1
            ? Resultado<ListaDeConsultasDoProcesso>.Falha(TipoErro.Validacao, "Falhou.")
            : Resultado<ListaDeConsultasDoProcesso>.Ok(new ListaDeConsultasDoProcesso([DaAna], 1)));
        var contagens = new List<int>();

        var painel = Painel(aoContar: contagens.Add);

        painel.Find("[role=alert]").TextContent.Should().Contain("Não foi possível carregar as consultas do processo.");
        painel.Markup.Should().NotContain("Nenhuma consulta registrada.");
        contagens.Should().BeEmpty();

        Botao(painel, "Tentar de novo").Click();

        painel.WaitForAssertion(() => Consultas(painel).Should().ContainSingle());
        contagens.Should().Equal(1);
    }

    [Fact]
    public void Erro_nas_versoes_e_tentar_de_novo()
    {
        var chamadas = 0;
        Despachante.Responde<ListarVersoesDaConsulta, Resultado<IReadOnlyList<VersaoDaConsultaDetalhe>>>(_ => ++chamadas == 1
            ? Resultado<IReadOnlyList<VersaoDaConsultaDetalhe>>.Falha(TipoErro.Validacao, "Falhou.")
            : Resultado<IReadOnlyList<VersaoDaConsultaDetalhe>>.Ok([Versao2DaCarla, Versao1DaCarla]));
        var painel = Painel();

        BotaoEm(Consultas(painel)[1], "Ver versões anteriores (2)").Click();

        painel.WaitForAssertion(() => Consultas(painel)[1].TextContent
            .Should().Contain("Não foi possível carregar as versões anteriores."));
        BotaoEm(Consultas(painel)[1], "Tentar de novo").Click();

        painel.WaitForAssertion(() => painel.FindAll(".aj-consulta__versoes > li").Should().HaveCount(2));
    }

    [Fact]
    public void Conta_para_a_aba()
    {
        _noServidor.Clear();
        _noServidor.AddRange(Muitas(12));
        var contagens = new List<int>();

        Painel(aoContar: contagens.Add);

        contagens.Should().Equal(12);
    }

    [Fact]
    public void Processo_que_sumiu_avisa_a_ficha()
    {
        Despachante.Responde<ListarConsultasDoProcesso, Resultado<ListaDeConsultasDoProcesso>>(
            Resultado<ListaDeConsultasDoProcesso>.Falha(TipoErro.NaoEncontrado, "Processo não encontrado."));
        var avisada = false;

        var painel = Painel(naoEncontrado: () => { avisada = true; });

        avisada.Should().BeTrue();
        painel.Find(".aj-estado-lista").TextContent.Should().Be("Processo não encontrado.");
        painel.FindAll("button").Should().BeEmpty();
    }

    [Fact]
    public void Acesso_negado_avisa_a_pagina_e_nao_finge_lista_vazia()
    {
        Despachante.Responde<ListarConsultasDoProcesso, Resultado<ListaDeConsultasDoProcesso>>(
            Resultado<ListaDeConsultasDoProcesso>.Falha(TipoErro.AcessoNegado, "Acesso negado."));
        var encerrado = false;

        var painel = Painel(acessoEncerrado: () => { encerrado = true; });

        encerrado.Should().BeTrue();
        painel.Markup.Should().NotContain("Nenhuma consulta registrada.");
        painel.FindAll("button").Should().BeEmpty();
    }
}
