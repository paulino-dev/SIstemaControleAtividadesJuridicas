using System.Reflection;
using AtividadesJuridicas.Application.Agenda;
using AtividadesJuridicas.Application.Atividades;
using AtividadesJuridicas.Application.Cadastros;
using AtividadesJuridicas.Application.Comum;
using AtividadesJuridicas.Application.Identidade;
using AtividadesJuridicas.Application.Relatorios;
using AtividadesJuridicas.Application.Relatorios.Cliente;
using AtividadesJuridicas.Application.Solicitacoes;
using AtividadesJuridicas.Domain.Agenda;
using AtividadesJuridicas.Domain.Atividades;
using AtividadesJuridicas.Domain.Auditoria;
using AtividadesJuridicas.Domain.Cadastros;
using AtividadesJuridicas.Domain.Identidade;
using AtividadesJuridicas.Domain.Solicitacoes;
using AtividadesJuridicas.Infrastructure.Persistencia;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace AtividadesJuridicas.IntegrationTests;

/// <summary>
/// A leitura do relatório do cliente no banco, de ponta a ponta pelos casos de uso (spec do relatório do cliente,
/// seções 4 a 6). Novembro de 2026 no fuso do escritório: [01/11 03:00 UTC, 01/12 03:00 UTC).
/// </summary>
[Collection(ColecaoBanco.Nome)]
public class RelatorioDoClienteTests(BancoFixture banco) : TesteComBanco(banco)
{
    private static readonly DateOnly De = new(2026, 11, 1);
    private static readonly DateOnly Ate = new(2026, 11, 30);
    private static readonly DateTime Antes = new(2026, 10, 10, 12, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime Dentro = new(2026, 11, 10, 12, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime Depois = new(2026, 12, 5, 12, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime Emissao = new(2026, 12, 14, 15, 0, 0, DateTimeKind.Utc);
    private const string Cnj = "1234567-85.2024.8.02.0001";

    private readonly RelogioDeTeste _relogio = new(Antes);
    private Guid _diana, _pedro, _area, _ana, _bruno;

    protected override void ConfigurarServicos(IServiceCollection servicos)
    {
        servicos.RemoveAll<IRelogio>();
        servicos.AddSingleton<IRelogio>(_relogio);
    }

    public override async Task InitializeAsync()
    {
        await base.InitializeAsync();
        _diana = await IdDoAdminAsync();
        var producao = await IdDoPerfilAsync(TipoPerfil.Producao);
        _pedro = (await ExecutarAsync(_diana, new CriarUsuario("Pedro", "pedro@x.com", "senha-do-pedro", producao, null))).Valor;
        _area = (await ExecutarAsync(_diana, new SalvarAreaAtuacao(null, "Trabalhista"))).Valor;
        _ana = await ClienteAsync("Ana Beatriz Moura", "285.741.963-55");
        _bruno = await ClienteAsync("Bruno Souza", "529.982.247-25");
    }

    private async Task<Guid> ClienteAsync(string nome, string cpf)
    {
        var criado = await ExecutarAsync(_diana, new SalvarClientePessoaFisica(
            null, new DadosDoClienteEntrada(nome, null, null, new EnderecoEntrada(), null), cpf, null, null));
        criado.Sucesso.Should().BeTrue(criado.Mensagem);
        return criado.Valor;
    }

    private async Task<T> Em<T>(DateTime instante, Func<Task<T>> acao)
    {
        _relogio.AgoraUtc = instante;
        return await acao();
    }

    private Task<Guid> AtividadeAsync(DateTime criadaEm, string titulo, Guid? cliente = null, Guid? processo = null,
        string descricao = "Descrição.") =>
        Em(criadaEm, async () =>
        {
            var criada = await ExecutarAsync(_diana, new SalvarAtividade(
                null, titulo, descricao, new DateOnly(2027, 6, 15), cliente ?? _ana, processo, null, 1, false));
            criada.Sucesso.Should().BeTrue(criada.Mensagem);
            return criada.Valor;
        });

    private Task CancelarAsync(DateTime quando, Guid atividade, string motivo = "Desistência.") =>
        Em(quando, async () =>
        {
            var cancelada = await ExecutarAsync(_diana, new CancelarAtividade(atividade, motivo));
            cancelada.Sucesso.Should().BeTrue(cancelada.Mensagem);
            return 0;
        });

    private Task<Guid> ProcessoAsync(DateTime criadoEm, string titulo, string? cnj, params Guid[] clientes) =>
        Em(criadoEm, async () =>
        {
            var criado = await ExecutarAsync(_diana, new SalvarProcesso(
                null, new DadosDoProcessoEntrada(cnj, titulo, _area, null, null, "Empresa X", null, null, null),
                [.. clientes.Select(c => new ClienteDoProcessoEntrada(c, PoloProcessual.Ativo))]));
            criado.Sucesso.Should().BeTrue(criado.Mensagem);
            return criado.Valor;
        });

    private Task DefinirClientesAsync(DateTime quando, Guid processo, string titulo, string? cnj, params Guid[] clientes) =>
        Em(quando, async () =>
        {
            var salvo = await ExecutarAsync(_diana, new SalvarProcesso(
                processo, new DadosDoProcessoEntrada(cnj, titulo, _area, null, null, "Empresa X", null, null, null),
                [.. clientes.Select(c => new ClienteDoProcessoEntrada(c, PoloProcessual.Ativo))]));
            salvo.Sucesso.Should().BeTrue(salvo.Mensagem);
            return 0;
        });

    private Task<Guid> EventoAsync(DateTime inicio, string titulo, Guid? cliente = null, Guid? processo = null,
        Guid? atividade = null, TipoEvento tipo = TipoEvento.Audiencia) =>
        Em(Antes, async () =>
        {
            var criado = await ExecutarAsync(_diana, new SalvarEvento(
                null, titulo, null, null, tipo, inicio, 60, cliente, processo, atividade, [_pedro]));
            criado.Sucesso.Should().BeTrue(criado.Mensagem);
            return criado.Valor!.Id;
        });

    private Task<Guid> SolicitacaoAsync(DateTime abertaEm, Guid cliente, string descricao = "Preciso de uma certidão.") =>
        Em(abertaEm, async () =>
        {
            var solicitante = await EmEscopoAsync(_diana, sp => UsuariosDeClienteDeTeste.GravarAsync(
                sp, cliente, "Carla " + Guid.NewGuid().ToString("N")[..6], Guid.NewGuid().ToString("N")[..8] + "@x.com"));
            return await EmEscopoAsync(solicitante, async sp =>
            {
                var solicitacao = SolicitacaoDoCliente.Abrir(cliente, solicitante, descricao, UrgenciaDaSolicitacao.Alta);
                sp.GetRequiredService<ISolicitacaoRepositorio>().Adicionar(solicitacao);
                await sp.GetRequiredService<IUnidadeDeTrabalho>().SalvarAsync(default);
                return solicitacao.Id;
            });
        });

    private Task<Relatorio> RelatorioAsync(
        VersaoDoRelatorioDoCliente versao = VersaoDoRelatorioDoCliente.Interna, Guid? cliente = null, DateOnly? de = null,
        DateOnly? ate = null) =>
        Em(Emissao, async () =>
        {
            var resultado = await ExecutarAsync(_diana, new ObterRelatorioDoCliente(cliente ?? _ana, de ?? De, ate ?? Ate, versao));
            resultado.Sucesso.Should().BeTrue(resultado.Mensagem);
            return resultado.Valor!;
        });

    private static List<string?> Coluna(Relatorio relatorio, string tabela, string coluna)
    {
        var t = relatorio.Tabelas.Single(x => x.Titulo == tabela);
        var i = t.Colunas.Select(c => c.Titulo).ToList().IndexOf(coluna);
        i.Should().BeGreaterThanOrEqualTo(0, $"a coluna \"{coluna}\" existe em \"{tabela}\"");
        return [.. t.Grupos.SelectMany(g => g.Linhas).Select(l => FormatacaoDeRelatorio.Texto(l[i], t.Colunas[i]))];
    }

    private static string TodoOTexto(Relatorio relatorio) =>
        string.Join("\n", relatorio.Cabecalho.Select(c => c.Valor)
            .Concat(relatorio.Tabelas.SelectMany(t => t.Grupos.SelectMany(g => g.Linhas.SelectMany(l => l.Select(c => c switch
            {
                CelulaDeTexto x => x.Valor ?? "",
                _ => c.ToString(),
            })))))
            .Append(relatorio.EmitidoPor ?? ""));

    [Fact]
    public async Task Diretoria_gera_e_os_dois_registros_de_acesso_ficam_gravados()
    {
        var concluida = await AtividadeAsync(Antes, "Contestação");
        await CancelarAsync(Dentro, concluida);

        var relatorio = await RelatorioAsync(VersaoDoRelatorioDoCliente.ParaOCliente);
        var arquivo = await Em(Emissao, () => ExecutarAsync(_diana, new BaixarRelatorioDoCliente(_ana, "2026-11-01", "2026-11-30", "cliente", "excel")));

        Coluna(relatorio, "Atividades", "Título").Should().Equal("Contestação");
        Coluna(relatorio, "Atividades", "Situação em 30/11/2026").Should().Equal("Cancelada");
        relatorio.Cabecalho[1].Valor.Should().Be("***.741.963-**");
        arquivo.Sucesso.Should().BeTrue(arquivo.Mensagem);
        await using (var conteudo = arquivo.Valor!.Conteudo) conteudo.Length.Should().BeGreaterThan(0);
        arquivo.Valor.NomeArquivo.Should().Be("relatorio-cliente-2026-11-01-a-2026-11-30-para-o-cliente-ana-beatriz-moura.xlsx");

        var acessos = await EmEscopoAsync(null, sp => sp.GetRequiredService<AppDbContext>().RegistrosAcesso.AsNoTracking()
            .Where(a => a.TipoRecurso == "RelatorioDoCliente").OrderBy(a => a.DataHora).ThenBy(a => a.Id).ToListAsync());
        acessos.Select(a => (a.Acao, a.RecursoId, a.UsuarioId)).Should().Equal(
            (AcaoDeAcesso.Visualizou, _ana, _diana), (AcaoDeAcesso.Baixou, _ana, _diana));
        acessos[0].Detalhe.Should().Be("{\"de\":\"2026-11-01\",\"ate\":\"2026-11-30\",\"versao\":\"cliente\"}");
        acessos[1].Detalhe.Should().Be(
            "{\"de\":\"2026-11-01\",\"ate\":\"2026-11-30\",\"versao\":\"cliente\",\"formato\":\"excel\"}");
    }

    [Fact]
    public async Task Producao_recebe_acesso_negado()
    {
        var resultado = await Em(Emissao, () => ExecutarAsync(_pedro, new ObterRelatorioDoCliente(
            _ana, De, Ate, VersaoDoRelatorioDoCliente.Interna)));

        resultado.Erro.Should().Be(TipoErro.AcessoNegado);
    }

    [Fact]
    public async Task Leitura_nao_traz_descricao_direcionamento_nem_motivo()
    {
        foreach (var tipo in typeof(DadosDoRelatorioDoCliente).Assembly.GetTypes()
                     .Where(t => t.Namespace == typeof(DadosDoRelatorioDoCliente).Namespace && t.Name.EndsWith("Lida")))
            tipo.GetProperties(BindingFlags.Public | BindingFlags.Instance).Select(p => p.Name)
                .Should().NotContain(["Descricao", "Direcionamento", "Motivo"], tipo.Name);

        var atividade = await AtividadeAsync(Dentro, "Com descrição", descricao: "SENTINELA-DESCRICAO");
        await Em(Dentro.AddHours(1), async () => (await ExecutarAsync(_diana, new DefinirResponsaveisDaAtividade(
            atividade, [new ResponsavelEntrada(_pedro, "SENTINELA-DIRECIONAMENTO")], _diana))).Sucesso.Should().BeTrue());
        await CancelarAsync(Dentro.AddHours(2), atividade, "SENTINELA-MOTIVO");

        var texto = TodoOTexto(await RelatorioAsync());

        texto.Should().Contain("Com descrição").And.Contain("Pedro");
        texto.Should().NotContain("SENTINELA-DESCRICAO").And.NotContain("SENTINELA-DIRECIONAMENTO").And.NotContain("SENTINELA-MOTIVO");
    }

    [Fact]
    public async Task Filtro_previo_nao_perde_caso_nenhum()
    {
        var casos = new Dictionary<string, Guid>
        {
            ["criada antes e aberta"] = await AtividadeAsync(Antes, "criada antes e aberta"),
            ["criada dentro"] = await AtividadeAsync(Dentro, "criada dentro"),
            ["cancelada antes"] = await AtividadeAsync(Antes, "cancelada antes"),
            ["cancelada dentro"] = await AtividadeAsync(Antes, "cancelada dentro"),
            ["cancelada depois"] = await AtividadeAsync(Antes, "cancelada depois"),
            ["criada depois"] = await AtividadeAsync(Depois, "criada depois"),
            ["reativada dentro"] = await AtividadeAsync(Antes, "reativada dentro"),
        };
        await CancelarAsync(Antes.AddDays(1), casos["cancelada antes"]);
        await CancelarAsync(Dentro, casos["cancelada dentro"]);
        await CancelarAsync(Depois, casos["cancelada depois"]);
        await CancelarAsync(Antes.AddDays(1), casos["reativada dentro"]);
        await Em(Dentro, async () => (await ExecutarAsync(_diana, new ReativarAtividade(
            casos["reativada dentro"], new DateOnly(2027, 1, 10), "Voltou.", null))).Sucesso.Should().BeTrue());
        var deOutroCliente = await AtividadeAsync(Dentro, "de outro cliente", _bruno);

        var titulos = Coluna(await RelatorioAsync(), "Atividades", "Título");

        // O esperado pela função pura, sobre todas as atividades do cliente, com o histórico inteiro.
        var inicio = new DateTime(2026, 11, 1, 3, 0, 0, DateTimeKind.Utc);
        var fim = new DateTime(2026, 12, 1, 3, 0, 0, DateTimeKind.Utc);
        var historicos = await EmEscopoAsync(null, async sp => (await sp.GetRequiredService<AppDbContext>()
                .Set<AtividadeHistoricoStatus>().AsNoTracking().ToListAsync())
            .GroupBy(h => h.AtividadeId)
            .ToDictionary(g => g.Key, g => (IReadOnlyList<TransicaoLida>)[.. g.Select(h => new TransicaoLida(h.DataHora, h.Ordem, h.StatusNovo))]));
        var esperados = casos.Where(c => AtividadeNoPeriodo.Avaliar(historicos[c.Value], inicio, fim).Entra).Select(c => c.Key);

        titulos.Should().BeEquivalentTo(esperados);
        titulos.Should().BeEquivalentTo(["criada antes e aberta", "criada dentro", "cancelada dentro", "cancelada depois", "reativada dentro"]);
        titulos.Should().NotContain("de outro cliente");
        historicos.Should().ContainKey(deOutroCliente);
    }

    [Fact]
    public async Task Transicao_as_02h59_UTC_do_dia_De_conta_como_antes()
    {
        var atividade = await AtividadeAsync(Antes, "Cancelada na véspera");
        await CancelarAsync(new DateTime(2026, 11, 1, 2, 59, 0, DateTimeKind.Utc), atividade);
        var noInicio = await AtividadeAsync(Antes, "Cancelada no primeiro minuto");
        await CancelarAsync(new DateTime(2026, 11, 1, 3, 0, 0, DateTimeKind.Utc), noInicio);

        Coluna(await RelatorioAsync(), "Atividades", "Título").Should().Equal("Cancelada no primeiro minuto");
    }

    [Fact]
    public async Task Atividade_evento_e_solicitacao_excluidos_nao_entram()
    {
        var atividade = await AtividadeAsync(Dentro, "Excluída");
        var evento = await EventoAsync(Dentro, "Evento excluído", cliente: _ana);
        var solicitacao = await SolicitacaoAsync(Dentro, _ana);
        await AtividadeAsync(Dentro, "Viva");
        await EventoAsync(Dentro, "Evento vivo", cliente: _ana);

        (await ExecutarAsync(_diana, new ExcluirAtividade(atividade))).Sucesso.Should().BeTrue();
        (await ExecutarAsync(_diana, new ExcluirEvento(evento))).Sucesso.Should().BeTrue();
        await EmEscopoAsync(null, sp => sp.GetRequiredService<AppDbContext>().Database.ExecuteSqlAsync(
            $"UPDATE solicitacoes_do_cliente SET excluido_em = {Emissao} WHERE id = {solicitacao}"));

        var relatorio = await RelatorioAsync();

        Coluna(relatorio, "Atividades", "Título").Should().Equal("Viva");
        Coluna(relatorio, "Audiências e reuniões", "Título").Should().Equal("Evento vivo");
        Coluna(relatorio, "Solicitações", "Pedido").Should().BeEmpty();
    }

    [Fact]
    public async Task Vinculo_mais_antigo_conta_com_vinculo_removido()
    {
        var processo = await ProcessoAsync(Antes, "Reclamação trabalhista", Cnj, _ana);
        await DefinirClientesAsync(Antes.AddDays(1), processo, "Reclamação trabalhista", Cnj, _bruno);
        await DefinirClientesAsync(Depois, processo, "Reclamação trabalhista", Cnj, _ana, _bruno);
        var recente = await ProcessoAsync(Depois, "Processo novo", null, _ana);

        var relatorio = await RelatorioAsync();

        Coluna(relatorio, "Processos", "Título").Should().Equal("Reclamação trabalhista");
        Coluna(relatorio, "Processos", "Número").Should().Equal(Cnj);
        Coluna(relatorio, "Processos", "Polo do cliente").Should().Equal("Ativo");
        Coluna(relatorio, "Processos", "Parte contrária").Should().Equal("Empresa X");
        Coluna(relatorio, "Processos", "Área").Should().Equal("Trabalhista");
        recente.Should().NotBeEmpty();
    }

    [Fact]
    public async Task Evento_sem_cliente_em_processo_de_dois_clientes()
    {
        var processo = await ProcessoAsync(Antes, "Ação conjunta", null, _ana, _bruno);
        await EventoAsync(Dentro, "Audiência conjunta", processo: processo);
        await EventoAsync(Dentro, "Reunião só do Bruno", cliente: _bruno, processo: processo, tipo: TipoEvento.Reuniao);
        await EventoAsync(Dentro, "Prazo do processo", processo: processo, tipo: TipoEvento.Prazo);

        Coluna(await RelatorioAsync(), "Audiências e reuniões", "Título").Should().Equal("Audiência conjunta");
        Coluna(await RelatorioAsync(cliente: _bruno), "Audiências e reuniões", "Título")
            .Should().Equal("Audiência conjunta", "Reunião só do Bruno");
    }

    [Fact]
    public async Task Evento_so_com_atividade_do_cliente_entra()
    {
        var atividade = await AtividadeAsync(Dentro, "Preparar audiência");
        await EventoAsync(Dentro, "Audiência da atividade", atividade: atividade);
        await EventoAsync(Emissao.AddDays(3), "Próxima audiência", cliente: _ana);

        var relatorio = await RelatorioAsync();

        Coluna(relatorio, "Audiências e reuniões", "Título").Should().Equal("Audiência da atividade");
        Coluna(relatorio, "Audiências e reuniões", "Atividade").Should().Equal("Preparar audiência");
        Coluna(relatorio, "Audiências e reuniões", "Participantes").Should().Equal("Diana Diretora, Pedro");
        Coluna(relatorio, "Próximos compromissos", "Título").Should().Equal("Próxima audiência");
    }

    [Fact]
    public async Task Ultima_consulta_corrigida_traz_a_versao_vigente_e_quem_escreveu()
    {
        var processo = await ProcessoAsync(Antes, "Reclamação trabalhista", Cnj, _ana);
        await Em(Dentro, async () => (await ExecutarAsync(_diana, new RegistrarConsultaDoProcesso(
            processo, Antes.AddDays(5), new DateOnly(2026, 10, 1), "Primeira consulta."))).Sucesso.Should().BeTrue());
        // O Pedro registra a consulta do período; a Diana a corrige depois do fim. Vale o texto vigente, com quem o
        // escreveu (a Diana), e não o autor da consulta (o Pedro).
        var vigente = await Em(Dentro, async () => (await ExecutarAsync(_pedro, new RegistrarConsultaDoProcesso(
            processo, Dentro, new DateOnly(2026, 11, 5), "Audiência marcada."))).Valor);
        vigente.Should().NotBeEmpty();
        await Em(Emissao.AddHours(-2), async () => (await ExecutarAsync(_diana, new CorrigirConsultaDoProcesso(
            vigente, 1, Dentro, new DateOnly(2026, 11, 5), "Audiência remarcada para março."))).Valor.Should().BeTrue());
        await Em(Emissao, async () => (await ExecutarAsync(_diana, new RegistrarConsultaDoProcesso(
            processo, Emissao.AddHours(-1), null, "Depois do fim."))).Sucesso.Should().BeTrue());

        var relatorio = await RelatorioAsync();

        Coluna(relatorio, "Última consulta dos processos", "Andamento encontrado").Should().Equal("Audiência remarcada para março.");
        Coluna(relatorio, "Última consulta dos processos", "Texto escrito por").Should().Equal("Diana Diretora");
        Coluna(relatorio, "Última consulta dos processos", "Última movimentação no tribunal").Should().Equal("05/11/2026");
    }

    [Fact]
    public async Task Solicitacao_de_outro_cliente_nao_entra()
    {
        await SolicitacaoAsync(Dentro, _ana, "Da Ana.");
        await SolicitacaoAsync(Dentro, _bruno, "Do Bruno.");
        await SolicitacaoAsync(Depois, _ana, "Depois do fim.");

        var relatorio = await RelatorioAsync(VersaoDoRelatorioDoCliente.ParaOCliente);

        Coluna(relatorio, "Solicitações", "Pedido").Should().Equal("Da Ana.");
        Coluna(relatorio, "Solicitações", "Urgência").Should().Equal("Alta");
        Coluna(relatorio, "Solicitações", "Situação em 30/11/2026").Should().Equal("Aguardando análise");
    }
}
