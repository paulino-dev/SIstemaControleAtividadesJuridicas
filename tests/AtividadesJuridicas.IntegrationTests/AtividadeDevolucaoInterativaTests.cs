using AtividadesJuridicas.Application.Atividades;
using AtividadesJuridicas.Application.Comum;
using AtividadesJuridicas.Domain.Atividades;
using AtividadesJuridicas.Web.Components.Atividades;
using AtividadesJuridicas.Web.Components.Layout;
using AtividadesJuridicas.Web.Components.Pages;
using Bunit;
using Bunit.TestDoubles;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using static AtividadesJuridicas.Web.Components.Atividades.MotivoComResponsaveis;

namespace AtividadesJuridicas.IntegrationTests;

/// <summary>
/// Devolver e reabrir pelo diálogo que abre sobre a ficha (princípio 1 de docs/principios-da-aplicacao.md): o motivo e
/// os responsáveis que voltam a ter a parte pendente. Aqui o componente é desenhado sozinho, com a atividade que a ficha
/// lhe passa; a abertura pela ficha (com a releitura) fica em <see cref="AtividadeFichaInterativaTests"/>. Os endereços
/// antigos (<c>/devolver</c> e <c>/reabrir</c>) só levam à ficha.
/// </summary>
public class AtividadeDevolucaoInterativaTests : TelaInterativa
{
    private static readonly Guid Id = Guid.Parse("0199a3f2-7c1e-7000-8000-0000000000a2");
    private static readonly Guid Beatriz = Guid.Parse("0199a3f2-7c1e-7000-8000-00000000b001");
    private static readonly Guid Otavio = Guid.Parse("0199a3f2-7c1e-7000-8000-00000000b005");
    private static readonly Guid Helena = Guid.Parse("0199a3f2-7c1e-7000-8000-00000000b006");
    private static readonly Guid Produtor = Guid.Parse("0199a3f2-7c1e-7000-8000-0000000000d1");
    private static readonly DateTime Concluida = new(2026, 10, 8, 12, 15, 0, DateTimeKind.Utc);

    // Editar, DefinirResponsaveis, TrocarRevisor, ConcluirMinhaParte, AprovarOuDevolver, Reabrir, Excluir,
    // Suspender, Retomar, Cancelar, Reativar.
    private static readonly AcoesDaAtividade DaFeita = new(true, false, true, false, true, false, true, false, false, false, false);

    private static AtividadeDetalhe Atividade(params (Guid Id, string Nome)[] responsaveis) => new(
        Id, "Minuta de acordo trabalhista", "Redigir a minuta.", new DateOnly(2026, 10, 9), StatusAtividade.Feita, false,
        null, null, null, null, null, null, null,
        TipoAutor.Usuario, "Diana Diretora", AtorDaDiretoria.Id, "Diana Diretora",
        [.. responsaveis.Select(r => new ResponsavelDetalhe(r.Id, r.Nome, true, null, Concluida))],
        [], DaFeita, 7u, 2);

    private static readonly AtividadeDetalhe ComDois = Atividade((Beatriz, "Beatriz Lins"), (Otavio, "Otávio Brandão"));

    private int _fechou;
    private string? _concluiu;
    private int _recusou;
    private int _perdeuOAcesso;

    private IRenderedComponent<MotivoComResponsaveis> Motivo(AcaoDeMotivo? acao, AtividadeDetalhe? detalhe = null)
    {
        Despachante
            .Responde<DevolverAtividade, Resultado>(Resultado.Ok())
            .Responde<ReabrirAtividade, Resultado>(Resultado.Ok());
        return Desenhar<MotivoComResponsaveis>(p => p
            .Add(m => m.Detalhe, detalhe ?? ComDois)
            .Add(m => m.Acao, acao)
            .Add(m => m.AoFechar, EventCallback.Factory.Create(this, () => _fechou++))
            .Add(m => m.AoConcluir, EventCallback.Factory.Create<string>(this, texto => _concluiu = texto))
            .Add(m => m.AoRecusar, EventCallback.Factory.Create(this, () => _recusou++))
            .Add(m => m.AoPerderOAcesso, EventCallback.Factory.Create(this, () => _perdeuOAcesso++)));
    }

    private static void Escrever(IRenderedComponent<MotivoComResponsaveis> tela, string motivo) =>
        tela.Find("dialog textarea.aj-campo").Change(motivo);

    private static void Marcar(IRenderedComponent<MotivoComResponsaveis> tela, string nome, bool marcado) =>
        Caixa(tela, nome).Change(marcado);

    private static AngleSharp.Dom.IElement Caixa(IRenderedComponent<MotivoComResponsaveis> tela, string nome) =>
        tela.FindAll("dialog fieldset.aj-conjunto label.aj-opcao").Single(l => l.TextContent == nome).QuerySelector("input")!;

    private static void Enviar(IRenderedComponent<MotivoComResponsaveis> tela) => tela.Find("form#formulario-do-motivo").Submit();

    private static List<string> Rodape(IRenderedComponent<MotivoComResponsaveis> tela) =>
        [.. tela.FindAll("dialog .aj-dialogo__rodape button").Select(b => b.TextContent.Trim())];

    [Fact]
    public void Fechado_nao_desenha_o_dialogo()
    {
        var tela = Motivo(null);

        tela.FindAll("dialog").Should().BeEmpty();
    }

    [Fact]
    public void Devolver_abre_com_titulo_ajuda_e_todos_marcados()
    {
        var tela = Motivo(AcaoDeMotivo.Devolver);

        var dialogo = tela.Find("dialog#devolver");
        tela.Find("#devolver-titulo").TextContent.Should().Be("Devolver para correção");
        dialogo.GetAttribute("aria-describedby").Should().Be("devolver-ajuda");
        var corpo = tela.Find("dialog .aj-dialogo__corpo").Children;
        corpo.Select(c => c.TagName.ToLowerInvariant()).Should().Equal("span", "form");
        corpo[0].ClassName.Should().Be("aj-ajuda");
        corpo[0].Id.Should().Be("devolver-ajuda");
        corpo[0].TextContent.Should().Be("Minuta de acordo trabalhista");
        tela.Find("dialog legend").TextContent.Should().Be("Responsáveis que voltam a ter a parte pendente");
        tela.FindAll("dialog fieldset.aj-conjunto label.aj-opcao").Select(l => l.TextContent).Should().Equal("Beatriz Lins", "Otávio Brandão");
        tela.FindAll("dialog fieldset.aj-conjunto input").Should().HaveCount(2).And.OnlyContain(c => c.HasAttribute("checked"));
        tela.Find("dialog textarea").GetAttribute("value").Should().BeNullOrEmpty();
        Rodape(tela).Should().Equal("Voltar", "Devolver");
        tela.Find("dialog button[type=submit]").GetAttribute("form").Should().Be("formulario-do-motivo");
        tela.Find("dialog button[type=submit] svg").Should().NotBeNull("o envio leva o ícone de devolver");
    }

    [Fact]
    public void Reabrir_abre_com_o_titulo_e_o_botao_de_reabrir()
    {
        var tela = Motivo(AcaoDeMotivo.Reabrir);

        tela.Find("dialog#reabrir").GetAttribute("aria-describedby").Should().Be("reabrir-ajuda");
        tela.Find("#reabrir-titulo").TextContent.Should().Be("Reabrir atividade");
        Rodape(tela).Should().Equal("Voltar", "Reabrir");
    }

    [Fact]
    public void Sem_motivo_e_sem_responsavel_mostra_os_dois_erros_e_nao_envia()
    {
        var tela = Motivo(AcaoDeMotivo.Devolver);
        Escrever(tela, "   ");
        Marcar(tela, "Beatriz Lins", false);
        Marcar(tela, "Otávio Brandão", false);

        Enviar(tela);

        tela.Markup.Should().Contain("Informe o motivo.");
        var conjunto = tela.Find("fieldset.aj-conjunto");
        conjunto.GetAttribute("aria-invalid").Should().Be("true");
        conjunto.GetAttribute("aria-describedby").Should().Be("erro-dos-responsaveis");
        tela.Find("#erro-dos-responsaveis").TextContent.Should().Be("Marque ao menos um responsável.");
        tela.Find("fieldset.aj-conjunto legend").ClassName.Should().Be("aj-rotulo aj-rotulo--erro");
        Despachante.Recebidas.OfType<DevolverAtividade>().Should().BeEmpty();
    }

    // ---- Marca Urgente (#12) ----

    // A concluída guarda a marca sem mostrá-la (MostraUrgente falso); reaberta, volta com ela.
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Reabrir_mostra_Urgente_pela_marca_guardada(bool urgente)
    {
        var concluida = ComDois with { Status = StatusAtividade.Concluida, Urgente = urgente, MostraUrgente = false };

        var tela = Motivo(AcaoDeMotivo.Reabrir, concluida);

        tela.FindAll("dialog form#formulario-do-motivo .aj-etiqueta--urgente").Should().HaveCount(urgente ? 1 : 0);
        if (urgente)
            tela.Find("dialog form#formulario-do-motivo .aj-etiqueta--urgente").ParentElement!.TextContent.Should().Be("Volta com a marca Urgente");
    }

    [Fact]
    public void Devolver_nao_mostra_a_marca()
    {
        var tela = Motivo(AcaoDeMotivo.Devolver, ComDois with { Urgente = true, MostraUrgente = true });

        tela.FindAll(".aj-etiqueta--urgente").Should().BeEmpty();
    }

    [Fact]
    public void Desmarcar_um_envia_so_o_outro_com_o_motivo_aparado_e_conclui()
    {
        var tela = Motivo(AcaoDeMotivo.Devolver);
        Escrever(tela, "  Corrigir a cláusula.  ");
        Marcar(tela, "Beatriz Lins", false);

        Enviar(tela);

        tela.WaitForAssertion(() => _concluiu.Should().Be("Atividade devolvida para correção."));
        Despachante.Recebidas.OfType<DevolverAtividade>().Should().ContainSingle()
            .Which.Should().BeEquivalentTo(new DevolverAtividade(Id, "Corrigir a cláusula.", [Otavio]));
        Despachante.Recebidas.OfType<ReabrirAtividade>().Should().BeEmpty();
        _recusou.Should().Be(0);
    }

    [Fact]
    public void Reabrir_envia_a_reabertura_e_conclui_com_atividade_reaberta()
    {
        var tela = Motivo(AcaoDeMotivo.Reabrir);
        Escrever(tela, "O cliente pediu uma nova versão.");

        Enviar(tela);

        tela.WaitForAssertion(() => _concluiu.Should().Be("Atividade reaberta."));
        var enviado = Despachante.Recebidas.OfType<ReabrirAtividade>().Should().ContainSingle().Subject;
        enviado.Motivo.Should().Be("O cliente pediu uma nova versão.");
        enviado.Responsaveis.Should().Equal(Beatriz, Otavio);
        Despachante.Recebidas.OfType<DevolverAtividade>().Should().BeEmpty();
    }

    [Theory]
    [InlineData(TipoErro.Validacao, "Somente o revisor da atividade pode aprová-la ou devolvê-la.")]
    [InlineData(TipoErro.Conflito, "A atividade foi alterada por outra pessoa. Recarregue e tente novamente.")]
    public void Recusa_mostra_o_aviso_mantem_o_digitado_e_avisa_a_ficha(TipoErro erro, string mensagem)
    {
        var tela = Motivo(AcaoDeMotivo.Devolver);
        Despachante.Responde<DevolverAtividade, Resultado>(Resultado.Falha(erro, mensagem));
        Escrever(tela, "Rever o valor da terceira parcela.");
        Marcar(tela, "Otávio Brandão", false);

        Enviar(tela);

        tela.WaitForAssertion(() => tela.Find("dialog .aj-dialogo__corpo > p.aj-aviso--erro").TextContent.Should().Contain(mensagem));
        tela.Find("dialog .aj-dialogo__corpo").FirstElementChild!.ClassList.Should().Contain("aj-aviso--erro");
        tela.Find("dialog textarea").GetAttribute("value").Should().Be("Rever o valor da terceira parcela.");
        Caixa(tela, "Otávio Brandão").HasAttribute("checked").Should().BeFalse();
        Caixa(tela, "Beatriz Lins").HasAttribute("checked").Should().BeTrue();
        _recusou.Should().Be(1);
        _concluiu.Should().BeNull();
        UltimoFocoPedido().Arguments[0].ShouldBeElementReferenceTo(tela.Find("p.aj-aviso--erro"));

        var focos = FocosDeElementoPedidos;
        Enviar(tela);

        tela.WaitForAssertion(() => FocosDeElementoPedidos.Should().BeGreaterThan(focos, "a mesma recusa revela o aviso de novo"));
        _recusou.Should().Be(2);
    }

    [Fact]
    public void Acesso_negado_no_envio_avisa_a_ficha()
    {
        var tela = Motivo(AcaoDeMotivo.Devolver);
        Despachante.Responde<DevolverAtividade, Resultado>(Resultado.Falha(TipoErro.AcessoNegado, "Acesso negado."));
        Escrever(tela, "Rever a cláusula.");

        Enviar(tela);

        tela.WaitForAssertion(() => _perdeuOAcesso.Should().Be(1));
        tela.FindAll("p.aj-aviso--erro").Should().BeEmpty();
        _recusou.Should().Be(0);
    }

    [Fact]
    public void Durante_o_envio_nada_fecha_e_um_segundo_envio_nao_dispara()
    {
        var tela = Motivo(AcaoDeMotivo.Devolver);
        var resposta = new TaskCompletionSource<Resultado>();
        Despachante.RespondeDepois<DevolverAtividade, Resultado>(resposta.Task);
        Escrever(tela, "Rever a cláusula.");

        Enviar(tela);

        tela.Find("dialog textarea").HasAttribute("disabled").Should().BeTrue();
        tela.FindAll("dialog fieldset input").Should().OnlyContain(c => c.HasAttribute("disabled"));
        tela.FindAll("dialog .aj-dialogo__rodape button").Should().OnlyContain(b => b.HasAttribute("disabled"));
        tela.Find("dialog button[aria-label='Fechar']").HasAttribute("disabled").Should().BeTrue();
        tela.FindComponent<Dialogo>().Instance.Ocupado.Should().BeTrue();

        tela.InvokeAsync(() => tela.FindComponent<Dialogo>().Instance.PedirParaFecharAsync());
        Enviar(tela);

        _fechou.Should().Be(0);
        Despachante.Recebidas.OfType<DevolverAtividade>().Should().ContainSingle();
        tela.InvokeAsync(() => resposta.SetResult(Resultado.Ok()));
        tela.WaitForAssertion(() => _concluiu.Should().Be("Atividade devolvida para correção."));
    }

    [Fact]
    public void Depois_do_sucesso_os_botoes_ficam_travados()
    {
        var tela = Motivo(AcaoDeMotivo.Devolver);
        Escrever(tela, "Rever a cláusula.");

        Enviar(tela);
        tela.WaitForAssertion(() => _concluiu.Should().NotBeNull());
        Enviar(tela);

        Despachante.Recebidas.OfType<DevolverAtividade>().Should().ContainSingle();
        tela.FindAll("dialog .aj-dialogo__rodape button").Should().OnlyContain(b => b.HasAttribute("disabled"));
    }

    [Theory]
    [InlineData("Voltar")]
    [InlineData("Fechar")]
    [InlineData("Esc")]
    public void Voltar_fechar_e_Esc_pedem_para_fechar_sem_enviar(string como)
    {
        var tela = Motivo(AcaoDeMotivo.Devolver);
        Escrever(tela, "Rascunho que não vai.");

        switch (como)
        {
            case "Voltar":
                tela.FindAll("dialog .aj-dialogo__rodape button").Single(b => b.TextContent == "Voltar").Click();
                break;
            case "Fechar":
                tela.Find("dialog button[aria-label='Fechar']").Click();
                break;
            default:
                tela.InvokeAsync(() => tela.FindComponent<Dialogo>().Instance.PedirParaFecharAsync());
                break;
        }

        _fechou.Should().Be(1);
        Despachante.Recebidas.OfType<DevolverAtividade>().Should().BeEmpty();
    }

    [Fact]
    public void Reabrir_o_dialogo_zera_o_formulario()
    {
        var tela = Motivo(AcaoDeMotivo.Devolver);
        Despachante.Responde<DevolverAtividade, Resultado>(Resultado.Falha(TipoErro.Validacao, "Não deu."));
        Escrever(tela, "Rascunho.");
        Marcar(tela, "Beatriz Lins", false);
        Enviar(tela);
        tela.WaitForAssertion(() => tela.FindAll("p.aj-aviso--erro").Should().ContainSingle());

        tela.Render(p => p.Add(m => m.Acao, (AcaoDeMotivo?)null));
        tela.FindAll("dialog").Should().BeEmpty();
        tela.Render(p => p.Add(m => m.Acao, AcaoDeMotivo.Devolver));

        tela.Find("dialog textarea").GetAttribute("value").Should().BeNullOrEmpty();
        tela.FindAll("dialog fieldset.aj-conjunto input").Should().HaveCount(2).And.OnlyContain(c => c.HasAttribute("checked"));
        tela.FindAll("p.aj-aviso--erro").Should().BeEmpty();
        Rodape(tela).Should().Equal("Voltar", "Devolver");
        tela.FindAll("dialog .aj-dialogo__rodape button").Should().OnlyContain(b => !b.HasAttribute("disabled"));
    }

    [Fact]
    public void Detalhe_novo_ao_abrir_traz_os_responsaveis_dele()
    {
        var tela = Motivo(AcaoDeMotivo.Devolver);
        tela.Render(p => p.Add(m => m.Acao, (AcaoDeMotivo?)null));

        tela.Render(p => p
            .Add(m => m.Detalhe, Atividade((Beatriz, "Beatriz Lins"), (Otavio, "Otávio Brandão"), (Helena, "Helena Prado")))
            .Add(m => m.Acao, AcaoDeMotivo.Devolver));

        tela.FindAll("dialog fieldset.aj-conjunto label.aj-opcao").Select(l => l.TextContent)
            .Should().Equal("Beatriz Lins", "Otávio Brandão", "Helena Prado");
        tela.FindAll("dialog fieldset.aj-conjunto input").Should().OnlyContain(c => c.HasAttribute("checked"));
    }

    // ---- Os endereços antigos ----

    private BunitNavigationManager Navegacao => Services.GetRequiredService<BunitNavigationManager>();

    [Fact]
    public void Endereco_antigo_de_devolver_vai_a_ficha_substituindo_o_historico()
    {
        Navegacao.NavigateTo($"/atividades/{Id}/devolver");

        Desenhar<AtividadeDevolver>(p => p.Add(x => x.Id, Id));

        var destino = Navegacao.History.First();
        destino.Uri.Should().Be($"/atividades/{Id}");
        destino.Options.ReplaceHistoryEntry.Should().BeTrue();
        Despachante.Recebidas.Should().BeEmpty();
    }

    [Fact]
    public void Endereco_antigo_de_reabrir_vai_a_ficha_com_a_origem()
    {
        Navegacao.NavigateTo($"/atividades/{Id}/reabrir?de=produtores&produtor={Produtor}&mes=2026-11");

        Desenhar<AtividadeReabrir>(p => p.Add(x => x.Id, Id));

        var destino = Navegacao.History.First();
        destino.Uri.Should().Be($"/atividades/{Id}?de=produtores&produtor={Produtor}&mes=2026-11");
        destino.Options.ReplaceHistoryEntry.Should().BeTrue();
        Despachante.Recebidas.Should().BeEmpty();
    }

    [Fact]
    public void Endereco_antigo_de_devolver_vai_a_ficha_com_a_origem_do_calendario()
    {
        Navegacao.NavigateTo($"/atividades/{Id}/devolver?de=calendario&visao=semana&data=2026-12-14");

        Desenhar<AtividadeDevolver>(p => p.Add(x => x.Id, Id));

        Navegacao.History.First().Uri.Should().Be($"/atividades/{Id}?de=calendario&visao=semana&data=2026-12-14");
    }

    [Fact]
    public void Endereco_antigo_com_produtor_invalido_leva_so_o_de()
    {
        Navegacao.NavigateTo($"/atividades/{Id}/reabrir?de=produtores&produtor=nao-e-um-id");

        Desenhar<AtividadeReabrir>(p => p.Add(x => x.Id, Id));

        Navegacao.History.First().Uri.Should().Be($"/atividades/{Id}?de=produtores");
    }
}
