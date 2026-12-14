using System.Text.Json;
using AtividadesJuridicas.Application.Auditoria;
using AtividadesJuridicas.Application.Cadastros;
using AtividadesJuridicas.Application.Comum;
using AtividadesJuridicas.Domain.Auditoria;
using AtividadesJuridicas.Domain.Cadastros;
using AtividadesJuridicas.Domain.Identidade;

namespace AtividadesJuridicas.UnitTests.Application;

public class ConsultasDoProcessoTests
{
    private static readonly DateTime Agora = new(2026, 12, 14, 15, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime Consulta = new(2026, 12, 14, 12, 30, 0, DateTimeKind.Utc);

    private readonly Cenario _c = new();
    private readonly Usuario _pedro, _paula;
    private readonly Processo _processo;

    public ConsultasDoProcessoTests()
    {
        _c.Relogio.AgoraUtc = Agora;
        _c.Calendario.Hoje = new DateOnly(2026, 12, 14);
        _pedro = _c.NovoUsuario("Pedro", "pedro@x.com", _c.PerfilProducao);
        _paula = _c.NovoUsuario("Paula", "paula@x.com", _c.PerfilProducao);
        var maria = _c.NovoCliente();
        _processo = Processo.Criar(
            new DadosDoProcesso(null, "Reclamação trabalhista", Guid.CreateVersion7(), null, null, null, null, null, null),
            [new ClienteDoProcesso(maria.Id, PoloProcessual.Ativo)]);
        _c.Processos.Itens.Add(_processo);
    }

    private Usuario Diana => _c.Diretor;

    private Task<Resultado<Guid>> Registrar(
        Usuario? ator, Guid? processo = null, DateTime? consultadaEm = null, DateOnly? movimentacao = null,
        string texto = "Concluso para sentença.") =>
        new RegistrarConsultaDoProcessoManipulador(_c.Como(ator), _c.Processos, _c.Consultas, _c.Calendario, _c.Relogio, _c.Unidade)
            .ManipularAsync(new RegistrarConsultaDoProcesso(processo ?? _processo.Id, consultadaEm ?? Consulta, movimentacao, texto), default);

    private Task<Resultado<bool>> Corrigir(
        Usuario? ator, Guid consulta, int versaoVista = 1, string texto = "Concluso para decisão.", DateTime? consultadaEm = null) =>
        new CorrigirConsultaDoProcessoManipulador(_c.Como(ator), _c.Consultas, _c.Calendario, _c.Relogio, _c.Unidade, _c.Auditoria)
            .ManipularAsync(new CorrigirConsultaDoProcesso(consulta, versaoVista, consultadaEm ?? Consulta, null, texto), default);

    private Task<Resultado<ListaDeConsultasDoProcesso>> Listar(Usuario? ator, bool todas = false, Guid? processo = null) =>
        new ListarConsultasDoProcessoManipulador(_c.Como(ator), _c.Processos, _c.Consultas)
            .ManipularAsync(new ListarConsultasDoProcesso(processo ?? _processo.Id, todas), default);

    private Task<Resultado<IReadOnlyList<VersaoDaConsultaDetalhe>>> Versoes(Usuario? ator, Guid consulta) =>
        new ListarVersoesDaConsultaManipulador(_c.Como(ator), _c.Consultas)
            .ManipularAsync(new ListarVersoesDaConsulta(consulta), default);

    private async Task<Guid> RegistradaPor(Usuario autor, string texto = "Concluso para sentença.")
    {
        var registrada = await Registrar(autor, texto: texto);
        registrada.Sucesso.Should().BeTrue(registrada.Mensagem);
        return registrada.Valor;
    }

    // Restrição do plano: registrar e listar só conferem que o processo existe; o agregado não é carregado.
    [Fact]
    public async Task Registrar_e_listar_nao_carregam_o_processo()
    {
        await RegistradaPor(_pedro);
        (await Listar(_pedro)).Sucesso.Should().BeTrue();

        _c.Processos.Carregamentos.Should().Be(0);
    }

    [Fact]
    public async Task Diretoria_e_Producao_registram()
    {
        foreach (var autor in new[] { Diana, _pedro })
        {
            var registrada = await Registrar(autor);

            registrada.Sucesso.Should().BeTrue(registrada.Mensagem);
            var consulta = _c.Consultas.Itens.Single(c => c.Id == registrada.Valor);
            consulta.AutorId.Should().Be(autor.Id);
            consulta.RegistradaEm.Should().Be(Agora);
            consulta.ProcessoId.Should().Be(_processo.Id);
        }

        _c.Unidade.Salvamentos.Should().Be(2);
    }

    [Fact]
    public async Task Dia_da_consulta_vem_do_fuso_do_escritorio()
    {
        // 01:30 UTC do dia 15 ainda é 22:30 do dia 14 em São Paulo.
        _c.Relogio.AgoraUtc = new DateTime(2026, 12, 15, 2, 0, 0, DateTimeKind.Utc);
        var consultadaEm = new DateTime(2026, 12, 15, 1, 30, 0, DateTimeKind.Utc);

        (await Registrar(_pedro, consultadaEm: consultadaEm, movimentacao: new DateOnly(2026, 12, 14))).Sucesso.Should().BeTrue();
        var seguinte = await Registrar(_pedro, consultadaEm: consultadaEm, movimentacao: new DateOnly(2026, 12, 15));

        seguinte.Erro.Should().Be(TipoErro.Validacao);
        seguinte.Mensagem.Should().Be("A última movimentação não pode ser posterior à data da consulta.");
    }

    [Fact]
    public async Task Usuario_de_cliente_e_sem_ator_sao_recusados()
    {
        var id = await RegistradaPor(_pedro);
        var carla = _c.NovoUsuarioDeCliente("Carla", "carla@x.com", _c.NovoCliente("José Souza", "111.444.777-35"));

        foreach (var ator in new[] { carla, null })
        {
            (await Registrar(ator)).Erro.Should().Be(TipoErro.AcessoNegado);
            (await Corrigir(ator, id)).Erro.Should().Be(TipoErro.AcessoNegado);
            (await Listar(ator)).Erro.Should().Be(TipoErro.AcessoNegado);
            (await Versoes(ator, id)).Erro.Should().Be(TipoErro.AcessoNegado);
        }

        _c.Consultas.Itens.Should().ContainSingle();
    }

    [Fact]
    public async Task Processo_inexistente()
    {
        var registrar = await Registrar(_pedro, processo: Guid.CreateVersion7());
        var listar = await Listar(_pedro, processo: Guid.CreateVersion7());

        registrar.Erro.Should().Be(TipoErro.NaoEncontrado);
        registrar.Mensagem.Should().Be("Processo não encontrado.");
        listar.Erro.Should().Be(TipoErro.NaoEncontrado);
        listar.Mensagem.Should().Be("Processo não encontrado.");
    }

    [Fact]
    public async Task Consulta_inexistente()
    {
        var corrigir = await Corrigir(Diana, Guid.CreateVersion7());
        var versoes = await Versoes(Diana, Guid.CreateVersion7());

        corrigir.Erro.Should().Be(TipoErro.NaoEncontrado);
        corrigir.Mensagem.Should().Be(ConsultasDoProcessoOpcoes.NaoEncontrada);
        versoes.Erro.Should().Be(TipoErro.NaoEncontrado);
        versoes.Mensagem.Should().Be(ConsultasDoProcessoOpcoes.NaoEncontrada);
    }

    [Fact]
    public async Task Consulta_fora_de_utc()
    {
        var id = await RegistradaPor(_pedro);
        var local = DateTime.SpecifyKind(Consulta, DateTimeKind.Unspecified);

        var registrar = await Registrar(_pedro, consultadaEm: local);
        var corrigir = await Corrigir(_pedro, id, consultadaEm: local);

        registrar.Erro.Should().Be(TipoErro.Validacao);
        registrar.Mensagem.Should().Be(ConsultasDoProcessoOpcoes.ForaDeUtc);
        corrigir.Erro.Should().Be(TipoErro.Validacao);
        corrigir.Mensagem.Should().Be(ConsultasDoProcessoOpcoes.ForaDeUtc);
    }

    [Fact]
    public async Task Erro_do_dominio_vira_validacao()
    {
        var registrada = await Registrar(_pedro, texto: "  ");

        registrada.Erro.Should().Be(TipoErro.Validacao);
        registrada.Mensagem.Should().Be("Escreva o andamento encontrado.");
        _c.Consultas.Itens.Should().BeEmpty();
    }

    [Fact]
    public async Task Autor_da_Producao_corrige_a_sua()
    {
        var id = await RegistradaPor(_pedro);
        _c.Relogio.AgoraUtc = Agora.AddHours(1);

        var corrigida = await Corrigir(_pedro, id);

        corrigida.Sucesso.Should().BeTrue(corrigida.Mensagem);
        corrigida.Valor.Should().BeTrue();
        var consulta = _c.Consultas.Itens.Single();
        consulta.Texto.Should().Be("Concluso para decisão.");
        consulta.VersaoEscritaPor.Should().Be(_pedro.Id);
        consulta.VersaoEscritaEm.Should().Be(Agora.AddHours(1));
    }

    [Fact]
    public async Task Diretoria_corrige_a_de_outro()
    {
        var id = await RegistradaPor(_pedro);

        var corrigida = await Corrigir(Diana, id);

        corrigida.Sucesso.Should().BeTrue(corrigida.Mensagem);
        _c.Consultas.Itens.Single().VersaoEscritaPor.Should().Be(Diana.Id);
    }

    [Fact]
    public async Task Producao_nao_corrige_a_de_outro()
    {
        var id = await RegistradaPor(_pedro);
        var salvamentos = _c.Unidade.Salvamentos;

        var corrigida = await Corrigir(_paula, id);

        corrigida.Erro.Should().Be(TipoErro.Validacao);
        corrigida.Mensagem.Should().Be(ConsultasDoProcessoOpcoes.SoAutorOuDiretoria);
        _c.Unidade.Salvamentos.Should().Be(salvamentos);
        _c.Consultas.Itens.Single().Texto.Should().Be("Concluso para sentença.");
        var evento = _c.Auditoria.Eventos.Should().ContainSingle().Subject;
        evento.Evento.Should().Be(EventosDeSeguranca.AcessoNegado);
        evento.Entidade.Should().Be("ProcessoConsulta");
        evento.EntidadeId.Should().Be(id);
        JsonSerializer.Serialize(evento.Dados).Should().Be("{\"requisicao\":\"CorrigirConsultaDoProcesso\",\"resposta\":\"validacao\"}");
    }

    [Fact]
    public async Task Versao_vista_diferente_e_conflito()
    {
        var id = await RegistradaPor(_pedro);
        (await Corrigir(Diana, id, texto: "Primeira correção.")).Sucesso.Should().BeTrue();
        var salvamentos = _c.Unidade.Salvamentos;

        var corrigida = await Corrigir(_pedro, id, versaoVista: 1, texto: "Correção atrasada.");

        corrigida.Erro.Should().Be(TipoErro.Conflito);
        corrigida.Mensagem.Should().Be(ConsultasDoProcessoOpcoes.Alterada);
        _c.Unidade.Salvamentos.Should().Be(salvamentos);
        _c.Consultas.Itens.Single().Texto.Should().Be("Primeira correção.");
    }

    [Fact]
    public async Task Gravacao_concorrente_e_conflito()
    {
        var id = await RegistradaPor(_pedro);
        _c.Unidade.Falha = new ExcecaoDeConcorrencia("O registro foi alterado por outra pessoa.");

        var corrigida = await Corrigir(_pedro, id);

        corrigida.Erro.Should().Be(TipoErro.Conflito);
        corrigida.Mensagem.Should().Be(ConsultasDoProcessoOpcoes.Alterada);
    }

    [Fact]
    public async Task Versao_copiada_duas_vezes_e_conflito()
    {
        var id = await RegistradaPor(_pedro);
        _c.Unidade.Falha = new ExcecaoDeConflito("duplicado", restricao: "ix_processos_consultas_versoes_consulta_id_numero");

        var corrigida = await Corrigir(_pedro, id);

        corrigida.Erro.Should().Be(TipoErro.Conflito);
        corrigida.Mensagem.Should().Be(ConsultasDoProcessoOpcoes.Alterada);
    }

    [Fact]
    public async Task Correcao_sem_mudanca_devolve_false()
    {
        var id = await RegistradaPor(_pedro);
        var salvamentos = _c.Unidade.Salvamentos;

        var corrigida = await Corrigir(_pedro, id, texto: " Concluso para sentença. ");

        corrigida.Sucesso.Should().BeTrue(corrigida.Mensagem);
        corrigida.Valor.Should().BeFalse();
        _c.Unidade.Salvamentos.Should().Be(salvamentos);
    }

    [Fact]
    public async Task Lista_marca_PodeCorrigir_por_ator()
    {
        var doPedro = await RegistradaPor(_pedro);
        var daDiana = await RegistradaPor(Diana);

        var paraPedro = (await Listar(_pedro)).Valor!.Itens.ToDictionary(c => c.Id, c => c.PodeCorrigir);
        var paraDiana = (await Listar(Diana)).Valor!.Itens.ToDictionary(c => c.Id, c => c.PodeCorrigir);

        paraPedro.Should().BeEquivalentTo(new Dictionary<Guid, bool> { [doPedro] = true, [daDiana] = false });
        paraDiana.Should().BeEquivalentTo(new Dictionary<Guid, bool> { [doPedro] = true, [daDiana] = true });
    }

    [Fact]
    public async Task Lista_corta_em_10_sem_Todas()
    {
        for (var i = 0; i < 12; i++)
            (await Registrar(_pedro, consultadaEm: Consulta.AddDays(-i))).Sucesso.Should().BeTrue();

        var primeiras = (await Listar(_pedro)).Valor!;
        var todas = (await Listar(_pedro, todas: true)).Valor!;

        primeiras.Itens.Should().HaveCount(ConsultasDoProcessoOpcoes.Primeiras);
        primeiras.Total.Should().Be(12);
        todas.Itens.Should().HaveCount(12);
    }

    [Fact]
    public async Task Versoes_da_consulta()
    {
        var id = await RegistradaPor(_pedro, "Primeira.");
        (await Corrigir(Diana, id, texto: "Segunda.")).Sucesso.Should().BeTrue();

        var versoes = await Versoes(_paula, id);

        versoes.Sucesso.Should().BeTrue(versoes.Mensagem);
        versoes.Valor!.Should().ContainSingle().Which.Texto.Should().Be("Primeira.");
    }

    [Fact]
    public void Leituras_registram_o_acesso()
    {
        var processo = Guid.CreateVersion7();
        var consulta = Guid.CreateVersion7();
        IConsultaAuditavel listar = new ListarConsultasDoProcesso(processo, Todas: true);
        IConsultaAuditavel versoes = new ListarVersoesDaConsulta(consulta);

        listar.TipoRecurso.Should().Be("ProcessoConsulta");
        listar.Acao.Should().Be(AcaoDeAcesso.Listou);
        listar.RecursoId.Should().BeNull();
        listar.Detalhe.Should().Be($"{{\"ProcessoId\":\"{processo}\",\"Todas\":true}}");
        versoes.TipoRecurso.Should().Be("ProcessoConsultaVersao");
        versoes.Acao.Should().Be(AcaoDeAcesso.Listou);
        versoes.RecursoId.Should().BeNull();
        versoes.Detalhe.Should().Be($"{{\"ConsultaId\":\"{consulta}\"}}");
    }
}
