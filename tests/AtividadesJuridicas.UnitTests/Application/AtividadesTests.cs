using AtividadesJuridicas.Application.Atividades;
using AtividadesJuridicas.Application.Auditoria;
using AtividadesJuridicas.Application.Comum;
using AtividadesJuridicas.Domain.Atividades;
using AtividadesJuridicas.Domain.Auditoria;
using AtividadesJuridicas.Domain.Cadastros;
using AtividadesJuridicas.Domain.Identidade;
using AtividadesJuridicas.Domain.Solicitacoes;

namespace AtividadesJuridicas.UnitTests.Application;

public class AtividadesTests
{
    private const string NaoEncontrada = "Atividade não encontrada.";
    private static readonly DateOnly Entrega = new(2026, 10, 20);

    private readonly Cenario _c = new();
    private readonly Usuario _davi, _pedro, _paula, _ester;
    private readonly ClientePessoaFisica _maria, _jose;
    private readonly AreaAtuacao _trabalhista = AreaAtuacao.Criar("Trabalhista");
    private readonly AreaAtuacao _civel = AreaAtuacao.Criar("Cível");
    private readonly Processo _processo;

    public AtividadesTests()
    {
        _davi = _c.NovoUsuario("Davi Diretor", "davi@x.com", _c.PerfilDiretor);
        _pedro = _c.NovoUsuario("Pedro", "pedro@x.com", _c.PerfilProducao);
        _paula = _c.NovoUsuario("Paula", "paula@x.com", _c.PerfilProducao);
        _ester = _c.NovoUsuario("Ester", "ester@x.com", _c.PerfilProducao);
        _maria = ClientePessoaFisica.Criar(new DadosDoCliente("Maria Silva", null, null, Endereco.Vazio, null), Cpf.Criar("529.982.247-25"), null, null);
        _jose = ClientePessoaFisica.Criar(new DadosDoCliente("José Souza", null, null, Endereco.Vazio, null), Cpf.Criar("111.444.777-35"), null, null);
        _c.Clientes.Itens.AddRange([_maria, _jose]);
        _c.Areas.Itens.AddRange([_trabalhista, _civel]);
        _processo = Processo.Criar(
            new DadosDoProcesso(null, "Reclamação trabalhista", _trabalhista.Id, null, null, null, null, null, null),
            [new ClienteDoProcesso(_maria.Id, PoloProcessual.Ativo)]);
        _c.Processos.Itens.Add(_processo);
    }

    private Usuario Diana => _c.Diretor;

    private Task<Resultado<Guid>> Salvar(Usuario? ator, Guid? id = null, string titulo = "Elaborar contestação",
        DateOnly? entrega = null, bool semEntrega = false, Guid? cliente = null, Guid? processo = null, Guid? area = null,
        int complexidade = 1, bool urgente = false) =>
        new SalvarAtividadeManipulador(_c.Como(ator), _c.Atividades, _c.Clientes, _c.Processos, _c.Areas, _c.Relogio, _c.Unidade, _c.Documentos)
            .ManipularAsync(new SalvarAtividade(
                id, titulo, "Prazo de 15 dias.", semEntrega ? null : entrega ?? Entrega, cliente, processo, area, complexidade, urgente), default);

    private Task<Resultado> Definir(Usuario? ator, Guid id, Guid? revisor, params (Usuario Usuario, string? Direcionamento)[] responsaveis) =>
        new DefinirResponsaveisDaAtividadeManipulador(_c.Como(ator), _c.Atividades, _c.Usuarios, _c.Perfis, _c.Relogio, _c.Unidade, _c.Auditoria)
            .ManipularAsync(new DefinirResponsaveisDaAtividade(
                id, [.. responsaveis.Select(r => new ResponsavelEntrada(r.Usuario.Id, r.Direcionamento))], revisor), default);

    private Task<Resultado> DefinirComData(
        Usuario? ator, Guid id, Guid? revisor, DateOnly entrega, uint? versao, params (Usuario Usuario, string? Direcionamento)[] responsaveis) =>
        new DefinirResponsaveisDaAtividadeManipulador(_c.Como(ator), _c.Atividades, _c.Usuarios, _c.Perfis, _c.Relogio, _c.Unidade, _c.Auditoria)
            .ManipularAsync(new DefinirResponsaveisDaAtividade(
                id, [.. responsaveis.Select(r => new ResponsavelEntrada(r.Usuario.Id, r.Direcionamento))], revisor, versao, entrega), default);

    private Task<Resultado> Concluir(Usuario? ator, Guid id) =>
        new ConcluirMinhaParteManipulador(_c.Como(ator), _c.Atividades, _c.Relogio, _c.Unidade, _c.Auditoria)
            .ManipularAsync(new ConcluirMinhaParte(id), default);

    private Task<Resultado> Aprovar(Usuario? ator, Guid id) =>
        new AprovarAtividadeManipulador(_c.Como(ator), _c.Atividades, _c.Relogio, _c.Unidade)
            .ManipularAsync(new AprovarAtividade(id), default);

    private Task<Resultado> Devolver(Usuario? ator, Guid id, string motivo, params Usuario[] responsaveis) =>
        new DevolverAtividadeManipulador(_c.Como(ator), _c.Atividades, _c.Relogio, _c.Unidade)
            .ManipularAsync(new DevolverAtividade(id, motivo, [.. responsaveis.Select(u => u.Id)]), default);

    private Task<Resultado> Reabrir(Usuario? ator, Guid id, string motivo, params Usuario[] responsaveis) =>
        new ReabrirAtividadeManipulador(_c.Como(ator), _c.Atividades, _c.Relogio, _c.Unidade)
            .ManipularAsync(new ReabrirAtividade(id, motivo, [.. responsaveis.Select(u => u.Id)]), default);

    private Task<Resultado> Suspender(Usuario? ator, Guid id, string motivo = "Cliente pediu para aguardar") =>
        new SuspenderAtividadeManipulador(_c.Como(ator), _c.Atividades, _c.Relogio, _c.Unidade)
            .ManipularAsync(new SuspenderAtividade(id, motivo), default);

    private Task<Resultado> Retomar(Usuario? ator, Guid id, DateOnly? entrega, string? motivo = null, uint? versao = null) =>
        new RetomarAtividadeManipulador(_c.Como(ator), _c.Atividades, _c.Relogio, _c.Unidade)
            .ManipularAsync(new RetomarAtividade(id, entrega, motivo, versao), default);

    private Task<Resultado> Cancelar(Usuario? ator, Guid id, string motivo = "O cliente desistiu") =>
        new CancelarAtividadeManipulador(_c.Como(ator), _c.Atividades, _c.Relogio, _c.Unidade)
            .ManipularAsync(new CancelarAtividade(id, motivo), default);

    private Task<Resultado> Reativar(
        Usuario? ator, Guid id, DateOnly? entrega, string motivo = "O cliente voltou atrás", uint? versao = null) =>
        new ReativarAtividadeManipulador(_c.Como(ator), _c.Atividades, _c.Relogio, _c.Unidade)
            .ManipularAsync(new ReativarAtividade(id, entrega, motivo, versao), default);

    private Task<Resultado> TrocarRevisor(Usuario? ator, Guid id, Usuario revisor) =>
        new TrocarRevisorDaAtividadeManipulador(_c.Como(ator), _c.Atividades, _c.Usuarios, _c.Perfis, _c.Unidade)
            .ManipularAsync(new TrocarRevisorDaAtividade(id, revisor.Id), default);

    private Task<Resultado> Excluir(Usuario? ator, Guid id) =>
        new ExcluirAtividadeManipulador(_c.Como(ator), _c.Atividades, _c.Solicitacoes, _c.Unidade)
            .ManipularAsync(new ExcluirAtividade(id), default);

    private Task<Resultado<AtividadeDetalhe>> Obter(Usuario? ator, Guid id) =>
        new ObterAtividadeManipulador(_c.Como(ator), _c.Atividades, _c.Usuarios, _c.Clientes, _c.Processos, _c.Areas, _c.Calendario, _c.Auditoria)
            .ManipularAsync(new ObterAtividade(id), default);

    private Task<Resultado<PaginaDeAtividades>> Listar(Usuario? ator, ListarAtividades? consulta = null) =>
        new ListarAtividadesManipulador(_c.Como(ator), _c.Atividades, _c.Calendario)
            .ManipularAsync(consulta ?? new ListarAtividades(), default);

    private Atividade NoRepositorio(Guid id) => _c.Atividades.Itens.Single(a => a.Id == id);

    /// <summary>Uma atividade nascida da solicitação, do cliente dela, ainda fora dos repositórios (sem vincular).</summary>
    private Atividade NovaAtividadeDaSolicitacao(SolicitacaoDoCliente solicitacao) =>
        Atividade.Criar(
            new DadosDaAtividade("Preparar a certidão", "Prazo de 15 dias.", Entrega, 1),
            VinculoDaAtividade.Criar(solicitacao.ClienteId, null, null), TipoAutor.Usuario, Diana.Id,
            _c.Relogio.AgoraUtc, solicitacao.Id);

    /// <summary>
    /// Uma solicitação da Maria (cancelada pelo cliente, se pedido) já vinculada a uma atividade, direto nos
    /// repositórios, sem gravar.
    /// </summary>
    private (SolicitacaoDoCliente Solicitacao, Atividade Atividade) DaSolicitacao(bool canceladaPeloCliente = false)
    {
        var solicitacao = SolicitacaoDoCliente.Abrir(
            _maria.Id, Guid.CreateVersion7(), "Preciso de uma certidão atualizada.", UrgenciaDaSolicitacao.Media);
        if (canceladaPeloCliente) solicitacao.Cancelar(_c.Relogio.AgoraUtc);
        var atividade = NovaAtividadeDaSolicitacao(solicitacao);
        solicitacao.VincularAtividade(atividade, confirmouCancelada: canceladaPeloCliente);
        _c.Solicitacoes.Adicionar(solicitacao);
        _c.Atividades.Adicionar(atividade);
        return (solicitacao, atividade);
    }

    private async Task<Guid> CriadaAsync(string titulo = "Elaborar contestação", DateOnly? entrega = null)
    {
        var resultado = await Salvar(Diana, titulo: titulo, entrega: entrega);
        resultado.Sucesso.Should().BeTrue(resultado.Mensagem);
        return resultado.Valor;
    }

    /// <summary>Direcionada a Pedro e Paula, com Diana de revisora.</summary>
    private async Task<Guid> DirecionadaAsync(string titulo = "Elaborar contestação", DateOnly? entrega = null)
    {
        var id = await CriadaAsync(titulo, entrega);
        var definido = await Definir(Diana, id, Diana.Id, (_pedro, "Redigir"), (_paula, "Juntar documentos"));
        definido.Sucesso.Should().BeTrue(definido.Mensagem);
        return id;
    }

    private async Task<Guid> FeitaAsync()
    {
        var id = await DirecionadaAsync();
        (await Concluir(_pedro, id)).Sucesso.Should().BeTrue();
        (await Concluir(_paula, id)).Sucesso.Should().BeTrue();
        return id;
    }

    // ---- Salvar ----

    [Fact]
    public async Task Diretor_cria_atividade_avulsa_e_e_o_autor()
    {
        var resultado = await Salvar(Diana);

        resultado.Sucesso.Should().BeTrue(resultado.Mensagem);
        var atividade = NoRepositorio(resultado.Valor);
        atividade.Status.Should().Be(StatusAtividade.Criada);
        atividade.TipoAutor.Should().Be(TipoAutor.Usuario);
        atividade.AutorId.Should().Be(Diana.Id);
        atividade.ClienteId.Should().BeNull();
        atividade.Historico.Single().DataHora.Should().Be(_c.Relogio.AgoraUtc);
        _c.Unidade.Salvamentos.Should().Be(1);
    }

    [Fact]
    public async Task Com_processo_a_area_e_a_do_processo_e_o_cliente_tem_de_ser_dele()
    {
        var certo = await Salvar(Diana, cliente: _maria.Id, processo: _processo.Id, area: _civel.Id);
        var clienteDeFora = await Salvar(Diana, cliente: _jose.Id, processo: _processo.Id);
        var semCliente = await Salvar(Diana, processo: _processo.Id);

        certo.Sucesso.Should().BeTrue(certo.Mensagem);
        NoRepositorio(certo.Valor).AreaAtuacaoId.Should().Be(_trabalhista.Id);
        clienteDeFora.Erro.Should().Be(TipoErro.Validacao);
        clienteDeFora.Mensagem.Should().Be("O cliente da atividade deve ser um dos clientes do processo.");
        semCliente.Erro.Should().Be(TipoErro.Validacao);
        _c.Atividades.Itens.Should().ContainSingle();
    }

    [Fact]
    public async Task Cliente_processo_e_area_informados_tem_de_existir()
    {
        (await Salvar(Diana, cliente: Guid.CreateVersion7())).Mensagem.Should().Be("Cliente não encontrado.");
        (await Salvar(Diana, cliente: _maria.Id, processo: Guid.CreateVersion7())).Mensagem.Should().Be("Processo não encontrado.");
        (await Salvar(Diana, area: Guid.CreateVersion7())).Mensagem.Should().Be("Área de atuação não encontrada.");
        _c.Atividades.Itens.Should().BeEmpty();
    }

    [Fact]
    public async Task Cliente_e_area_inativos_nao_entram_em_vinculo_novo_mas_permanecem_no_que_ja_existia()
    {
        var id = (await Salvar(Diana, cliente: _maria.Id, area: _civel.Id)).Valor;
        _maria.Inativar();
        _civel.Inativar();

        var manter = await Salvar(Diana, id, titulo: "Título novo", cliente: _maria.Id, area: _civel.Id);
        var novaComInativo = await Salvar(Diana, cliente: _maria.Id);
        var novaComAreaInativa = await Salvar(Diana, area: _civel.Id);

        manter.Sucesso.Should().BeTrue(manter.Mensagem);
        NoRepositorio(id).Titulo.Should().Be("Título novo");
        novaComInativo.Mensagem.Should().Be("O cliente está inativo.");
        novaComAreaInativa.Mensagem.Should().Be("A área de atuação está inativa.");
    }

    [Fact]
    public async Task Editar_valida_e_nao_encontra_o_que_nao_existe()
    {
        var id = await DirecionadaAsync();

        (await Salvar(Diana, id, semEntrega: true)).Erro.Should().Be(TipoErro.Validacao);
        (await Salvar(Diana, id, titulo: "  ")).Erro.Should().Be(TipoErro.Validacao);
        (await Salvar(Diana, Guid.CreateVersion7())).Erro.Should().Be(TipoErro.NaoEncontrado);
        NoRepositorio(id).Titulo.Should().Be("Elaborar contestação");
    }

    // ---- Direcionar ----

    [Fact]
    public async Task Definir_responsaveis_grava_a_data_de_entrega_informada()
    {
        var id = (await Salvar(Diana, semEntrega: true)).Valor;
        var novaEntrega = new DateOnly(2026, 11, 3);

        var resultado = await DefinirComData(Diana, id, Diana.Id, novaEntrega, null, (_pedro, null));

        resultado.Sucesso.Should().BeTrue(resultado.Mensagem);
        NoRepositorio(id).Should().Match<Atividade>(a => a.DataEntrega == novaEntrega && a.Status == StatusAtividade.EmAndamento);
    }

    [Fact]
    public async Task Versao_diferente_recusa_antes_de_olhar_a_data()
    {
        var id = (await Salvar(Diana, semEntrega: true)).Valor;

        var resultado = await DefinirComData(Diana, id, Diana.Id, new DateOnly(2026, 11, 3), NoRepositorio(id).Versao + 1, (_pedro, null));

        resultado.Erro.Should().Be(TipoErro.Conflito);
        NoRepositorio(id).DataEntrega.Should().BeNull();
    }

    [Fact]
    public async Task Definir_responsaveis_direciona_e_anota_o_evento()
    {
        var id = await CriadaAsync();

        var resultado = await Definir(Diana, id, Diana.Id, (_pedro, "Redigir"), (_paula, null));

        resultado.Sucesso.Should().BeTrue(resultado.Mensagem);
        var atividade = NoRepositorio(id);
        atividade.Status.Should().Be(StatusAtividade.EmAndamento);
        atividade.RevisorId.Should().Be(Diana.Id);
        var evento = _c.Auditoria.Eventos.Should().ContainSingle().Subject;
        evento.Evento.Should().Be(EventosDeAtividade.ResponsaveisAlterados);
        evento.Entidade.Should().Be("Atividade");
        evento.EntidadeId.Should().Be(id);
        evento.Imediato.Should().BeFalse();
        evento.Dados.Should().BeEquivalentTo(new
        {
            adicionados = new[] { _pedro.Id, _paula.Id },
            removidos = Array.Empty<Guid>(),
            direcionamentoAlterado = Array.Empty<Guid>(),
        });
    }

    [Fact]
    public async Task Definir_os_mesmos_responsaveis_nao_anota_evento()
    {
        var id = await DirecionadaAsync();
        _c.Auditoria.Eventos.Clear();

        (await Definir(Diana, id, Diana.Id, (_pedro, "Redigir"), (_paula, "Juntar documentos"))).Sucesso.Should().BeTrue();

        _c.Auditoria.Eventos.Should().BeEmpty();
    }

    [Fact]
    public async Task Responsavel_de_diretoria_unico_vira_o_revisor_e_outro_e_recusado()
    {
        var id = await CriadaAsync();

        var outro = await Definir(Diana, id, Diana.Id, (_davi, null), (_pedro, null));
        var travado = await Definir(Diana, id, null, (_davi, null), (_pedro, null));

        outro.Erro.Should().Be(TipoErro.Validacao);
        outro.Mensagem.Should().Be(Atividade.RevisorTravado);
        travado.Sucesso.Should().BeTrue(travado.Mensagem);
        NoRepositorio(id).RevisorId.Should().Be(_davi.Id);
    }

    [Fact]
    public async Task Usuario_inexistente_ou_inativo_nao_entra_como_responsavel_nem_revisor()
    {
        var id = await CriadaAsync();
        _ester.Inativar();
        var fantasma = Usuario.Criar("Fantasma", Email.Criar("f@x.com"), "hash", _c.PerfilProducao);

        (await Definir(Diana, id, Diana.Id, (fantasma, null))).Mensagem.Should().Be("Usuário não encontrado.");
        (await Definir(Diana, id, Diana.Id, (_ester, null))).Mensagem.Should().Be("Usuário inativo não pode ser incluído como responsável.");
        (await Definir(Diana, id, _pedro.Id, (_paula, null))).Mensagem.Should().Be("O revisor deve ser um usuário ativo de Diretoria.");
        (await Definir(Diana, id, fantasma.Id, (_paula, null))).Mensagem.Should().Be("Usuário não encontrado.");
        NoRepositorio(id).Status.Should().Be(StatusAtividade.Criada);
    }

    [Fact]
    public async Task Trocar_revisor_respeita_a_regra_e_o_acesso()
    {
        var id = await FeitaAsync();

        (await TrocarRevisor(_pedro, id, _davi)).Erro.Should().Be(TipoErro.AcessoNegado);
        (await TrocarRevisor(Diana, id, _pedro)).Mensagem.Should().Be("O revisor deve ser um usuário ativo de Diretoria.");
        (await TrocarRevisor(Diana, id, _davi)).Sucesso.Should().BeTrue();
        NoRepositorio(id).RevisorId.Should().Be(_davi.Id);
    }

    // ---- Concluir, aprovar, devolver, reabrir ----

    [Fact]
    public async Task Responsaveis_concluem_revisor_aprova_e_o_percurso_fica_no_historico()
    {
        var id = await FeitaAsync();
        NoRepositorio(id).Status.Should().Be(StatusAtividade.Feita);

        (await Aprovar(Diana, id)).Sucesso.Should().BeTrue();

        var atividade = NoRepositorio(id);
        atividade.Status.Should().Be(StatusAtividade.Concluida);
        atividade.ConcluidaEm.Should().Be(_c.Relogio.AgoraUtc);
        atividade.Historico.Select(h => h.StatusNovo).Should().Equal(
            StatusAtividade.Criada, StatusAtividade.EmAndamento, StatusAtividade.Feita, StatusAtividade.Concluida);
    }

    [Fact]
    public async Task So_o_revisor_de_diretoria_aprova_e_devolve()
    {
        var id = await FeitaAsync();

        (await Aprovar(_pedro, id)).Erro.Should().Be(TipoErro.AcessoNegado);
        (await Devolver(_pedro, id, "motivo", _pedro)).Erro.Should().Be(TipoErro.AcessoNegado);
        var outroDiretor = await Aprovar(_davi, id);
        outroDiretor.Erro.Should().Be(TipoErro.Validacao);
        outroDiretor.Mensagem.Should().Be(Atividade.SoORevisor);
        NoRepositorio(id).Status.Should().Be(StatusAtividade.Feita);
    }

    [Fact]
    public async Task Devolver_e_reabrir_seguem_o_fluxo()
    {
        var id = await FeitaAsync();

        (await Devolver(Diana, id, "Faltou a procuração", _paula)).Sucesso.Should().BeTrue();
        NoRepositorio(id).Status.Should().Be(StatusAtividade.ParaCorrecao);
        (await Concluir(_pedro, id)).Mensagem.Should().Be("Sua parte já está concluída.");
        (await Concluir(_paula, id)).Sucesso.Should().BeTrue();
        NoRepositorio(id).Status.Should().Be(StatusAtividade.Corrigida);
        (await Aprovar(Diana, id)).Sucesso.Should().BeTrue();

        (await Reabrir(_pedro, id, "Ajuste", _pedro)).Erro.Should().Be(TipoErro.AcessoNegado);
        (await Reabrir(_davi, id, "  ", _pedro)).Mensagem.Should().Be("Informe o motivo.");
        (await Reabrir(_davi, id, "Cliente pediu ajuste", _pedro)).Sucesso.Should().BeTrue();
        var atividade = NoRepositorio(id);
        atividade.Status.Should().Be(StatusAtividade.Reaberta);
        atividade.Historico.Last().UsuarioId.Should().Be(_davi.Id);
        atividade.Historico.Last().Motivo.Should().Be("Cliente pediu ajuste");
    }

    // ---- Suspender, retomar, cancelar e reativar ----

    /// <summary>Leva uma atividade nova à situação pedida pelos casos de uso, com Pedro e Paula de responsáveis.</summary>
    private async Task<Guid> NaSituacaoAsync(StatusAtividade situacao)
    {
        if (situacao == StatusAtividade.Criada) return await CriadaAsync();

        if (situacao is StatusAtividade.EmAndamento or StatusAtividade.Suspensa or StatusAtividade.Cancelada)
        {
            var emAndamento = await DirecionadaAsync();
            if (situacao == StatusAtividade.Suspensa) (await Suspender(Diana, emAndamento)).Sucesso.Should().BeTrue();
            if (situacao == StatusAtividade.Cancelada) (await Cancelar(Diana, emAndamento)).Sucesso.Should().BeTrue();
            return emAndamento;
        }

        var id = await FeitaAsync();
        if (situacao is StatusAtividade.ParaCorrecao or StatusAtividade.Corrigida)
            (await Devolver(Diana, id, "Faltou a procuração", _paula)).Sucesso.Should().BeTrue();
        if (situacao == StatusAtividade.Corrigida) (await Concluir(_paula, id)).Sucesso.Should().BeTrue();
        if (situacao is StatusAtividade.Concluida or StatusAtividade.Reaberta)
            (await Aprovar(Diana, id)).Sucesso.Should().BeTrue();
        if (situacao == StatusAtividade.Reaberta) (await Reabrir(Diana, id, "Ajuste", _pedro)).Sucesso.Should().BeTrue();
        NoRepositorio(id).Status.Should().Be(situacao);
        return id;
    }

    [Fact]
    public async Task Suspender_cancelar_retomar_reativar_so_Diretoria()
    {
        var id = await DirecionadaAsync();
        var novaEntrega = new DateOnly(2026, 11, 5);

        (await Suspender(_pedro, id)).Erro.Should().Be(TipoErro.AcessoNegado);
        (await Suspender(null, id)).Erro.Should().Be(TipoErro.AcessoNegado);
        (await Suspender(_davi, id)).Sucesso.Should().BeTrue();
        NoRepositorio(id).Status.Should().Be(StatusAtividade.Suspensa);

        (await Retomar(_pedro, id, novaEntrega)).Erro.Should().Be(TipoErro.AcessoNegado);
        (await Retomar(_davi, id, novaEntrega)).Sucesso.Should().BeTrue();
        NoRepositorio(id).Status.Should().Be(StatusAtividade.EmAndamento);
        NoRepositorio(id).DataEntrega.Should().Be(novaEntrega);

        (await Cancelar(_pedro, id)).Erro.Should().Be(TipoErro.AcessoNegado);
        (await Cancelar(_davi, id)).Sucesso.Should().BeTrue();
        NoRepositorio(id).Status.Should().Be(StatusAtividade.Cancelada);

        (await Reativar(_pedro, id, Entrega)).Erro.Should().Be(TipoErro.AcessoNegado);
        (await Reativar(_davi, id, Entrega)).Sucesso.Should().BeTrue();
        var atividade = NoRepositorio(id);
        atividade.Status.Should().Be(StatusAtividade.EmAndamento);
        atividade.DataEntrega.Should().Be(Entrega);
        atividade.Historico.Last().UsuarioId.Should().Be(_davi.Id);
        atividade.Historico.Last().Motivo.Should().Be("O cliente voltou atrás");
    }

    [Fact]
    public async Task Acoes_de_situacao_em_atividade_inexistente()
    {
        var id = Guid.CreateVersion7();

        (await Suspender(Diana, id)).Should().Match<Resultado>(r => r.Erro == TipoErro.NaoEncontrado && r.Mensagem == NaoEncontrada);
        (await Retomar(Diana, id, Entrega)).Should().Match<Resultado>(r => r.Erro == TipoErro.NaoEncontrado && r.Mensagem == NaoEncontrada);
        (await Cancelar(Diana, id)).Should().Match<Resultado>(r => r.Erro == TipoErro.NaoEncontrado && r.Mensagem == NaoEncontrada);
        (await Reativar(Diana, id, Entrega)).Should().Match<Resultado>(r => r.Erro == TipoErro.NaoEncontrado && r.Mensagem == NaoEncontrada);
    }

    [Fact]
    public async Task Acoes_de_situacao_na_situacao_errada()
    {
        var concluida = await NaSituacaoAsync(StatusAtividade.Concluida);
        var emAndamento = await DirecionadaAsync("Outra atividade");

        (await Suspender(Diana, concluida)).Should().Match<Resultado>(r =>
            r.Erro == TipoErro.Validacao && r.Mensagem == "Só uma atividade em aberto pode ser suspensa.");
        (await Cancelar(Diana, concluida)).Should().Match<Resultado>(r =>
            r.Erro == TipoErro.Validacao && r.Mensagem == "Só uma atividade em aberto ou suspensa pode ser cancelada.");
        (await Retomar(Diana, emAndamento, Entrega)).Should().Match<Resultado>(r =>
            r.Erro == TipoErro.Validacao && r.Mensagem == "Só uma atividade suspensa pode ser retomada.");
        (await Reativar(Diana, emAndamento, Entrega)).Should().Match<Resultado>(r =>
            r.Erro == TipoErro.Validacao && r.Mensagem == "Só uma atividade cancelada pode ser reativada.");
        NoRepositorio(concluida).Status.Should().Be(StatusAtividade.Concluida);
        NoRepositorio(emAndamento).Status.Should().Be(StatusAtividade.EmAndamento);
    }

    [Fact]
    public async Task Retomar_e_reativar_com_versao_velha()
    {
        const string Alterada = "A atividade foi alterada por outra pessoa. Recarregue e tente novamente.";
        var suspensa = await NaSituacaoAsync(StatusAtividade.Suspensa);
        var cancelada = await NaSituacaoAsync(StatusAtividade.Cancelada);
        var novaEntrega = new DateOnly(2026, 11, 5);

        (await Retomar(Diana, suspensa, novaEntrega, versao: NoRepositorio(suspensa).Versao + 1))
            .Should().Match<Resultado>(r => r.Erro == TipoErro.Conflito && r.Mensagem == Alterada);
        (await Reativar(Diana, cancelada, novaEntrega, versao: NoRepositorio(cancelada).Versao + 1))
            .Should().Match<Resultado>(r => r.Erro == TipoErro.Conflito && r.Mensagem == Alterada);

        NoRepositorio(suspensa).Should().Match<Atividade>(a => a.Status == StatusAtividade.Suspensa && a.DataEntrega == Entrega);
        NoRepositorio(cancelada).Should().Match<Atividade>(a => a.Status == StatusAtividade.Cancelada && a.DataEntrega == Entrega);

        (await Retomar(Diana, suspensa, novaEntrega, versao: NoRepositorio(suspensa).Versao)).Sucesso.Should().BeTrue();
        NoRepositorio(suspensa).DataEntrega.Should().Be(novaEntrega);
    }

    [Theory]
    [InlineData(StatusAtividade.Criada)]
    [InlineData(StatusAtividade.EmAndamento)]
    [InlineData(StatusAtividade.Feita)]
    [InlineData(StatusAtividade.ParaCorrecao)]
    [InlineData(StatusAtividade.Corrigida)]
    [InlineData(StatusAtividade.Concluida)]
    [InlineData(StatusAtividade.Reaberta)]
    [InlineData(StatusAtividade.Suspensa)]
    [InlineData(StatusAtividade.Cancelada)]
    public async Task Acoes_da_ficha_por_situacao(StatusAtividade situacao)
    {
        var id = await NaSituacaoAsync(situacao);
        var emAberto = situacao is StatusAtividade.Criada or StatusAtividade.EmAndamento or StatusAtividade.Feita
            or StatusAtividade.ParaCorrecao or StatusAtividade.Corrigida or StatusAtividade.Reaberta;

        var daDiretoria = (await Obter(Diana, id)).Valor!.Acoes;
        daDiretoria.Suspender.Should().Be(emAberto);
        daDiretoria.Retomar.Should().Be(situacao == StatusAtividade.Suspensa);
        daDiretoria.Cancelar.Should().Be(emAberto || situacao == StatusAtividade.Suspensa);
        daDiretoria.Reativar.Should().Be(situacao == StatusAtividade.Cancelada);
        daDiretoria.TrocarRevisor.Should().Be(situacao is not (StatusAtividade.Concluida or StatusAtividade.Cancelada));

        if (situacao == StatusAtividade.Criada) return; // Pedro ainda não é responsável e nem vê a atividade.
        var daProducao = (await Obter(_pedro, id)).Valor!.Acoes;
        new[] { daProducao.Suspender, daProducao.Retomar, daProducao.Cancelar, daProducao.Reativar }
            .Should().AllBeEquivalentTo(false);
        if (situacao is StatusAtividade.Suspensa or StatusAtividade.Cancelada)
            daProducao.ConcluirMinhaParte.Should().BeFalse("a parte não se conclui com a atividade parada");
    }

    [Fact]
    public async Task Ficha_leva_a_situacao_de_volta()
    {
        var id = await DirecionadaAsync();
        (await Obter(Diana, id)).Valor!.SituacaoDeVolta.Should().BeNull();

        (await Suspender(Diana, id)).Sucesso.Should().BeTrue();

        (await Obter(Diana, id)).Valor!.SituacaoDeVolta.Should().Be(StatusAtividade.EmAndamento);
    }

    [Fact]
    public async Task Producao_ve_o_motivo_da_suspensao_no_historico()
    {
        var id = await DirecionadaAsync();
        (await Suspender(Diana, id, "Aguardando documentos do cliente")).Sucesso.Should().BeTrue();

        var ultimo = (await Obter(_pedro, id)).Valor!.Historico.Last();

        ultimo.StatusNovo.Should().Be(StatusAtividade.Suspensa);
        ultimo.Motivo.Should().Be("Aguardando documentos do cliente");
    }

    [Fact]
    public async Task Concluir_a_parte_de_atividade_que_nao_e_sua_responde_nao_encontrada_e_fica_registrado()
    {
        var id = await DirecionadaAsync();
        _c.Auditoria.Eventos.Clear();

        var resultado = await Concluir(_ester, id);

        resultado.Erro.Should().Be(TipoErro.NaoEncontrado);
        resultado.Mensagem.Should().Be(NaoEncontrada);
        var evento = _c.Auditoria.Eventos.Should().ContainSingle().Subject;
        evento.Evento.Should().Be(EventosDeSeguranca.AcessoNegado);
        evento.Entidade.Should().Be("Atividade");
        evento.EntidadeId.Should().Be(id);
        evento.Imediato.Should().BeTrue();
    }

    [Fact]
    public async Task Diretor_que_nao_e_responsavel_nao_conclui_parte_alguma()
    {
        var id = await DirecionadaAsync();

        var resultado = await Concluir(_davi, id);

        resultado.Erro.Should().Be(TipoErro.Validacao);
        resultado.Mensagem.Should().Be("Você não é responsável por esta atividade.");
    }

    [Fact]
    public async Task Conflito_de_concorrencia_vira_mensagem_de_recarregar()
    {
        var id = await DirecionadaAsync();
        _c.Unidade.Falha = new ExcecaoDeConcorrencia("alterado");

        var resultado = await Concluir(_pedro, id);

        resultado.Erro.Should().Be(TipoErro.Conflito);
        resultado.Mensagem.Should().Be("A atividade foi alterada por outra pessoa. Recarregue e tente novamente.");
    }

    // ---- Versão esperada (formulários desatualizados) ----

    private const string Alterada = "A atividade foi alterada por outra pessoa. Recarregue e tente novamente.";

    [Fact]
    public async Task Salvar_com_versao_esperada_diferente_da_atual_e_conflito_e_nao_altera_nada()
    {
        var id = await CriadaAsync();
        var salvamentos = _c.Unidade.Salvamentos;
        var manipulador = new SalvarAtividadeManipulador(_c.Como(Diana), _c.Atividades, _c.Clientes, _c.Processos, _c.Areas, _c.Relogio, _c.Unidade, _c.Documentos);

        var velha = await manipulador.ManipularAsync(
            new SalvarAtividade(id, "Outro título", "Outra descrição", Entrega, null, null, null, 1, false, VersaoEsperada: 1u), default);
        var atual = await manipulador.ManipularAsync(
            new SalvarAtividade(id, "Outro título", "Outra descrição", Entrega, null, null, null, 1, false, VersaoEsperada: 0u), default);

        velha.Erro.Should().Be(TipoErro.Conflito);
        velha.Mensagem.Should().Be(Alterada);
        atual.Sucesso.Should().BeTrue(atual.Mensagem);
        NoRepositorio(id).Titulo.Should().Be("Outro título");
        _c.Unidade.Salvamentos.Should().Be(salvamentos + 1);
    }

    [Fact]
    public async Task Salvar_com_versao_velha_e_dados_invalidos_responde_conflito_antes_de_validar()
    {
        var id = await CriadaAsync();

        var resultado = await new SalvarAtividadeManipulador(_c.Como(Diana), _c.Atividades, _c.Clientes, _c.Processos, _c.Areas, _c.Relogio, _c.Unidade, _c.Documentos)
            .ManipularAsync(new SalvarAtividade(id, "", "x", null, null, null, null, 1, false, VersaoEsperada: 1u), default);

        resultado.Erro.Should().Be(TipoErro.Conflito);
    }

    [Fact]
    public async Task Definir_responsaveis_com_versao_esperada_diferente_e_conflito_e_nao_altera_nada()
    {
        var id = await CriadaAsync();
        var salvamentos = _c.Unidade.Salvamentos;
        var manipulador = new DefinirResponsaveisDaAtividadeManipulador(
            _c.Como(Diana), _c.Atividades, _c.Usuarios, _c.Perfis, _c.Relogio, _c.Unidade, _c.Auditoria);
        var pedido = new[] { new ResponsavelEntrada(_pedro.Id, "Redigir") };

        var velha = await manipulador.ManipularAsync(new DefinirResponsaveisDaAtividade(id, pedido, Diana.Id, 1u), default);

        velha.Erro.Should().Be(TipoErro.Conflito);
        velha.Mensagem.Should().Be(Alterada);
        NoRepositorio(id).Responsaveis.Should().BeEmpty();
        NoRepositorio(id).Status.Should().Be(StatusAtividade.Criada);
        _c.Unidade.Salvamentos.Should().Be(salvamentos);

        var atual = await manipulador.ManipularAsync(new DefinirResponsaveisDaAtividade(id, pedido, Diana.Id, 0u), default);

        atual.Sucesso.Should().BeTrue(atual.Mensagem);
        NoRepositorio(id).Status.Should().Be(StatusAtividade.EmAndamento);
    }

    [Fact]
    public async Task Trocar_revisor_com_versao_esperada_diferente_e_conflito_e_nao_altera_nada()
    {
        var id = await DirecionadaAsync();
        var davi = _davi;
        var salvamentos = _c.Unidade.Salvamentos;
        var manipulador = new TrocarRevisorDaAtividadeManipulador(_c.Como(Diana), _c.Atividades, _c.Usuarios, _c.Perfis, _c.Unidade);

        var velha = await manipulador.ManipularAsync(new TrocarRevisorDaAtividade(id, davi.Id, 1u), default);

        velha.Erro.Should().Be(TipoErro.Conflito);
        velha.Mensagem.Should().Be(Alterada);
        NoRepositorio(id).RevisorId.Should().Be(Diana.Id);
        _c.Unidade.Salvamentos.Should().Be(salvamentos);

        var atual = await manipulador.ManipularAsync(new TrocarRevisorDaAtividade(id, davi.Id, 0u), default);

        atual.Sucesso.Should().BeTrue(atual.Mensagem);
        NoRepositorio(id).RevisorId.Should().Be(davi.Id);
    }

    [Fact]
    public async Task Excluir_com_versao_esperada_diferente_e_conflito_e_nao_exclui()
    {
        var id = await CriadaAsync();
        var salvamentos = _c.Unidade.Salvamentos;
        var manipulador = new ExcluirAtividadeManipulador(_c.Como(Diana), _c.Atividades, _c.Solicitacoes, _c.Unidade);

        var velha = await manipulador.ManipularAsync(new ExcluirAtividade(id, 1u), default);

        velha.Erro.Should().Be(TipoErro.Conflito);
        velha.Mensagem.Should().Be(Alterada);
        _c.Atividades.Itens.Should().ContainSingle();
        _c.Unidade.Salvamentos.Should().Be(salvamentos);

        var atual = await manipulador.ManipularAsync(new ExcluirAtividade(id, 0u), default);

        atual.Sucesso.Should().BeTrue(atual.Mensagem);
        _c.Atividades.Itens.Should().BeEmpty();
    }

    [Fact]
    public async Task Obter_traz_a_versao_da_atividade()
    {
        var id = await CriadaAsync();

        (await Obter(Diana, id)).Valor!.Versao.Should().Be(NoRepositorio(id).Versao);
    }

    [Fact]
    public async Task Violacao_de_unicidade_vira_conflito_ao_definir_responsaveis_e_ao_aprovar()
    {
        var criada = await CriadaAsync();
        var feita = await FeitaAsync();
        _c.Unidade.Falha = new ExcecaoDeConflito("indice unico");

        var definir = await Definir(Diana, criada, Diana.Id, (_pedro, null));
        var aprovar = await Aprovar(Diana, feita);

        definir.Erro.Should().Be(TipoErro.Conflito);
        definir.Mensagem.Should().Be(Alterada);
        aprovar.Erro.Should().Be(TipoErro.Conflito);
        aprovar.Mensagem.Should().Be(Alterada);
    }

    // ---- Excluir ----

    [Fact]
    public async Task So_a_diretoria_exclui()
    {
        var id = await DirecionadaAsync();

        (await Excluir(_pedro, id)).Erro.Should().Be(TipoErro.AcessoNegado);
        (await Excluir(Diana, Guid.CreateVersion7())).Erro.Should().Be(TipoErro.NaoEncontrado);
        (await Excluir(Diana, id)).Sucesso.Should().BeTrue();
        _c.Atividades.Itens.Should().BeEmpty();
    }

    [Theory]
    [InlineData(false, SituacaoDaSolicitacao.Aguardando)]
    [InlineData(true, SituacaoDaSolicitacao.Cancelada)]
    public async Task Excluir_atividade_da_solicitacao_desvincula_na_mesma_gravacao(
        bool canceladaPeloCliente, SituacaoDaSolicitacao situacaoEsperada)
    {
        var (solicitacao, atividade) = DaSolicitacao(canceladaPeloCliente);
        solicitacao.Situacao.Should().Be(SituacaoDaSolicitacao.EmAtividade);

        var resultado = await Excluir(Diana, atividade.Id);

        resultado.Sucesso.Should().BeTrue(resultado.Mensagem);
        _c.Atividades.Itens.Should().BeEmpty();
        solicitacao.AtividadeId.Should().BeNull();
        solicitacao.Situacao.Should().Be(situacaoEsperada);
        solicitacao.CanceladaEm.HasValue.Should().Be(canceladaPeloCliente, "o cancelamento do cliente fica registrado");
        _c.Unidade.Salvamentos.Should().Be(1);
    }

    [Fact]
    public async Task Excluir_atividade_sem_solicitacao_nao_mexe_em_solicitacao()
    {
        var (solicitacao, _) = DaSolicitacao();
        var avulsa = await CriadaAsync("Atividade avulsa");

        var resultado = await Excluir(Diana, avulsa);

        resultado.Sucesso.Should().BeTrue(resultado.Mensagem);
        _c.Atividades.Itens.Should().ContainSingle("só a avulsa saiu");
        solicitacao.Situacao.Should().Be(SituacaoDaSolicitacao.EmAtividade);
        _c.Unidade.Salvamentos.Should().Be(2, "a criação da avulsa e a exclusão");
    }

    [Fact]
    public async Task Excluir_nao_desvincula_solicitacao_ligada_a_outra_atividade()
    {
        var (solicitacao, vinculada) = DaSolicitacao();
        var outra = NovaAtividadeDaSolicitacao(solicitacao);
        _c.Atividades.Adicionar(outra);

        var resultado = await Excluir(Diana, outra.Id);

        resultado.Sucesso.Should().BeTrue(resultado.Mensagem);
        _c.Atividades.Itens.Should().ContainSingle().Which.Should().BeSameAs(vinculada);
        solicitacao.AtividadeId.Should().Be(vinculada.Id, "a solicitação continua apontando para a atividade dela");
        solicitacao.Situacao.Should().Be(SituacaoDaSolicitacao.EmAtividade);
        _c.Unidade.Salvamentos.Should().Be(1);
    }

    [Fact]
    public async Task Excluir_atividade_com_solicitacao_que_ja_nao_existe_so_exclui_a_atividade()
    {
        var (solicitacao, atividade) = DaSolicitacao();
        _c.Solicitacoes.Itens.Remove(solicitacao);

        var resultado = await Excluir(Diana, atividade.Id);

        resultado.Sucesso.Should().BeTrue(resultado.Mensagem);
        _c.Atividades.Itens.Should().BeEmpty();
        _c.Unidade.Salvamentos.Should().Be(1);
    }

    // ---- Acesso dos comandos ----

    [Fact]
    public async Task Producao_e_anonimo_nao_criam_editam_nem_direcionam()
    {
        var id = await DirecionadaAsync();

        (await Salvar(_pedro)).Erro.Should().Be(TipoErro.AcessoNegado);
        (await Salvar(null)).Erro.Should().Be(TipoErro.AcessoNegado);
        (await Salvar(_pedro, id, titulo: "Meu título")).Erro.Should().Be(TipoErro.AcessoNegado);
        (await Definir(_pedro, id, _pedro.Id, (_pedro, "tudo comigo"))).Erro.Should().Be(TipoErro.AcessoNegado);
        (await Concluir(null, id)).Erro.Should().Be(TipoErro.AcessoNegado);
        NoRepositorio(id).Titulo.Should().Be("Elaborar contestação");
        _c.Atividades.Itens.Should().ContainSingle();
    }

    // ---- Ver ----

    [Fact]
    public async Task Diretor_ve_a_atividade_inteira_com_todos_os_direcionamentos_e_as_acoes()
    {
        var id = (await Salvar(Diana, cliente: _maria.Id, processo: _processo.Id)).Valor;
        (await Definir(Diana, id, Diana.Id, (_pedro, "Redigir"), (_paula, "Juntar documentos"))).Sucesso.Should().BeTrue();

        var detalhe = (await Obter(Diana, id)).Valor!;

        detalhe.Should().BeEquivalentTo(new
        {
            Id = id, Titulo = "Elaborar contestação", Descricao = "Prazo de 15 dias.", DataEntrega = (DateOnly?)Entrega,
            Status = StatusAtividade.EmAndamento, Atrasada = false, ClienteNome = "Maria Silva",
            ProcessoTitulo = "Reclamação trabalhista", AreaNome = "Trabalhista", TipoAutor = TipoAutor.Usuario,
            AutorNome = "Diana Diretora", RevisorNome = "Diana Diretora",
        });
        detalhe.Responsaveis.Should().BeEquivalentTo(
        [
            new ResponsavelDetalhe(_paula.Id, "Paula", true, "Juntar documentos", null),
            new ResponsavelDetalhe(_pedro.Id, "Pedro", true, "Redigir", null),
        ], opcoes => opcoes.WithStrictOrdering());
        detalhe.Historico.Select(h => (h.StatusNovo, h.UsuarioNome)).Should().Equal(
            (StatusAtividade.Criada, "Diana Diretora"), (StatusAtividade.EmAndamento, "Diana Diretora"));
        detalhe.Acoes.Should().Be(new AcoesDaAtividade(
            Editar: true, DefinirResponsaveis: true, TrocarRevisor: true, ConcluirMinhaParte: false,
            AprovarOuDevolver: false, Reabrir: false, Excluir: true,
            Suspender: true, Retomar: false, Cancelar: true, Reativar: false));
    }

    [Fact]
    public async Task Responsavel_de_producao_ve_os_nomes_dos_colegas_mas_so_o_proprio_direcionamento()
    {
        var id = await DirecionadaAsync();

        var detalhe = (await Obter(_pedro, id)).Valor!;

        detalhe.Responsaveis.Should().BeEquivalentTo(
        [
            new ResponsavelDetalhe(_paula.Id, "Paula", false, null, null),
            new ResponsavelDetalhe(_pedro.Id, "Pedro", true, "Redigir", null),
        ], opcoes => opcoes.WithStrictOrdering());
        detalhe.Acoes.Should().Be(new AcoesDaAtividade(
            Editar: false, DefinirResponsaveis: false, TrocarRevisor: false, ConcluirMinhaParte: true,
            AprovarOuDevolver: false, Reabrir: false, Excluir: false,
            Suspender: false, Retomar: false, Cancelar: false, Reativar: false));
    }

    [Fact]
    public async Task ObterAtividade_traz_SolicitacaoId_so_para_a_Diretoria()
    {
        var (solicitacao, atividade) = DaSolicitacao();
        var definido = await Definir(Diana, atividade.Id, Diana.Id, (_pedro, "Redigir"));
        definido.Sucesso.Should().BeTrue(definido.Mensagem);

        (await Obter(Diana, atividade.Id)).Valor!.SolicitacaoId.Should().Be(solicitacao.Id);
        (await Obter(_pedro, atividade.Id)).Valor!.SolicitacaoId.Should().BeNull("a Produção responsável não vê de onde veio");
    }

    [Fact]
    public async Task ObterAtividade_sem_solicitacao_traz_SolicitacaoId_nulo_para_a_Diretoria()
    {
        var id = await CriadaAsync();

        (await Obter(Diana, id)).Valor!.SolicitacaoId.Should().BeNull();
    }

    [Fact]
    public async Task Producao_que_nao_e_responsavel_recebe_nao_encontrada_e_a_tentativa_fica_registrada()
    {
        var id = await DirecionadaAsync();
        _c.Auditoria.Eventos.Clear();

        var resultado = await Obter(_ester, id);
        var inexistente = await Obter(_ester, Guid.CreateVersion7());

        resultado.Erro.Should().Be(TipoErro.NaoEncontrado);
        resultado.Mensagem.Should().Be(NaoEncontrada);
        inexistente.Erro.Should().Be(TipoErro.NaoEncontrado);
        inexistente.Mensagem.Should().Be(NaoEncontrada);
        _c.Auditoria.Eventos.Should().ContainSingle(e => e.Evento == EventosDeSeguranca.AcessoNegado && e.EntidadeId == id);
        (await Obter(null, id)).Erro.Should().Be(TipoErro.AcessoNegado);
    }

    [Fact]
    public async Task Acoes_acompanham_o_status_e_o_papel()
    {
        var id = await FeitaAsync();

        (await Obter(Diana, id)).Valor!.Acoes.Should().Be(new AcoesDaAtividade(
            Editar: true, DefinirResponsaveis: false, TrocarRevisor: true, ConcluirMinhaParte: false,
            AprovarOuDevolver: true, Reabrir: false, Excluir: true,
            Suspender: true, Retomar: false, Cancelar: true, Reativar: false));
        (await Obter(_davi, id)).Valor!.Acoes.AprovarOuDevolver.Should().BeFalse("Davi é diretor, mas não é o revisor");
        (await Obter(_pedro, id)).Valor!.Acoes.ConcluirMinhaParte.Should().BeFalse("a parte dele já está concluída");

        (await Aprovar(Diana, id)).Sucesso.Should().BeTrue();
        (await Obter(_davi, id)).Valor!.Acoes.Should().Be(new AcoesDaAtividade(
            Editar: true, DefinirResponsaveis: false, TrocarRevisor: false, ConcluirMinhaParte: false,
            AprovarOuDevolver: false, Reabrir: true, Excluir: true,
            Suspender: false, Retomar: false, Cancelar: false, Reativar: false));
    }

    [Fact]
    public async Task Atrasada_usa_a_data_do_escritorio()
    {
        var id = await DirecionadaAsync(entrega: new DateOnly(2026, 10, 9));

        _c.Calendario.Hoje = new DateOnly(2026, 10, 9);
        (await Obter(Diana, id)).Valor!.Atrasada.Should().BeFalse();

        _c.Calendario.Hoje = new DateOnly(2026, 10, 10);
        (await Obter(Diana, id)).Valor!.Atrasada.Should().BeTrue();
    }

    [Fact]
    public void Ver_e_consulta_auditavel_da_atividade()
    {
        var id = Guid.CreateVersion7();
        IConsultaAuditavel consulta = new ObterAtividade(id);

        consulta.TipoRecurso.Should().Be("Atividade");
        consulta.Acao.Should().Be(AcaoDeAcesso.Visualizou);
        consulta.RecursoId.Should().Be(id);
    }

    // ---- Listar ----

    [Fact]
    public async Task Diretoria_lista_todas_e_producao_so_as_suas_qualquer_que_seja_o_filtro_pedido()
    {
        var dosDois = await DirecionadaAsync("De Pedro e Paula");
        var daEster = await CriadaAsync("Da Ester");
        (await Definir(Diana, daEster, Diana.Id, (_ester, null))).Sucesso.Should().BeTrue();
        var semNinguem = await CriadaAsync("Sem responsável");

        (await Listar(Diana)).Valor!.Itens.Select(a => a.Id).Should().BeEquivalentTo([dosDois, daEster, semNinguem]);
        (await Listar(_pedro)).Valor!.Itens.Select(a => a.Id).Should().Equal(dosDois);
        (await Listar(_pedro, new ListarAtividades(ResponsavelId: _ester.Id))).Valor!.Itens.Select(a => a.Id)
            .Should().Equal(new[] { dosDois }, "Produção não lista as atividades de outro");
        (await Listar(Diana, new ListarAtividades(ResponsavelId: _ester.Id))).Valor!.Itens.Select(a => a.Id).Should().Equal(daEster);
        (await Listar(null)).Erro.Should().Be(TipoErro.AcessoNegado);
    }

    [Fact]
    public async Task Listagem_filtra_pelo_revisor_e_producao_continua_so_com_as_suas()
    {
        var daDiana = await DirecionadaAsync("Revisada pela Diana");
        var doDavi = await CriadaAsync("Revisada pelo Davi");
        (await Definir(Diana, doDavi, _davi.Id, (_pedro, null))).Sucesso.Should().BeTrue();

        (await Listar(Diana, new ListarAtividades(RevisorId: Diana.Id))).Valor!.Itens.Select(a => a.Id).Should().Equal(daDiana);
        (await Listar(Diana, new ListarAtividades(RevisorId: _davi.Id))).Valor!.Itens.Select(a => a.Id).Should().Equal(doDavi);
        (await Listar(_pedro)).Valor!.Itens.Select(a => a.Id).Should().BeEquivalentTo([daDiana, doDavi]);
        (await Listar(_pedro, new ListarAtividades(RevisorId: _davi.Id))).Valor!.Itens.Select(a => a.Id).Should().Equal(doDavi);
        (await Listar(_paula, new ListarAtividades(RevisorId: _davi.Id))).Valor!.Itens.Should().BeEmpty();
    }

    [Fact]
    public async Task Listagem_filtra_por_status_cliente_atraso_e_busca_e_traz_os_nomes()
    {
        var atrasada = await DirecionadaAsync("Contestação", new DateOnly(2026, 10, 1));
        var noPrazo = (await Salvar(Diana, titulo: "Recurso", cliente: _maria.Id)).Valor;
        _c.Calendario.Hoje = new DateOnly(2026, 10, 9);

        (await Listar(Diana, new ListarAtividades(Prazo: PrazoDoFiltro.Atrasadas))).Valor!.Itens.Select(a => a.Id).Should().Equal(atrasada);
        (await Listar(Diana, new ListarAtividades(Status: StatusAtividade.Criada))).Valor!.Itens.Select(a => a.Id).Should().Equal(noPrazo);
        (await Listar(Diana, new ListarAtividades(ClienteId: _maria.Id))).Valor!.Itens.Select(a => a.Id).Should().Equal(noPrazo);
        (await Listar(Diana, new ListarAtividades(Busca: "contest"))).Valor!.Itens.Select(a => a.Id).Should().Equal(atrasada);

        var item = (await Listar(Diana, new ListarAtividades(Prazo: PrazoDoFiltro.Atrasadas))).Valor!.Itens.Single();
        item.Atrasada.Should().BeTrue();
        item.Responsaveis.Should().Equal("Paula", "Pedro");
        item.RevisorNome.Should().Be("Diana Diretora");
    }

    [Fact]
    public void Listagem_e_consulta_auditavel_com_os_filtros_no_detalhe()
    {
        IConsultaAuditavel consulta = new ListarAtividades(Status: StatusAtividade.Feita, Busca: "contestação", Pagina: 2);

        consulta.TipoRecurso.Should().Be("Atividade");
        consulta.Acao.Should().Be(AcaoDeAcesso.Listou);
        consulta.RecursoId.Should().BeNull();
        consulta.Detalhe.Should().Contain("contestação").And.Contain("\"Pagina\":2");
    }

    [Fact]
    public void ListarAtividades_registra_o_grupo_no_detalhe()
    {
        IConsultaAuditavel consulta = new ListarAtividades(Grupo: GrupoDeSituacao.NaoEncerradas);

        consulta.Detalhe.Should().Contain("\"Grupo\":2");
    }

    [Fact]
    public async Task Grupo_nao_encerradas_leva_a_suspensa_e_deixa_de_fora_cancelada_e_concluida()
    {
        var emAndamento = await NaSituacaoAsync(StatusAtividade.EmAndamento);
        var suspensa = await NaSituacaoAsync(StatusAtividade.Suspensa);
        await NaSituacaoAsync(StatusAtividade.Cancelada);
        await NaSituacaoAsync(StatusAtividade.Concluida);

        var pagina = (await Listar(Diana, new ListarAtividades(Grupo: GrupoDeSituacao.NaoEncerradas))).Valor!;

        pagina.Itens.Select(a => a.Id).Should().BeEquivalentTo([emAndamento, suspensa]);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(3)]
    public async Task Grupo_fora_do_enum_e_filtro_invalido(int valor)
    {
        var resultado = await Listar(Diana, new ListarAtividades(Grupo: (GrupoDeSituacao)valor));

        resultado.Erro.Should().Be(TipoErro.Validacao);
        resultado.Mensagem.Should().Be("Filtro inválido.");
    }

    [Fact]
    public async Task Somente_em_aberto_deixa_de_fora_suspensa_cancelada_e_concluida()
    {
        var emAndamento = await NaSituacaoAsync(StatusAtividade.EmAndamento);
        await NaSituacaoAsync(StatusAtividade.Suspensa);
        await NaSituacaoAsync(StatusAtividade.Cancelada);
        await NaSituacaoAsync(StatusAtividade.Concluida);

        var pagina = (await Listar(Diana, new ListarAtividades(Grupo: GrupoDeSituacao.EmAberto))).Valor!;

        pagina.Itens.Select(a => a.Id).Should().Equal(emAndamento);
        pagina.NoEscopo.Should().Be(4);
    }

    [Fact]
    public async Task Contadores_da_listagem_sao_do_escopo_de_acesso_e_nao_do_filtro()
    {
        // Hoje é 09/10/2026 (CalendarioFixo). Diana é a revisora de todas.
        var dosDois = await DirecionadaAsync("De Pedro e Paula", new DateOnly(2026, 10, 1));       // atrasada
        var daEster = await CriadaAsync("Da Ester");                                                // entrega em 20/10
        (await Definir(Diana, daEster, Diana.Id, (_ester, null))).Sucesso.Should().BeTrue();
        await CriadaAsync("Sem responsável", new DateOnly(2026, 10, 2));                            // atrasada
        var concluida = await DirecionadaAsync("Concluída vencida", new DateOnly(2026, 10, 1));
        (await Concluir(_pedro, concluida)).Sucesso.Should().BeTrue();
        (await Concluir(_paula, concluida)).Sucesso.Should().BeTrue();
        (await Aprovar(Diana, concluida)).Sucesso.Should().BeTrue();
        var excluida = await DirecionadaAsync("Excluída", new DateOnly(2026, 10, 1));
        (await Excluir(Diana, excluida)).Sucesso.Should().BeTrue();

        var daDiretoria = (await Listar(Diana)).Valor!;
        var filtrada = (await Listar(Diana, new ListarAtividades(
            Status: StatusAtividade.EmAndamento, ResponsavelId: _ester.Id, RevisorId: Diana.Id, Busca: "Ester"))).Valor!;
        var soAtrasadasDoDavi = (await Listar(Diana, new ListarAtividades(Prazo: PrazoDoFiltro.Atrasadas, RevisorId: _davi.Id))).Valor!;
        var doPedro = (await Listar(_pedro, new ListarAtividades(ResponsavelId: _ester.Id))).Valor!;
        var daEsterSo = (await Listar(_ester)).Valor!;

        // Diretoria: o escritório inteiro (De Pedro e Paula, Da Ester, Sem responsável, Concluída vencida); atrasadas,
        // só as duas não concluídas com entrega vencida. A excluída não conta.
        daDiretoria.NoEscopo.Should().Be(4);
        daDiretoria.Atrasadas.Should().Be(2);
        // Os filtros pedidos mudam a página, não os contadores (nem o responsável pedido pela Diretoria).
        filtrada.Itens.Select(a => a.Id).Should().Equal(daEster);
        filtrada.NoEscopo.Should().Be(4);
        filtrada.Atrasadas.Should().Be(2);
        soAtrasadasDoDavi.Itens.Should().BeEmpty();
        soAtrasadasDoDavi.NoEscopo.Should().Be(4);
        soAtrasadasDoDavi.Atrasadas.Should().Be(2);
        // Produção: só as suas, qualquer que seja o filtro; a concluída vencida não é atrasada.
        doPedro.Itens.Select(a => a.Id).Should().BeEquivalentTo([dosDois, concluida]);
        doPedro.NoEscopo.Should().Be(2);
        doPedro.Atrasadas.Should().Be(1);
        daEsterSo.NoEscopo.Should().Be(1);
        daEsterSo.Atrasadas.Should().Be(0);
    }

    // ---- Urgente ----

    [Fact]
    public async Task Salvar_grava_a_marca_na_criacao_e_na_edicao()
    {
        var id = (await Salvar(Diana, urgente: true)).Valor;
        NoRepositorio(id).Urgente.Should().BeTrue();

        (await Salvar(Diana, id: id, urgente: false)).Sucesso.Should().BeTrue();
        NoRepositorio(id).Urgente.Should().BeFalse();

        (await Salvar(Diana, id: id, urgente: true)).Sucesso.Should().BeTrue();
        NoRepositorio(id).Urgente.Should().BeTrue();
    }

    // ---- Filtros dos quadros: prazo, urgentes e "Minhas" ----

    private static readonly DateOnly Hoje = new(2026, 10, 9);

    private async Task<List<Guid>> IdsAsync(Usuario ator, ListarAtividades consulta)
    {
        var resultado = await Listar(ator, consulta);
        resultado.Sucesso.Should().BeTrue(resultado.Mensagem);
        return [.. resultado.Valor!.Itens.Select(a => a.Id)];
    }

    [Fact]
    public async Task Listar_repassa_grupo_prazo_urgentes_e_minhas()
    {
        _c.Calendario.Hoje = Hoje;
        var venceHoje = await DirecionadaAsync("Vence hoje", Hoje);
        var atrasada = await DirecionadaAsync("Atrasada", Hoje.AddDays(-8));
        var amanha = await DirecionadaAsync("Amanhã", Hoje.AddDays(1));
        var suspensaHoje = await DirecionadaAsync("Suspensa vencendo hoje", Hoje);
        (await Suspender(Diana, suspensaHoje)).Sucesso.Should().BeTrue();
        var concluidaUrgente = await NaSituacaoAsync(StatusAtividade.Concluida);
        NoRepositorio(concluidaUrgente).DefinirUrgencia(true);
        var urgenteEmAberto = await DirecionadaAsync("Urgente em aberto", Hoje.AddDays(3));
        NoRepositorio(urgenteEmAberto).DefinirUrgencia(true);
        var semResponsavel = await CriadaAsync("Sem responsável", Hoje.AddDays(5));

        (await IdsAsync(Diana, new ListarAtividades(Prazo: PrazoDoFiltro.Hoje))).Should().Equal(venceHoje);
        (await IdsAsync(Diana, new ListarAtividades(Prazo: PrazoDoFiltro.Atrasadas))).Should().Equal(atrasada);
        (await IdsAsync(Diana, new ListarAtividades(SomenteUrgentes: true)))
            .Should().BeEquivalentTo([concluidaUrgente, urgenteEmAberto], "o filtro olha só a marca, em qualquer situação");
        (await IdsAsync(Diana, new ListarAtividades(Grupo: GrupoDeSituacao.EmAberto, SomenteUrgentes: true)))
            .Should().Equal(urgenteEmAberto);
        (await IdsAsync(Diana, new ListarAtividades(Grupo: GrupoDeSituacao.NaoEncerradas)))
            .Should().BeEquivalentTo([venceHoje, atrasada, amanha, suspensaHoje, urgenteEmAberto, semResponsavel]);
        (await IdsAsync(_davi, new ListarAtividades(SomenteMinhas: true))).Should().Equal(semResponsavel);
    }

    [Fact]
    public async Task Listar_com_enum_fora_do_definido_responde_validacao()
    {
        var prazo = await Listar(Diana, new ListarAtividades(Prazo: (PrazoDoFiltro)99));
        var grupo = await Listar(Diana, new ListarAtividades(Grupo: (GrupoDeSituacao)99));

        prazo.Erro.Should().Be(TipoErro.Validacao);
        prazo.Mensagem.Should().Be("Filtro inválido.");
        grupo.Erro.Should().Be(TipoErro.Validacao);
        grupo.Mensagem.Should().Be("Filtro inválido.");
    }

    [Fact]
    public async Task Producao_ignora_SomenteMinhas_e_continua_no_seu_escopo()
    {
        var doPedro = await DirecionadaAsync("Do Pedro");
        await CriadaAsync("Sem responsável");
        var daEster = await CriadaAsync("Da Ester");
        (await Definir(Diana, daEster, _davi.Id, (_ester, null))).Sucesso.Should().BeTrue();

        (await IdsAsync(_pedro, new ListarAtividades(SomenteMinhas: true)))
            .Should().Equal([doPedro], "a Produção não ganha as sem responsável");
        (await IdsAsync(_pedro, new ListarAtividades())).Should().Equal(doPedro);
    }

    [Fact]
    public async Task Minhas_da_diretoria_inclui_revisora_e_sem_responsavel()
    {
        // Com um só diretor entre os responsáveis, ele seria o revisor; com dois, o revisor pode ser o outro.
        var a = await CriadaAsync("A: Diana responsável, Davi revisor");
        (await Definir(Diana, a, _davi.Id, (Diana, null), (_davi, null))).Sucesso.Should().BeTrue();
        var b = await CriadaAsync("B: Diana revisora");
        (await Definir(Diana, b, Diana.Id, (_pedro, null))).Sucesso.Should().BeTrue();
        var c = await CriadaAsync("C: do Davi");
        (await Definir(Diana, c, _davi.Id, (_ester, null))).Sucesso.Should().BeTrue();
        var d = await CriadaAsync("D: sem responsável");

        (await IdsAsync(Diana, new ListarAtividades(SomenteMinhas: true))).Should().BeEquivalentTo([a, b, d]);
        (await IdsAsync(_davi, new ListarAtividades(SomenteMinhas: true))).Should().BeEquivalentTo([a, c, d]);
        (await IdsAsync(Diana, new ListarAtividades())).Should().HaveCount(4);
    }

    [Fact]
    public async Task Contadores_contam_o_escopo_de_Minhas_quando_aplicado()
    {
        _c.Calendario.Hoje = Hoje;
        var daDiana = await CriadaAsync("Da Diana, atrasada", Hoje.AddDays(-2));
        (await Definir(Diana, daDiana, Diana.Id, (_pedro, null))).Sucesso.Should().BeTrue();
        var doDavi = await CriadaAsync("Do Davi, atrasada", Hoje.AddDays(-2));
        (await Definir(Diana, doDavi, _davi.Id, (_ester, null))).Sucesso.Should().BeTrue();
        await CriadaAsync("Sem responsável, no prazo", Hoje.AddDays(4));

        var minhas = (await Listar(Diana, new ListarAtividades(SomenteMinhas: true))).Valor!;
        var minhasFiltradas = (await Listar(Diana, new ListarAtividades(
            SomenteMinhas: true, Prazo: PrazoDoFiltro.Hoje, Grupo: GrupoDeSituacao.EmAberto, SomenteUrgentes: true))).Valor!;
        var escritorio = (await Listar(Diana, new ListarAtividades(Prazo: PrazoDoFiltro.Atrasadas))).Valor!;
        var doPedro = (await Listar(_pedro, new ListarAtividades(SomenteMinhas: true))).Valor!;

        (minhas.NoEscopo, minhas.Atrasadas).Should().Be((2, 1));
        (minhasFiltradas.NoEscopo, minhasFiltradas.Atrasadas).Should().Be((2, 1), "só o escopo muda os contadores");
        (escritorio.NoEscopo, escritorio.Atrasadas).Should().Be((3, 2));
        (doPedro.NoEscopo, doPedro.Atrasadas).Should().Be((1, 1));
    }

    [Fact]
    public async Task Resumo_e_detalhe_levam_MostraUrgente()
    {
        var aberta = await DirecionadaAsync("Aberta");
        NoRepositorio(aberta).DefinirUrgencia(true);
        var concluida = await NaSituacaoAsync(StatusAtividade.Concluida);
        NoRepositorio(concluida).DefinirUrgencia(true);
        var comum = await CriadaAsync("Comum");

        var itens = (await Listar(Diana)).Valor!.Itens.ToDictionary(i => i.Id, i => i.MostraUrgente);
        itens.Should().BeEquivalentTo(new Dictionary<Guid, bool> { [aberta] = true, [concluida] = false, [comum] = false });

        var detalheAberta = (await Obter(_pedro, aberta)).Valor!;
        (detalheAberta.Urgente, detalheAberta.MostraUrgente).Should().Be((true, true));
        var detalheConcluida = (await Obter(Diana, concluida)).Valor!;
        (detalheConcluida.Urgente, detalheConcluida.MostraUrgente).Should().Be((true, false));
        var detalheComum = (await Obter(Diana, comum)).Valor!;
        (detalheComum.Urgente, detalheComum.MostraUrgente).Should().Be((false, false));
    }

    // ---- Complexidade ----

    [Fact]
    public async Task Salvar_grava_a_complexidade_e_obter_e_listar_a_trazem()
    {
        var id = (await Salvar(Diana, complexidade: 3)).Valor;

        NoRepositorio(id).Complexidade.Should().Be(3);
        (await Obter(Diana, id)).Valor!.Complexidade.Should().Be(3);
        (await Listar(Diana)).Valor!.Itens.Single().Complexidade.Should().Be(3);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(4)]
    public async Task Salvar_sem_complexidade_valida_e_recusado_e_nada_e_gravado(int complexidade)
    {
        var resultado = await Salvar(Diana, complexidade: complexidade);

        resultado.Erro.Should().Be(TipoErro.Validacao);
        resultado.Mensagem.Should().Be("A complexidade deve ser 1, 2 ou 3.");
        _c.Atividades.Itens.Should().BeEmpty();
        _c.Unidade.Salvamentos.Should().Be(0);
    }

    [Fact]
    public async Task Editar_troca_a_complexidade_inclusive_de_atividade_concluida()
    {
        var id = await FeitaAsync();
        (await Aprovar(Diana, id)).Sucesso.Should().BeTrue();

        var editada = await Salvar(Diana, id: id, complexidade: 2);

        editada.Sucesso.Should().BeTrue(editada.Mensagem);
        NoRepositorio(id).Complexidade.Should().Be(2);
        NoRepositorio(id).Status.Should().Be(StatusAtividade.Concluida);
    }
}
