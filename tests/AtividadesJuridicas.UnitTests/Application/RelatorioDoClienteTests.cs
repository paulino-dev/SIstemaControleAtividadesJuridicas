using AtividadesJuridicas.Application.Comum;
using AtividadesJuridicas.Application.Relatorios;
using AtividadesJuridicas.Application.Relatorios.Cliente;
using AtividadesJuridicas.Domain.Atividades;
using AtividadesJuridicas.Domain.Auditoria;
using AtividadesJuridicas.Domain.Cadastros;
using AtividadesJuridicas.Domain.Identidade;
using static AtividadesJuridicas.UnitTests.Application.DadosDeRelatorioComSentinelas;

namespace AtividadesJuridicas.UnitTests.Application;

/// <summary>Dados crus fixos; guarda o período que a leitura recebeu.</summary>
public sealed class DadosDoRelatorioDoClienteFalso : IDadosDoRelatorioDoCliente
{
    public ClienteLido? Cliente { get; set; } = DadosDeRelatorioComSentinelas.Cliente();
    public DadosDoRelatorioDoCliente? Dados { get; set; }
    public (DateTime Inicio, DateTime Fim)? Lido { get; private set; }

    public Task<ClienteLido?> ObterClienteAsync(Guid clienteId, CancellationToken ct) =>
        Task.FromResult(Cliente?.Id == clienteId ? Cliente : null);

    public Task<DadosDoRelatorioDoCliente> LerAsync(ClienteLido cliente, DateTime inicioUtc, DateTime fimUtc, CancellationToken ct)
    {
        Lido = (inicioUtc, fimUtc);
        return Task.FromResult(Dados ?? DadosDeRelatorioComSentinelas.Dados(cliente: cliente));
    }
}

/// <summary>Os casos de uso do relatório do cliente: acesso, validação, limite e registro (spec, seção 6).</summary>
public class RelatorioDoClienteTests
{
    private readonly Cenario _c = new();
    private readonly DadosDoRelatorioDoClienteFalso _dados = new();
    private readonly GeradorDeRelatorioFalso _gerador = new();
    private readonly Usuario _pedro;

    public RelatorioDoClienteTests()
    {
        _pedro = _c.NovoUsuario("Pedro", "pedro@x.com", _c.PerfilProducao);
        _c.Calendario.Hoje = new DateOnly(2026, 12, 14);
        _c.Relogio.AgoraUtc = Agora;
    }

    private Usuario Diana => _c.Diretor;

    private Task<Resultado<Relatorio>> Obter(
        Usuario? ator, DateOnly? de = null, DateOnly? ate = null,
        VersaoDoRelatorioDoCliente versao = VersaoDoRelatorioDoCliente.ParaOCliente, Guid? cliente = null) =>
        new ObterRelatorioDoClienteManipulador(_c.Como(ator), _dados, _c.Calendario, _c.Relogio)
            .ManipularAsync(new ObterRelatorioDoCliente(cliente ?? ClienteId, de ?? De, ate ?? Ate, versao), default);

    private Task<Resultado<ArquivoParaBaixar>> Baixar(
        Usuario? ator, string? de = "2026-11-01", string? ate = "2026-11-30", string? versao = "cliente",
        string? formato = "pdf", Guid? cliente = null) =>
        new BaixarRelatorioDoClienteManipulador(_c.Como(ator), _dados, _c.Calendario, _c.Relogio, _gerador)
            .ManipularAsync(new BaixarRelatorioDoCliente(cliente ?? ClienteId, de, ate, versao, formato), default);

    [Fact]
    public async Task Producao_e_cliente_recebem_acesso_negado()
    {
        var usuarioDoCliente = _c.NovoUsuarioDeCliente("Carla", "carla@x.com", _c.NovoCliente());

        foreach (var ator in new[] { _pedro, usuarioDoCliente, null })
        {
            (await Obter(ator)).Erro.Should().Be(TipoErro.AcessoNegado);
            (await Baixar(ator)).Erro.Should().Be(TipoErro.AcessoNegado);
        }

        _dados.Lido.Should().BeNull();
        _gerador.Chamadas.Should().Be(0);
    }

    [Fact]
    public async Task Cliente_inexistente_responde_nao_encontrado()
    {
        var resultado = await Obter(Diana, cliente: Guid.NewGuid());
        var download = await Baixar(Diana, cliente: Guid.NewGuid());

        resultado.Erro.Should().Be(TipoErro.NaoEncontrado);
        resultado.Mensagem.Should().Be("Cliente não encontrado.");
        download.Erro.Should().Be(TipoErro.NaoEncontrado);
    }

    public static TheoryData<DateOnly?, DateOnly?, string> PeriodosInvalidos => new()
    {
        { null, new DateOnly(2026, 11, 30), "Informe o início e o fim do período." },
        { new DateOnly(2026, 11, 1), null, "Informe o início e o fim do período." },
        { new DateOnly(2026, 12, 2), new DateOnly(2026, 12, 1), "O início do período não pode ser depois do fim." },
        { new DateOnly(2026, 12, 1), new DateOnly(2026, 12, 15), "O fim do período não pode ser depois de hoje." },
        { new DateOnly(1999, 12, 31), new DateOnly(2026, 11, 30), "Informe um período a partir de 2000." },
    };

    [Theory]
    [MemberData(nameof(PeriodosInvalidos))]
    public async Task Validacoes_do_periodo(DateOnly? de, DateOnly? ate, string mensagem)
    {
        var resultado = await new ObterRelatorioDoClienteManipulador(_c.Como(Diana), _dados, _c.Calendario, _c.Relogio)
            .ManipularAsync(new ObterRelatorioDoCliente(ClienteId, de, ate, VersaoDoRelatorioDoCliente.ParaOCliente), default);

        resultado.Erro.Should().Be(TipoErro.Validacao);
        resultado.Mensagem.Should().Be(mensagem);
        _dados.Lido.Should().BeNull();
    }

    [Fact]
    public async Task Versao_fora_do_enum_e_invalida()
    {
        var resultado = await Obter(Diana, versao: (VersaoDoRelatorioDoCliente)9);

        resultado.Erro.Should().Be(TipoErro.Validacao);
        resultado.Mensagem.Should().Be("Versão inválida.");
    }

    [Fact]
    public async Task Periodo_de_um_dia_e_valido_e_vai_de_um_inicio_de_dia_ao_seguinte()
    {
        var hoje = _c.Calendario.Hoje;

        var resultado = await Obter(Diana, hoje, hoje);

        resultado.Sucesso.Should().BeTrue(resultado.Mensagem);
        _dados.Lido.Should().Be((_c.Calendario.InicioDoDiaEmUtc(hoje), _c.Calendario.InicioDoDiaEmUtc(hoje.AddDays(1))));
        _dados.Lido!.Value.Inicio.Should().Be(new DateTime(2026, 12, 14, 3, 0, 0, DateTimeKind.Utc));
    }

    [Fact]
    public async Task Baixar_entrega_o_mesmo_relatorio_do_resumo_ao_gerador()
    {
        _dados.Dados = Completo();

        var resumo = (await Obter(Diana, versao: VersaoDoRelatorioDoCliente.Interna)).Valor!;
        var arquivo = await Baixar(Diana, versao: "interna", formato: "excel");

        arquivo.Sucesso.Should().BeTrue(arquivo.Mensagem);
        _gerador.Formato.Should().Be(FormatoDeRelatorio.Excel);
        _gerador.Ultimo.Should().BeEquivalentTo(resumo);
        arquivo.Valor!.NomeArquivo.Should().Be("relatorio-cliente-2026-11-01-a-2026-11-30-interno-ana-beatriz-moura.xlsx");
    }

    [Fact]
    public async Task Nome_do_arquivo_saneado()
    {
        _dados.Cliente = DadosDeRelatorioComSentinelas.Cliente("Ana / Beatriz: Ltda. 🙂");

        (await Obter(Diana)).Valor!.NomeDoArquivo.Should().Be(
            "relatorio-cliente-2026-11-01-a-2026-11-30-para-o-cliente-ana-beatriz-ltda");
    }

    [Fact]
    public async Task Nome_muito_longo_corta_so_o_nome()
    {
        _dados.Cliente = DadosDeRelatorioComSentinelas.Cliente(new string('x', 120));

        var nome = (await Obter(Diana)).Valor!.NomeDoArquivo;

        nome.Should().StartWith("relatorio-cliente-2026-11-01-a-2026-11-30-para-o-cliente-xxx");
        nome.Length.Should().Be(RelatorioLimites.NomeDeArquivoMaximo);
    }

    [Fact]
    public async Task Download_sem_acesso_com_parametros_invalidos_da_acesso_negado()
    {
        (await Baixar(_pedro, de: "lixo", versao: "outra", formato: "doc")).Erro.Should().Be(TipoErro.AcessoNegado);
    }

    [Theory]
    [InlineData(null, "2026-11-30", "cliente", "pdf", "Informe o início e o fim do período.")]
    [InlineData("2026-13-01", "2026-11-30", "cliente", "pdf", "Informe o início e o fim do período.")]
    [InlineData("2026-11-01", "30/11/2026", "cliente", "pdf", "Informe o início e o fim do período.")]
    [InlineData("2026-11-01", "2026-11-30", "outra", "pdf", "Versão inválida.")]
    [InlineData("2026-11-01", "2026-11-30", null, "pdf", "Versão inválida.")]
    [InlineData("2026-11-01", "2026-11-30", "cliente", "doc", "Formato inválido. Use pdf ou excel.")]
    [InlineData("2026-12-01", "2026-11-30", "cliente", "pdf", "O início do período não pode ser depois do fim.")]
    public async Task Download_com_textos_invalidos(string? de, string? ate, string? versao, string? formato, string mensagem)
    {
        var resultado = await Baixar(Diana, de, ate, versao, formato);

        resultado.Erro.Should().Be(TipoErro.Validacao);
        resultado.Mensagem.Should().Be(mensagem);
        _gerador.Chamadas.Should().Be(0);
    }

    [Fact]
    public async Task Mais_de_5000_linhas_pede_periodo_menor()
    {
        AtividadeLida[] Atividades(int quantas) =>
            [.. Enumerable.Range(0, quantas).Select(i => Atividade($"A{i}", Transicoes((Dentro, StatusAtividade.Criada))))];

        _dados.Dados = Dados(Atividades(5001));
        var resumo = await Obter(Diana);
        var download = await Baixar(Diana);

        resumo.Erro.Should().Be(TipoErro.Validacao);
        resumo.Mensagem.Should().Be("O relatório passou de 5.000 linhas. Escolha um período menor.");
        download.Mensagem.Should().Be("O relatório passou de 5.000 linhas. Escolha um período menor.");
        _gerador.Chamadas.Should().Be(0);

        _dados.Dados = Dados(Atividades(4999), solicitacoes: [Solicitacao("Uma.", Dentro)]);
        (await Obter(Diana)).Sucesso.Should().BeTrue("5.000 linhas, somando as tabelas, ainda passam");
    }

    [Fact]
    public void Registros_de_acesso()
    {
        var resumo = new ObterRelatorioDoCliente(ClienteId, De, Ate, VersaoDoRelatorioDoCliente.Interna);
        var download = new BaixarRelatorioDoCliente(ClienteId, "2026-11-01", new string('9', 50), "cliente", "pdf");

        resumo.TipoRecurso.Should().Be("RelatorioDoCliente");
        resumo.Acao.Should().Be(AcaoDeAcesso.Visualizou);
        resumo.RecursoId.Should().Be(ClienteId);
        resumo.Detalhe.Should().Be("{\"de\":\"2026-11-01\",\"ate\":\"2026-11-30\",\"versao\":\"interna\"}");

        download.TipoRecurso.Should().Be("RelatorioDoCliente");
        download.Acao.Should().Be(AcaoDeAcesso.Baixou);
        download.RecursoId.Should().Be(ClienteId);
        download.Detalhe.Should().Be(
            $"{{\"de\":\"2026-11-01\",\"ate\":\"{new string('9', 20)}\",\"versao\":\"cliente\",\"formato\":\"pdf\"}}");
    }

    [Fact]
    public async Task Versao_do_cliente_emite_sem_nome()
    {
        var paraOCliente = (await Obter(Diana)).Valor!;
        var interna = (await Obter(Diana, versao: VersaoDoRelatorioDoCliente.Interna)).Valor!;

        paraOCliente.EmitidoPor.Should().BeNull();
        interna.EmitidoPor.Should().Be("Diana Diretora");
        interna.EmitidoEm.Should().Be(new DateTime(2026, 12, 14, 12, 0, 0));
    }
}
