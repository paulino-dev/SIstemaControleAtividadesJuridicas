using AngleSharp.Dom;
using AtividadesJuridicas.Application.Atividades;
using AtividadesJuridicas.Application.Comum;
using AtividadesJuridicas.Application.Identidade;
using AtividadesJuridicas.Domain.Atividades;
using AtividadesJuridicas.Domain.Identidade;
using AtividadesJuridicas.Web.Components.Atividades;
using Bunit;

namespace AtividadesJuridicas.IntegrationTests;

/// <summary>
/// O quadro "Responsáveis" da ficha da atividade sozinho: fechado (a lista, o botão e o revisor no pé) e aberto (a
/// releitura, as pessoas, a data, o revisor, as validações, a gravação e os desfechos). A ficha com o quadro fica em
/// <see cref="AtividadeFichaInterativaTests"/>.
/// </summary>
public class ResponsaveisDaAtividadeInterativosTests : TelaInterativa
{
    private static readonly Guid Id = Guid.Parse("0199a3f2-7c1e-7000-8000-0000000000a1");
    private static readonly Guid Beatriz = Guid.Parse("0199a3f2-7c1e-7000-8000-00000000b001");
    private static readonly Guid Camila = Guid.Parse("0199a3f2-7c1e-7000-8000-00000000b002");
    private static readonly Guid Helena = Guid.Parse("0199a3f2-7c1e-7000-8000-00000000b003");
    private static readonly Guid Marina = Guid.Parse("0199a3f2-7c1e-7000-8000-00000000b004");
    private static readonly Guid Otavio = Guid.Parse("0199a3f2-7c1e-7000-8000-00000000b005");
    private static readonly Guid Ricardo = Guid.Parse("0199a3f2-7c1e-7000-8000-00000000b006");
    private static readonly Guid Davi = Guid.Parse("0199a3f2-7c1e-7000-8000-00000000b007");

    private const string PrimeiroControle =
        "#formulario-de-responsaveis input:not([disabled]), #formulario-de-responsaveis select:not([disabled]), " +
        "#formulario-de-responsaveis button";

    private const string BotoesDeAbrir = "#alterar-responsaveis, #escolher-responsaveis";

    // Editar, DefinirResponsaveis, TrocarRevisor, ConcluirMinhaParte, AprovarOuDevolver, Reabrir, Excluir,
    // Suspender, Retomar, Cancelar, Reativar.
    private static readonly AcoesDaAtividade Completa = new(true, true, true, false, false, false, true, true, false, true, false);
    private static readonly AcoesDaAtividade SoRevisor = new(true, false, true, false, false, false, true, true, false, true, false);
    private static readonly AcoesDaAtividade Nenhuma = new(true, false, false, false, false, false, true, false, false, false, false);

    private static UsuarioResumo Usuario(Guid id, string nome, TipoPerfil tipo, bool ativo = true) =>
        new(id, nome, $"{id:N}@x.com", Guid.Empty, tipo == TipoPerfil.Diretoria ? "Diretoria" : "Produção", tipo, null, ativo, null);

    // O Otávio é responsável e está inativo; o Ricardo é responsável e não vem na lista de usuários; o Davi é um
    // diretor inativo (não entra como revisor).
    private static readonly IReadOnlyList<UsuarioResumo> Usuarios =
    [
        Usuario(Marina, "Marina Couto", TipoPerfil.Diretoria),
        Usuario(Beatriz, "Beatriz Lins", TipoPerfil.Producao),
        Usuario(Otavio, "Otávio Brandão", TipoPerfil.Producao, ativo: false),
        Usuario(Camila, "Camila Prado", TipoPerfil.Producao),
        Usuario(Helena, "Helena Rocha", TipoPerfil.Diretoria),
        Usuario(Davi, "Davi Duarte", TipoPerfil.Diretoria, ativo: false),
    ];

    private static readonly IReadOnlyList<ResponsavelDetalhe> TresResponsaveis =
    [
        new(Beatriz, "Beatriz Lins", true, "Redigir a minuta com as condições discutidas na audiência.", null),
        new(Otavio, "Otávio Brandão", true, null, null),
        new(Ricardo, "Ricardo Lemos", true, null, null),
    ];

    private static AtividadeDetalhe Atividade(
        AcoesDaAtividade? acoes = null, Guid? revisorId = null, string? revisorNome = "Marina Couto",
        IReadOnlyList<ResponsavelDetalhe>? responsaveis = null, StatusAtividade status = StatusAtividade.EmAndamento,
        DateOnly? entrega = null, bool semEntrega = false, uint versao = 7) => new(
        Id, "Minuta de acordo trabalhista", "Redigir a minuta.", semEntrega ? null : entrega ?? new DateOnly(2026, 10, 9), status, false,
        null, null, null, null, null, null, null, TipoAutor.Usuario, "Marina Couto",
        revisorNome is null ? null : revisorId ?? Marina, revisorNome,
        responsaveis ?? TresResponsaveis, [], acoes ?? Completa, versao, 2);

    private static AtividadeDetalhe Criada(uint versao = 7, bool semEntrega = false) =>
        Atividade(Completa, revisorNome: null, responsaveis: [], status: StatusAtividade.Criada, semEntrega: semEntrega, versao: versao);

    // O que a tela recebeu pelos callbacks, na ordem.
    private readonly List<string> _avisos = [];
    private readonly List<bool> _edicao = [];
    private readonly List<AtividadeDetalhe> _relidas = [];
    private readonly List<string> _gravacoes = [];

    /// <summary>A atividade que a releitura devolve e a lista de usuários.</summary>
    private void Combinar(AtividadeDetalhe relida, IReadOnlyList<UsuarioResumo>? usuarios = null)
    {
        Despachante
            .Responde<ObterAtividade, Resultado<AtividadeDetalhe>>(Resultado<AtividadeDetalhe>.Ok(relida))
            .Responde<ListarUsuarios, Resultado<IReadOnlyList<UsuarioResumo>>>(Resultado<IReadOnlyList<UsuarioResumo>>.Ok(usuarios ?? Usuarios))
            .Responde<DefinirResponsaveisDaAtividade, Resultado>(Resultado.Ok())
            .Responde<TrocarRevisorDaAtividade, Resultado>(Resultado.Ok());
    }

    private IRenderedComponent<ResponsaveisDaAtividade> Quadro(
        AtividadeDetalhe atividade, AtividadeDetalhe? relida = null, bool abrirAoMostrar = false, bool bloqueado = false)
    {
        Combinar(relida ?? atividade);
        return Desenhar<ResponsaveisDaAtividade>(p => p
            .Add(q => q.Atividade, atividade)
            .Add(q => q.AbrirAoMostrar, abrirAoMostrar)
            .Add(q => q.Bloqueado, bloqueado)
            .Add(q => q.AoMudarEdicao, (bool aberta) => _edicao.Add(aberta))
            .Add(q => q.AoLimparAvisos, () => _avisos.Add("limpar"))
            .Add(q => q.AoReler, (AtividadeDetalhe a) => _relidas.Add(a))
            .Add(q => q.AoNaoPermitirMais, () => _avisos.Add("não permite"))
            .Add(q => q.AoGravar, (string texto) => _gravacoes.Add(texto))
            .Add(q => q.OnAcessoEncerrado, () => _avisos.Add("acesso"))
            .Add(q => q.OnAtividadeNaoEncontrada, () => _avisos.Add("sumiu")));
    }

    private static IRenderedComponent<ResponsaveisDaAtividade> Abrir(IRenderedComponent<ResponsaveisDaAtividade> quadro)
    {
        quadro.Find(BotoesDeAbrir).Click();
        quadro.WaitForAssertion(() => quadro.FindAll("#formulario-de-responsaveis").Should().ContainSingle());
        return quadro;
    }

    private static IElement Opcao(IRenderedComponent<ResponsaveisDaAtividade> quadro, string nome) =>
        quadro.FindAll("label.aj-opcao").Single(l => l.TextContent.StartsWith(nome));

    private static void Marcar(IRenderedComponent<ResponsaveisDaAtividade> quadro, string nome, bool marcado) =>
        Opcao(quadro, nome).QuerySelector("input")!.Change(marcado);

    private static IElement Revisor(IRenderedComponent<ResponsaveisDaAtividade> quadro) => quadro.Find("select.aj-campo");

    private static string? RevisorMostrado(IRenderedComponent<ResponsaveisDaAtividade> quadro) =>
        Revisor(quadro).QuerySelector("option[selected]")?.TextContent;

    private static void Salvar(IRenderedComponent<ResponsaveisDaAtividade> quadro) => quadro.Find("form#formulario-de-responsaveis").Submit();

    // ---- Fechado ----

    [Fact]
    public void Com_definir_responsaveis_o_cabecalho_tem_alterar()
    {
        var quadro = Quadro(Atividade());

        quadro.Find(".aj-painel__cabecalho h2").TextContent.Should().Be("Responsáveis");
        quadro.Find("#alterar-responsaveis").TextContent.Should().Be("Alterar");
        quadro.Find("#alterar-responsaveis").ClassName.Should().Be("aj-botao aj-botao--secundario");
    }

    [Fact]
    public void So_com_trocar_revisor_o_cabecalho_tem_trocar_revisor()
    {
        var quadro = Quadro(Atividade(SoRevisor, status: StatusAtividade.Feita));

        quadro.Find("#alterar-responsaveis").TextContent.Should().Be("Trocar revisor");
    }

    [Fact]
    public void Sem_as_duas_acoes_o_quadro_nao_tem_botao()
    {
        var quadro = Quadro(Atividade(Nenhuma, status: StatusAtividade.Concluida));

        quadro.FindAll("button").Should().BeEmpty();
        quadro.FindAll("li.aj-responsavel").Should().HaveCount(3);
    }

    [Fact]
    public void Vazio_com_definir_responsaveis_mostra_escolher_e_nao_alterar()
    {
        var quadro = Quadro(Criada());

        quadro.Find(".aj-estado-lista strong").TextContent.Should().Be("Nenhum responsável.");
        quadro.Find(".aj-estado-lista #escolher-responsaveis").TextContent.Should().Be("Escolher responsáveis");
        quadro.FindAll("#alterar-responsaveis").Should().BeEmpty();
    }

    [Fact]
    public void Vazio_sem_definir_responsaveis_fica_como_antes()
    {
        var quadro = Quadro(Atividade(Nenhuma, responsaveis: [], status: StatusAtividade.Cancelada));

        quadro.Find(".aj-estado-lista strong").TextContent.Should().Be("Nenhum responsável.");
        quadro.FindAll("button").Should().BeEmpty();
    }

    [Fact]
    public void Pe_do_quadro_mostra_o_revisor()
    {
        Quadro(Atividade()).Find("p.aj-ajuda").InnerHtml.Should().Be("Revisor: <strong>Marina Couto</strong>");
        Quadro(Criada()).Find("p.aj-ajuda").InnerHtml.Should().Be("Revisor: <strong>—</strong>");
    }

    [Fact]
    public void Bloqueado_desabilita_o_botao_de_abrir()
    {
        Quadro(Atividade(), bloqueado: true).Find("#alterar-responsaveis").HasAttribute("disabled").Should().BeTrue();
        Quadro(Criada(), bloqueado: true).Find("#escolher-responsaveis").HasAttribute("disabled").Should().BeTrue();
    }

    // ---- Abrir ----

    [Fact]
    public void Abrir_rele_a_atividade_e_lista_os_usuarios()
    {
        var relida = Atividade(versao: 9);
        var quadro = Abrir(Quadro(Atividade(), relida));

        Despachante.Recebidas.Select(r => r.GetType()).Should().Equal(typeof(ObterAtividade), typeof(ListarUsuarios));
        _relidas.Should().Equal(relida);
        _edicao.Should().Equal(true);
    }

    [Fact]
    public void Aberto_o_formulario_e_o_proprio_quadro()
    {
        // Um form dentro do painel não herda o espaço entre os filhos do painel (os campos ficariam colados): o form é o
        // painel, com o título dentro dele, e a ajuda, os campos e os botões são filhos diretos.
        var quadro = Abrir(Quadro(Atividade()));

        var formulario = quadro.Find("#formulario-de-responsaveis");
        formulario.TagName.Should().Be("FORM");
        formulario.ClassList.Should().Contain(["aj-painel", "aj-painel--ficha", "aj-painel--responsaveis"]);
        formulario.GetAttribute("aria-labelledby").Should().Be("titulo-dos-responsaveis");
        quadro.Find("#titulo-dos-responsaveis").TextContent.Should().Be("Responsáveis");
        quadro.FindAll(".aj-painel--responsaveis").Should().ContainSingle();
        formulario.Children.Select(c => c.ClassName).Should().Contain(["aj-painel__cabecalho", "aj-ajuda", "aj-conjunto", "aj-painel__acoes"]);
    }

    [Fact]
    public void Fechado_o_quadro_e_uma_secao_com_o_titulo()
    {
        var quadro = Quadro(Atividade());

        var secao = quadro.Find(".aj-painel--responsaveis");
        secao.TagName.Should().Be("SECTION");
        secao.GetAttribute("aria-labelledby").Should().Be("titulo-dos-responsaveis");
    }

    [Fact]
    public void Enquanto_carrega_mostra_carregando()
    {
        var usuarios = new TaskCompletionSource<Resultado<IReadOnlyList<UsuarioResumo>>>();
        var quadro = Quadro(Atividade());
        Despachante.RespondeDepois<ListarUsuarios, Resultado<IReadOnlyList<UsuarioResumo>>>(usuarios.Task);

        quadro.Find("#alterar-responsaveis").Click();

        quadro.Find("p.aj-subtitulo[role=status]").TextContent.Should().Be("Carregando…");
        usuarios.SetResult(Resultado<IReadOnlyList<UsuarioResumo>>.Ok(Usuarios));
        quadro.WaitForAssertion(() => quadro.FindAll("#formulario-de-responsaveis").Should().ContainSingle());
    }

    [Fact]
    public void Aberto_some_o_botao_e_a_linha_do_revisor()
    {
        var quadro = Abrir(Quadro(Atividade()));

        quadro.FindAll("#alterar-responsaveis").Should().BeEmpty();
        quadro.Markup.Should().NotContain("Revisor: <strong>");
        quadro.Find(".aj-painel__cabecalho h2").TextContent.Should().Be("Responsáveis");
    }

    [Fact]
    public void Opcoes_seguem_a_ordem_e_as_notas_da_tela_antiga()
    {
        var quadro = Abrir(Quadro(Atividade()));

        quadro.Find("p.aj-ajuda").TextContent.Should().Be(
            "Marque quem é responsável e escreva o direcionamento de cada um. Quem está desmarcado deixa de ser responsável.");
        quadro.Find("fieldset.aj-conjunto > legend.aj-so-leitor").TextContent.Should().Be("Responsáveis da atividade");
        // Ativos que não são de cliente, por nome; depois os responsáveis de hoje que não entraram, marcados.
        quadro.FindAll("label.aj-opcao").Select(l => l.TextContent).Should().Equal(
            "Beatriz Lins(Produção)", "Camila Prado(Produção)", "Helena Rocha(Diretoria)", "Marina Couto(Diretoria)",
            "Otávio Brandão(inativo)", "Ricardo Lemos(usuário indisponível)");
        quadro.FindAll("label.aj-opcao").Where(l => l.QuerySelector("input")!.HasAttribute("checked")).Select(l => l.TextContent)
            .Should().Equal("Beatriz Lins(Produção)", "Otávio Brandão(inativo)", "Ricardo Lemos(usuário indisponível)");
        quadro.FindAll("label.aj-rotulo--recuado").Should().HaveCount(3);
        quadro.Markup.Should().Contain("Direcionamento de Beatriz Lins").And.NotContain("Direcionamento de Camila Prado");
        quadro.FindAll("select.aj-campo option").Select(o => o.TextContent).Should().Equal("Selecione…", "Helena Rocha", "Marina Couto");
        quadro.Markup.Should().NotContain("Manter / deduzir");
    }

    [Fact]
    public void Campo_de_data_aparece_so_sem_data()
    {
        Abrir(Quadro(Criada(semEntrega: true))).FindAll("#formulario-de-responsaveis input[type=date].aj-campo").Should().ContainSingle();
        Abrir(Quadro(Criada())).FindAll("#formulario-de-responsaveis input[type=date]").Should().BeEmpty();
    }

    [Fact]
    public void Formulario_e_montado_da_releitura_e_nao_da_atividade_de_antes()
    {
        // A ficha carregou antes de a Camila entrar; a releitura já a traz.
        var relida = Atividade(responsaveis: [.. TresResponsaveis, new(Camila, "Camila Prado", true, "Conferir os cálculos.", null)]);
        var quadro = Abrir(Quadro(Atividade(), relida));

        Opcao(quadro, "Camila Prado").QuerySelector("input")!.HasAttribute("checked").Should().BeTrue();
    }

    [Fact]
    public void Relida_sem_a_acao_nao_abre_e_avisa()
    {
        var quadro = Quadro(Atividade(), Atividade(Nenhuma, status: StatusAtividade.Concluida));

        quadro.Find("#alterar-responsaveis").Click();

        quadro.WaitForAssertion(() => _avisos.Should().Equal("limpar", "não permite"));
        quadro.FindAll("#formulario-de-responsaveis").Should().BeEmpty();
        _edicao.Should().Equal(true, false);
        Despachante.Recebidas.OfType<ListarUsuarios>().Should().BeEmpty();
    }

    [Fact]
    public void Relida_que_so_troca_o_revisor_nao_abre_a_edicao_completa()
    {
        var quadro = Quadro(Atividade(), Atividade(SoRevisor, status: StatusAtividade.Suspensa));

        quadro.Find("#alterar-responsaveis").Click();

        quadro.WaitForAssertion(() => _avisos.Should().Contain("não permite"));
        quadro.FindAll("#formulario-de-responsaveis").Should().BeEmpty();
    }

    [Fact]
    public void Falha_ao_listar_usuarios_mostra_tentar_de_novo_e_cancelar()
    {
        var chamadas = 0;
        var quadro = Quadro(Atividade());
        Despachante.Responde<ListarUsuarios, Resultado<IReadOnlyList<UsuarioResumo>>>(_ => ++chamadas == 1
            ? Resultado<IReadOnlyList<UsuarioResumo>>.Falha(TipoErro.Validacao, "Não foi possível consultar os usuários.")
            : Resultado<IReadOnlyList<UsuarioResumo>>.Ok(Usuarios));

        quadro.Find("#alterar-responsaveis").Click();

        quadro.WaitForAssertion(() => quadro.Markup.Should().Contain("Não foi possível consultar os usuários."));
        quadro.FindAll("button").Select(b => b.TextContent).Should().Equal("Tentar de novo", "Cancelar");
        quadro.FindAll("button").Single(b => b.TextContent == "Tentar de novo").Click();
        quadro.WaitForAssertion(() => quadro.FindAll("#formulario-de-responsaveis").Should().ContainSingle());
        Despachante.Recebidas.OfType<ObterAtividade>().Should().HaveCount(2);
    }

    [Fact]
    public void Cancelar_depois_da_falha_fecha()
    {
        var quadro = Quadro(Atividade());
        Despachante.Responde<ListarUsuarios, Resultado<IReadOnlyList<UsuarioResumo>>>(
            Resultado<IReadOnlyList<UsuarioResumo>>.Falha(TipoErro.Validacao, "Não foi possível consultar os usuários."));
        quadro.Find("#alterar-responsaveis").Click();

        quadro.WaitForAssertion(() => quadro.FindAll("button").Single(b => b.TextContent == "Cancelar").Click());

        quadro.FindAll("#alterar-responsaveis").Should().ContainSingle();
        _edicao.Should().Equal(true, false);
    }

    [Fact]
    public void Acesso_negado_na_releitura_chama_o_encerramento()
    {
        var quadro = Quadro(Atividade());
        Despachante.Responde<ObterAtividade, Resultado<AtividadeDetalhe>>(Resultado<AtividadeDetalhe>.Falha(TipoErro.AcessoNegado, "Acesso negado."));

        quadro.Find("#alterar-responsaveis").Click();

        quadro.WaitForAssertion(() => _avisos.Should().Equal("limpar", "acesso"));
        _edicao.Should().Equal(true, false);
    }

    [Fact]
    public void Nao_encontrada_na_releitura_chama_a_atividade_sumida()
    {
        var quadro = Quadro(Atividade());
        Despachante.Responde<ObterAtividade, Resultado<AtividadeDetalhe>>(
            Resultado<AtividadeDetalhe>.Falha(TipoErro.NaoEncontrado, "Atividade não encontrada."));

        quadro.Find("#alterar-responsaveis").Click();

        quadro.WaitForAssertion(() => _avisos.Should().Equal("limpar", "sumiu"));
    }

    [Fact]
    public void Abrir_pelo_botao_limpa_os_avisos_e_foca_o_primeiro_controle()
    {
        Abrir(Quadro(Atividade()));

        _avisos.Should().Equal("limpar");
        UltimoSeletorFocado().Should().Be(PrimeiroControle);
    }

    [Fact]
    public void Abrir_ao_mostrar_abre_sem_limpar_os_avisos_e_sem_mover_o_foco()
    {
        var quadro = Quadro(Criada(), abrirAoMostrar: true);

        quadro.WaitForAssertion(() => quadro.FindAll("#formulario-de-responsaveis").Should().ContainSingle());
        _avisos.Should().BeEmpty();
        SeletoresFocados.Should().BeEmpty();
    }

    [Fact]
    public void Cancelar_fecha_e_devolve_o_foco_ao_botao()
    {
        var quadro = Abrir(Quadro(Atividade()));

        quadro.FindAll("button").Single(b => b.TextContent == "Cancelar").Click();

        quadro.FindAll("#formulario-de-responsaveis").Should().BeEmpty();
        _edicao.Should().Equal(true, false);
        UltimoSeletorFocado().Should().Be(BotoesDeAbrir);
        Despachante.Recebidas.OfType<DefinirResponsaveisDaAtividade>().Should().BeEmpty();
    }

    // ---- Revisor ----

    [Fact]
    public void Revisor_comeca_no_atual_quando_ele_e_opcao()
    {
        RevisorMostrado(Abrir(Quadro(Atividade()))).Should().Be("Marina Couto");
    }

    [Fact]
    public void Revisor_comeca_em_selecione_sem_revisor_ou_com_revisor_que_nao_e_opcao()
    {
        RevisorMostrado(Abrir(Quadro(Criada()))).Should().Be("Selecione…");
        RevisorMostrado(Abrir(Quadro(Atividade(revisorId: Davi, revisorNome: "Davi Duarte")))).Should().Be("Selecione…");
    }

    [Fact]
    public void Um_diretor_marcado_trava_o_seletor_com_a_ajuda()
    {
        var quadro = Abrir(Quadro(Atividade()));

        Marcar(quadro, "Helena Rocha", true);

        Revisor(quadro).HasAttribute("disabled").Should().BeTrue();
        RevisorMostrado(quadro).Should().Be("Helena Rocha");
        Revisor(quadro).GetAttribute("aria-describedby").Should().Be("ajuda-do-revisor");
        quadro.Find("#ajuda-do-revisor").TextContent.Should().Be("O revisor é o único responsável da Diretoria.");
    }

    [Fact]
    public void Dois_diretores_marcados_deixam_o_seletor_livre()
    {
        var quadro = Abrir(Quadro(Atividade()));

        Marcar(quadro, "Helena Rocha", true);
        Marcar(quadro, "Marina Couto", true);

        Revisor(quadro).HasAttribute("disabled").Should().BeFalse();
        quadro.FindAll("#ajuda-do-revisor").Should().BeEmpty();
    }

    [Fact]
    public void Destravar_volta_a_ultima_escolha_livre()
    {
        // Revisor atual: Helena. Escolhe Marina livre, trava marcando Helena, desmarca: volta Marina.
        var quadro = Abrir(Quadro(Atividade(revisorId: Helena, revisorNome: "Helena Rocha")));
        Revisor(quadro).Change(Marina.ToString());

        Marcar(quadro, "Helena Rocha", true);
        RevisorMostrado(quadro).Should().Be("Helena Rocha");
        Marcar(quadro, "Helena Rocha", false);

        RevisorMostrado(quadro).Should().Be("Marina Couto");
    }

    [Fact]
    public void Destravar_sem_escolha_livre_volta_ao_atual()
    {
        var quadro = Abrir(Quadro(Atividade(revisorId: Helena, revisorNome: "Helena Rocha")));

        Marcar(quadro, "Marina Couto", true);
        RevisorMostrado(quadro).Should().Be("Marina Couto");
        Marcar(quadro, "Marina Couto", false);

        RevisorMostrado(quadro).Should().Be("Helena Rocha");
    }

    [Fact]
    public void Destravar_sem_escolha_livre_e_sem_atual_valido_volta_a_selecione()
    {
        var quadro = Abrir(Quadro(Atividade(revisorId: Davi, revisorNome: "Davi Duarte")));

        Marcar(quadro, "Marina Couto", true);
        Marcar(quadro, "Marina Couto", false);

        RevisorMostrado(quadro).Should().Be("Selecione…");
    }

    // ---- Validações da Web ----

    [Fact]
    public void Ninguem_marcado_fora_de_criada_mostra_a_mensagem_no_conjunto()
    {
        var quadro = Abrir(Quadro(Atividade()));
        Marcar(quadro, "Beatriz Lins", false);
        Marcar(quadro, "Otávio Brandão", false);
        Marcar(quadro, "Ricardo Lemos", false);

        Salvar(quadro);

        quadro.Find("fieldset.aj-conjunto").GetAttribute("aria-invalid").Should().Be("true");
        quadro.Find("fieldset.aj-conjunto").GetAttribute("aria-describedby").Should().Be("erro-dos-responsaveis");
        quadro.Find("#erro-dos-responsaveis").TextContent.Should().Be("A atividade precisa de ao menos um responsável.");
        Despachante.Recebidas.OfType<DefinirResponsaveisDaAtividade>().Should().BeEmpty();
    }

    [Fact]
    public void Sem_data_com_alguem_marcado_pede_a_data()
    {
        var quadro = Abrir(Quadro(Criada(semEntrega: true)));
        Marcar(quadro, "Beatriz Lins", true);
        Revisor(quadro).Change(Marina.ToString());

        Salvar(quadro);

        quadro.Find("#erro-da-data").TextContent.Should().Be("Informe a data de entrega.");
        quadro.Find("input[type=date]").GetAttribute("aria-describedby").Should().Be("erro-da-data");
        Despachante.Recebidas.OfType<DefinirResponsaveisDaAtividade>().Should().BeEmpty();
    }

    [Fact]
    public void Revisor_livre_vazio_com_alguem_marcado_pede_o_revisor()
    {
        var quadro = Abrir(Quadro(Criada()));
        Marcar(quadro, "Beatriz Lins", true);

        Salvar(quadro);

        quadro.Find("#erro-do-revisor").TextContent.Should().Be("Escolha o revisor.");
        Despachante.Recebidas.OfType<DefinirResponsaveisDaAtividade>().Should().BeEmpty();
    }

    // ---- Salvar ----

    private const string MensagemDeConflito = "A atividade foi alterada por outra pessoa. Recarregue e tente novamente.";

    private static void Direcionar(IRenderedComponent<ResponsaveisDaAtividade> quadro, string nome, string texto) =>
        quadro.FindAll("label.aj-rotulo--recuado").Single(l => l.TextContent.StartsWith($"Direcionamento de {nome}"))
            .QuerySelector("textarea")!.Change(texto);

    private static bool Marcado(IRenderedComponent<ResponsaveisDaAtividade> quadro, string nome) =>
        Opcao(quadro, nome).QuerySelector("input")!.HasAttribute("checked");

    private DefinirResponsaveisDaAtividade Enviada() => Despachante.Recebidas.OfType<DefinirResponsaveisDaAtividade>().Single();

    [Fact]
    public void Salvar_envia_os_marcados_aparados_o_revisor_a_versao_da_releitura_e_a_data()
    {
        // A ficha carregou a versão 7; a releitura ao abrir já está na 9 (uma parte concluída no meio-tempo).
        var quadro = Abrir(Quadro(Criada(versao: 7, semEntrega: true), Criada(versao: 9, semEntrega: true)));
        Marcar(quadro, "Beatriz Lins", true);
        Marcar(quadro, "Camila Prado", true);
        Direcionar(quadro, "Beatriz Lins", "  Redigir  ");
        Direcionar(quadro, "Camila Prado", "   ");
        quadro.Find("input[type=date]").Change("2026-11-03");
        Revisor(quadro).Change(Marina.ToString());

        Salvar(quadro);

        var enviada = Enviada();
        enviada.Id.Should().Be(Id);
        enviada.Responsaveis.Should().Equal(new ResponsavelEntrada(Beatriz, "Redigir"), new ResponsavelEntrada(Camila, null));
        enviada.RevisorId.Should().Be(Marina);
        enviada.VersaoEsperada.Should().Be(9u);
        enviada.DataEntrega.Should().Be(new DateOnly(2026, 11, 3));
    }

    [Fact]
    public void Sem_campo_de_data_a_data_vai_nula()
    {
        var quadro = Abrir(Quadro(Atividade()));

        Salvar(quadro);

        Enviada().DataEntrega.Should().BeNull();
        Enviada().Responsaveis.Select(r => r.UsuarioId).Should().Equal(Beatriz, Otavio, Ricardo);
    }

    [Fact]
    public void Ninguem_marcado_em_criada_com_selecione_envia_revisor_nulo()
    {
        var quadro = Abrir(Quadro(Criada()));

        Salvar(quadro);

        Enviada().Responsaveis.Should().BeEmpty();
        Enviada().RevisorId.Should().BeNull();
    }

    [Fact]
    public void Revisor_travado_vai_como_revisor()
    {
        var quadro = Abrir(Quadro(Atividade()));
        Marcar(quadro, "Helena Rocha", true);

        Salvar(quadro);

        Enviada().RevisorId.Should().Be(Helena);
    }

    [Fact]
    public void Sucesso_fecha_e_chama_ao_gravar()
    {
        var quadro = Abrir(Quadro(Atividade()));

        Salvar(quadro);

        quadro.WaitForAssertion(() => _gravacoes.Should().Equal("Responsáveis salvos."));
        _edicao.Should().Equal(true, false);
        quadro.FindAll("#formulario-de-responsaveis").Should().BeEmpty();
        // O foco vai ao aviso de sucesso da ficha, não ao botão.
        SeletoresFocados.Should().NotContain(BotoesDeAbrir);
    }

    [Fact]
    public void Clique_duplo_em_salvar_envia_uma_vez()
    {
        var resposta = new TaskCompletionSource<Resultado>();
        var quadro = Abrir(Quadro(Atividade()));
        Despachante.RespondeDepois<DefinirResponsaveisDaAtividade, Resultado>(resposta.Task);

        Salvar(quadro);
        Salvar(quadro);

        Despachante.Recebidas.OfType<DefinirResponsaveisDaAtividade>().Should().ContainSingle();
        quadro.FindAll("#formulario-de-responsaveis input, #formulario-de-responsaveis select, #formulario-de-responsaveis textarea, #formulario-de-responsaveis button")
            .Should().OnlyContain(c => c.HasAttribute("disabled"));
        resposta.SetResult(Resultado.Ok());
        quadro.WaitForAssertion(() => _gravacoes.Should().ContainSingle());
    }

    [Fact]
    public void Validacao_do_servidor_mostra_o_aviso_no_quadro_com_foco_e_mantem_a_marcacao()
    {
        var quadro = Abrir(Quadro(Atividade()));
        Despachante.Responde<DefinirResponsaveisDaAtividade, Resultado>(
            Resultado.Falha(TipoErro.Validacao, "O revisor precisa ser um usuário ativo da Diretoria."));
        Marcar(quadro, "Camila Prado", true);

        Salvar(quadro);

        var aviso = quadro.Find("#formulario-de-responsaveis.aj-painel--responsaveis [role=alert]");
        aviso.TextContent.Should().Be("O revisor precisa ser um usuário ativo da Diretoria.");
        UltimoFocoPedido().Arguments[0].ShouldBeElementReferenceTo(aviso);
        Marcado(quadro, "Camila Prado").Should().BeTrue();
        _edicao.Should().Equal(true);
        _gravacoes.Should().BeEmpty();
    }

    [Fact]
    public void Segunda_recusa_com_a_mesma_mensagem_revela_de_novo()
    {
        var quadro = Abrir(Quadro(Atividade()));
        Despachante.Responde<DefinirResponsaveisDaAtividade, Resultado>(
            Resultado.Falha(TipoErro.Validacao, "O revisor precisa ser um usuário ativo da Diretoria."));

        Salvar(quadro);
        var antes = FocosDeElementoPedidos;
        Salvar(quadro);

        FocosDeElementoPedidos.Should().Be(antes + 1);
    }

    [Fact]
    public void Conflito_mostra_recarregar_que_rele_descarta_a_marcacao_e_remonta()
    {
        var gravacoes = 0;
        var quadro = Abrir(Quadro(Atividade(), Atividade(versao: 9)));
        // Enquanto a edição estava aberta, outra pessoa pôs a Camila: a releitura do "Recarregar" já a traz.
        Despachante
            .Responde<ObterAtividade, Resultado<AtividadeDetalhe>>(Resultado<AtividadeDetalhe>.Ok(
                Atividade(versao: 11, responsaveis: [.. TresResponsaveis, new(Camila, "Camila Prado", true, null, null)])))
            .Responde<DefinirResponsaveisDaAtividade, Resultado>(_ => ++gravacoes == 1
                ? Resultado.Falha(TipoErro.Conflito, MensagemDeConflito)
                : Resultado.Ok());
        Marcar(quadro, "Beatriz Lins", false);

        Salvar(quadro);

        var aviso = quadro.Find("#formulario-de-responsaveis .aj-aviso--erro");
        aviso.TextContent.Should().Contain(MensagemDeConflito);
        var focosAntes = SeletoresFocados.Count;
        aviso.QuerySelectorAll("button").Single(b => b.TextContent == "Recarregar").Click();

        quadro.WaitForAssertion(() => Despachante.Recebidas.OfType<ObterAtividade>().Should().HaveCount(2));
        Despachante.Recebidas.OfType<ListarUsuarios>().Should().HaveCount(2);
        quadro.FindAll("#formulario-de-responsaveis .aj-aviso").Should().BeEmpty();
        Marcado(quadro, "Beatriz Lins").Should().BeTrue();
        Marcado(quadro, "Camila Prado").Should().BeTrue();
        SeletoresFocados.Should().HaveCount(focosAntes + 1);
        UltimoSeletorFocado().Should().Be(PrimeiroControle);
        _relidas.Should().HaveCount(2);

        Salvar(quadro);

        Despachante.Recebidas.OfType<DefinirResponsaveisDaAtividade>().Last().VersaoEsperada.Should().Be(11u);
    }

    [Fact]
    public void Acesso_negado_ao_salvar_chama_o_encerramento()
    {
        var quadro = Abrir(Quadro(Atividade()));
        Despachante.Responde<DefinirResponsaveisDaAtividade, Resultado>(Resultado.Falha(TipoErro.AcessoNegado, "Acesso negado."));

        Salvar(quadro);

        quadro.WaitForAssertion(() => _avisos.Should().EndWith("acesso"));
        _edicao.Should().Equal(true, false);
        _gravacoes.Should().BeEmpty();
    }

    [Fact]
    public void Nao_encontrada_ao_salvar_fecha_e_chama_a_atividade_sumida()
    {
        var quadro = Abrir(Quadro(Atividade()));
        Despachante.Responde<DefinirResponsaveisDaAtividade, Resultado>(
            Resultado.Falha(TipoErro.NaoEncontrado, "Atividade não encontrada."));

        Salvar(quadro);

        quadro.WaitForAssertion(() => _avisos.Should().EndWith("sumiu"));
        _edicao.Should().Equal(true, false);
        quadro.FindAll("#formulario-de-responsaveis").Should().BeEmpty();
    }

    // ---- Só o revisor ----

    [Theory]
    [InlineData(StatusAtividade.Feita, "Os responsáveis não mudam enquanto a atividade aguarda revisão. Aqui só se troca o revisor.")]
    [InlineData(StatusAtividade.Corrigida, "Os responsáveis não mudam enquanto a atividade aguarda revisão. Aqui só se troca o revisor.")]
    [InlineData(StatusAtividade.Suspensa, "Os responsáveis não mudam enquanto a atividade está suspensa. Aqui só se troca o revisor.")]
    public void So_revisor_mostra_a_ajuda_da_situacao(StatusAtividade status, string ajuda)
    {
        var quadro = Abrir(Quadro(Atividade(SoRevisor, status: status)));

        quadro.Find("#formulario-de-responsaveis p.aj-ajuda").TextContent.Should().Be(ajuda);
    }

    [Fact]
    public void So_revisor_lista_os_responsaveis_sem_caixas()
    {
        var quadro = Abrir(Quadro(Atividade(SoRevisor, status: StatusAtividade.Feita)));

        quadro.FindAll("#formulario-de-responsaveis li.aj-responsavel").Should().HaveCount(3);
        quadro.FindAll("input[type=checkbox], textarea, input[type=date]").Should().BeEmpty();
        RevisorMostrado(quadro).Should().Be("Marina Couto");
        quadro.FindAll("#formulario-de-responsaveis button").Select(b => b.TextContent).Should().Equal("Cancelar", "Trocar revisor");
        UltimoSeletorFocado().Should().Be(PrimeiroControle);
    }

    [Fact]
    public void So_revisor_envia_trocar_revisor_com_a_versao_da_releitura()
    {
        var quadro = Abrir(Quadro(
            Atividade(SoRevisor, status: StatusAtividade.Feita, versao: 7), Atividade(SoRevisor, status: StatusAtividade.Feita, versao: 9)));
        Revisor(quadro).Change(Helena.ToString());

        Salvar(quadro);

        Despachante.Recebidas.OfType<TrocarRevisorDaAtividade>().Single().Should().Be(new TrocarRevisorDaAtividade(Id, Helena, 9));
        Despachante.Recebidas.OfType<DefinirResponsaveisDaAtividade>().Should().BeEmpty();
        quadro.WaitForAssertion(() => _gravacoes.Should().Equal("Revisor alterado."));
        _edicao.Should().Equal(true, false);
    }

    [Fact]
    public void So_revisor_com_selecione_pede_o_novo_revisor()
    {
        var quadro = Abrir(Quadro(Atividade(SoRevisor, status: StatusAtividade.Feita, revisorId: Davi, revisorNome: "Davi Duarte")));
        RevisorMostrado(quadro).Should().Be("Selecione…");

        Salvar(quadro);

        quadro.Find("#erro-do-revisor").TextContent.Should().Be("Escolha o novo revisor.");
        Revisor(quadro).GetAttribute("aria-describedby").Should().Be("erro-do-revisor");
        Despachante.Recebidas.OfType<TrocarRevisorDaAtividade>().Should().BeEmpty();
    }

    [Fact]
    public void Recusa_da_troca_aparece_no_quadro()
    {
        var quadro = Abrir(Quadro(Atividade(SoRevisor, status: StatusAtividade.Feita)));
        Despachante.Responde<TrocarRevisorDaAtividade, Resultado>(Resultado.Falha(TipoErro.Conflito, MensagemDeConflito));
        Revisor(quadro).Change(Helena.ToString());

        Salvar(quadro);

        quadro.Find("#formulario-de-responsaveis .aj-aviso--erro").TextContent.Should().Contain(MensagemDeConflito);
        _gravacoes.Should().BeEmpty();
    }

    [Fact]
    public void Sem_troca_possivel_mostra_a_explicacao_e_so_fechar()
    {
        IReadOnlyList<ResponsavelDetalhe> soAMarina = [new(Marina, "Marina Couto", true, null, null)];
        var quadro = Abrir(Quadro(Atividade(SoRevisor, status: StatusAtividade.Feita, responsaveis: soAMarina)));

        quadro.FindAll("select").Should().BeEmpty();
        quadro.FindAll("button[type=submit]").Should().BeEmpty();
        quadro.Markup.Should().Contain("O revisor é o único responsável da Diretoria e não pode ser outro.");
        quadro.FindAll("#formulario-de-responsaveis button").Select(b => b.TextContent).Should().Equal("Fechar");
        UltimoSeletorFocado().Should().Be(PrimeiroControle);

        quadro.FindAll("button").Single(b => b.TextContent == "Fechar").Click();

        quadro.FindAll("#formulario-de-responsaveis").Should().BeEmpty();
        UltimoSeletorFocado().Should().Be(BotoesDeAbrir);
        _edicao.Should().Equal(true, false);
    }

    [Fact]
    public void Enviar_limpa_os_avisos()
    {
        var quadro = Abrir(Quadro(Atividade()));
        _avisos.Clear();

        Salvar(quadro);

        _avisos.Should().Equal("limpar");
    }
}
