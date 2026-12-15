using AtividadesJuridicas.Application.Atividades;
using AtividadesJuridicas.Application.Comum;
using AtividadesJuridicas.Domain.Atividades;
using AtividadesJuridicas.Domain.Auditoria;
using AtividadesJuridicas.Domain.Cadastros;
using AtividadesJuridicas.Domain.Identidade;

namespace AtividadesJuridicas.UnitTests.Application;

public class CalendarioDeAtividadesTests
{
    private static readonly DateOnly De = new(2026, 10, 1);
    private static readonly DateOnly Ate = new(2026, 11, 1);
    private static readonly DateOnly Dia = new(2026, 10, 20);

    private readonly Cenario _c = new();
    private readonly Usuario _davi, _pedro, _paula, _ester, _cliente;
    private readonly AreaAtuacao _trabalhista = AreaAtuacao.Criar("Trabalhista");
    private readonly AreaAtuacao _civel = AreaAtuacao.Criar("Cível");

    public CalendarioDeAtividadesTests()
    {
        _davi = _c.NovoUsuario("Davi Diretor", "davi@x.com", _c.PerfilDiretor);
        _pedro = _c.NovoUsuario("Pedro", "pedro@x.com", _c.PerfilProducao);
        _paula = _c.NovoUsuario("Paula", "paula@x.com", _c.PerfilProducao);
        _ester = _c.NovoUsuario("Ester", "ester@x.com", _c.PerfilProducao);
        _cliente = _c.NovoUsuarioDeCliente("Maria", "maria@x.com", _c.NovoCliente());
        _c.Areas.Itens.AddRange([_trabalhista, _civel]);
    }

    private Usuario Diana => _c.Diretor;

    private Task<Resultado<IReadOnlyList<AtividadeNoCalendario>>> Listar(Usuario? ator, ListarAtividadesDoCalendario consulta) =>
        new ListarAtividadesDoCalendarioManipulador(_c.Como(ator), _c.Atividades, _c.Calendario)
            .ManipularAsync(consulta, default);

    private async Task<IReadOnlyList<AtividadeNoCalendario>> ListarOk(Usuario ator, ListarAtividadesDoCalendario consulta)
    {
        var resultado = await Listar(ator, consulta);
        resultado.Sucesso.Should().BeTrue(resultado.Mensagem);
        return resultado.Valor!;
    }

    private static ListarAtividadesDoCalendario Consulta(
        IReadOnlyList<Guid>? pessoas = null, bool semResponsavel = false, Guid? area = null, bool semArea = false,
        bool encerradas = false) =>
        new(De, Ate, area, semArea, pessoas, semResponsavel, encerradas);

    private PessoaDaAtividade Pessoa(Usuario usuario) =>
        new(usuario.Id, _c.Perfis.Itens.First(p => p.Id == usuario.PerfilId).Tipo, usuario.Ativo);

    /// <summary>Uma atividade direto no repositório, com os responsáveis e o revisor pedidos.</summary>
    private Atividade Nova(
        string titulo, DateOnly? entrega = null, Guid? area = null, Usuario? revisor = null, params Usuario[] responsaveis)
    {
        var atividade = Atividade.Criar(
            new DadosDaAtividade(titulo, "Descrição.", entrega ?? Dia, 1),
            VinculoDaAtividade.Criar(null, null, area), TipoAutor.Usuario, Diana.Id, _c.Relogio.AgoraUtc);
        if (responsaveis.Length > 0)
            atividade.DefinirResponsaveis(
                [.. responsaveis.Select(r => new ResponsavelInformado(Pessoa(r), null))],
                revisor is null ? null : Pessoa(revisor), _c.Relogio.AgoraUtc, Diana.Id);
        _c.Atividades.Adicionar(atividade);
        return atividade;
    }

    private Atividade NovaSemData(string titulo)
    {
        var atividade = Atividade.Criar(
            new DadosDaAtividade(titulo, "Descrição.", null, 1),
            VinculoDaAtividade.Criar(null, null, null), TipoAutor.Usuario, Diana.Id, _c.Relogio.AgoraUtc);
        _c.Atividades.Adicionar(atividade);
        return atividade;
    }

    private Atividade Concluida(string titulo, DateOnly? entrega = null)
    {
        var atividade = Nova(titulo, entrega, revisor: Diana, responsaveis: _pedro);
        atividade.ConcluirParte(Pessoa(_pedro), _c.Relogio.AgoraUtc);
        atividade.Aprovar(Pessoa(Diana), _c.Relogio.AgoraUtc);
        return atividade;
    }

    private Atividade Suspensa(string titulo, DateOnly? entrega = null)
    {
        var atividade = Nova(titulo, entrega, revisor: Diana, responsaveis: _pedro);
        atividade.Suspender("Cliente pediu para aguardar", _c.Relogio.AgoraUtc, Diana.Id);
        return atividade;
    }

    private Atividade Cancelada(string titulo, DateOnly? entrega = null)
    {
        var atividade = Nova(titulo, entrega, revisor: Diana, responsaveis: _pedro);
        atividade.Cancelar("O cliente desistiu", _c.Relogio.AgoraUtc, Diana.Id);
        return atividade;
    }

    private static string[] Titulos(IEnumerable<AtividadeNoCalendario> itens) => [.. itens.Select(i => i.Titulo)];

    [Fact]
    public async Task Cliente_e_usuario_ausente_recebem_acesso_negado()
    {
        foreach (var ator in new[] { _cliente, null })
        {
            var resultado = await Listar(ator, Consulta());
            resultado.Erro.Should().Be(TipoErro.AcessoNegado);
            resultado.Mensagem.Should().Be("Acesso negado.");
        }
    }

    [Theory]
    [InlineData(0, "Período inválido.")]
    [InlineData(-1, "Período inválido.")]
    [InlineData(93, "O período deve ter no máximo 92 dias.")]
    public async Task Periodo_invalido(int dias, string mensagem)
    {
        var resultado = await Listar(Diana, new ListarAtividadesDoCalendario(De, De.AddDays(dias)));

        resultado.Erro.Should().Be(TipoErro.Validacao);
        resultado.Mensagem.Should().Be(mensagem);
    }

    [Fact]
    public async Task Periodo_de_92_dias_e_aceito()
    {
        var resultado = await Listar(Diana, new ListarAtividadesDoCalendario(De, De.AddDays(92)));

        resultado.Sucesso.Should().BeTrue(resultado.Mensagem);
    }

    [Fact]
    public async Task Area_invalida()
    {
        var vazia = await Listar(Diana, Consulta(area: Guid.Empty));
        vazia.Erro.Should().Be(TipoErro.Validacao);
        vazia.Mensagem.Should().Be("Área de atuação inválida.");

        var asDuas = await Listar(Diana, Consulta(area: _trabalhista.Id, semArea: true));
        asDuas.Erro.Should().Be(TipoErro.Validacao);
        asDuas.Mensagem.Should().Be("Escolha uma área ou 'Sem área', não as duas.");
    }

    public static TheoryData<Guid[]?, bool> PessoasSemNinguem => new()
    {
        { [Guid.Empty], false },
        { [], false },
        { null, true },
    };

    [Theory]
    [MemberData(nameof(PessoasSemNinguem))]
    public async Task Pessoas_invalidas_da_diretoria(Guid[]? pessoas, bool semResponsavel)
    {
        var resultado = await Listar(Diana, Consulta(pessoas, semResponsavel));

        resultado.Erro.Should().Be(TipoErro.Validacao);
        resultado.Mensagem.Should().Be("Marque ao menos uma pessoa.");
    }

    [Fact]
    public async Task Mais_de_500_pessoas_e_invalido()
    {
        var resultado = await Listar(Diana, Consulta([.. Enumerable.Range(0, 501).Select(_ => Guid.NewGuid())]));

        resultado.Erro.Should().Be(TipoErro.Validacao);
        resultado.Mensagem.Should().Be("Marque no máximo 500 pessoas.");
    }

    [Fact]
    public async Task Pessoas_repetidas_contam_uma_vez()
    {
        var resultado = await Listar(Diana, Consulta([.. Enumerable.Repeat(_pedro.Id, 501)]));

        resultado.Sucesso.Should().BeTrue(resultado.Mensagem);
    }

    [Fact]
    public async Task Producao_tem_pessoas_ignoradas_e_ve_so_as_suas()
    {
        Nova("Do Pedro", revisor: Diana, responsaveis: _pedro);
        Nova("Da Ester", revisor: Diana, responsaveis: _ester);
        Nova("Sem ninguém");

        foreach (var consulta in new[] { Consulta([]), Consulta([_ester.Id]), Consulta(semResponsavel: true) })
            Titulos(await ListarOk(_pedro, consulta)).Should().Equal("Do Pedro");
    }

    [Fact]
    public async Task Diretoria_filtra_por_responsavel_ou_revisor_com_inclusao()
    {
        Nova("A", revisor: Diana, responsaveis: _pedro);
        Nova("B", revisor: _davi, responsaveis: _ester);
        Nova("C", revisor: _davi, responsaveis: [_pedro, _ester]);

        Titulos(await ListarOk(Diana, Consulta([_pedro.Id]))).Should().Equal("A", "C");
        Titulos(await ListarOk(Diana, Consulta([_davi.Id]))).Should().Equal("B", "C");
        Titulos(await ListarOk(Diana, Consulta([_pedro.Id, _paula.Id]))).Should().Equal("A", "C");
        Titulos(await ListarOk(Diana, Consulta())).Should().Equal("A", "B", "C");
    }

    [Fact]
    public async Task Sem_responsavel_sozinho_e_combinado()
    {
        Nova("A", revisor: Diana, responsaveis: _pedro);
        Nova("B", revisor: _davi, responsaveis: _ester);
        Nova("C", revisor: _davi, responsaveis: [_pedro, _ester]);
        Nova("D");

        Titulos(await ListarOk(Diana, Consulta([], semResponsavel: true))).Should().Equal("D");
        Titulos(await ListarOk(Diana, Consulta([_pedro.Id], semResponsavel: true))).Should().Equal("A", "C", "D");
    }

    [Fact]
    public async Task So_em_aberto_por_padrao()
    {
        Nova("Aberta", revisor: Diana, responsaveis: _pedro);
        Concluida("Concluída");
        Suspensa("Suspensa");
        Cancelada("Cancelada");

        Titulos(await ListarOk(Diana, Consulta())).Should().Equal("Aberta");
        Titulos(await ListarOk(Diana, Consulta(encerradas: true)))
            .Should().Equal("Aberta", "Concluída", "Suspensa", "Cancelada");
    }

    [Fact]
    public async Task Area_e_sem_area()
    {
        Nova("Trabalhista", area: _trabalhista.Id);
        Nova("Cível", area: _civel.Id);
        Nova("Nenhuma");

        Titulos(await ListarOk(Diana, Consulta(area: _trabalhista.Id))).Should().Equal("Trabalhista");
        Titulos(await ListarOk(Diana, Consulta(semArea: true))).Should().Equal("Nenhuma");
        Titulos(await ListarOk(Diana, Consulta())).Should().Equal("Cível", "Nenhuma", "Trabalhista");
    }

    [Fact]
    public async Task Fora_do_periodo_e_sem_data_ficam_de_fora()
    {
        Nova("No primeiro dia", De);
        Nova("No último dia", Ate.AddDays(-1));
        Nova("No dia seguinte", Ate);
        Nova("Antes", De.AddDays(-1));
        NovaSemData("Sem data");

        Titulos(await ListarOk(Diana, Consulta())).Should().Equal("No primeiro dia", "No último dia");
    }

    [Fact]
    public async Task Somente_revisao()
    {
        var a = Nova("A", revisor: Diana, responsaveis: _pedro);
        Nova("Diana responsável", revisor: Diana, responsaveis: [Diana, _pedro]);

        var daDiana = await ListarOk(Diana, Consulta([Diana.Id]));
        daDiana.Single(i => i.Titulo == "A").SomenteRevisao.Should().BeTrue();
        daDiana.Single(i => i.Titulo == "Diana responsável").SomenteRevisao.Should().BeFalse();

        (await ListarOk(Diana, Consulta())).Should().OnlyContain(i => !i.SomenteRevisao);
        (await ListarOk(Diana, Consulta([Diana.Id, _pedro.Id]))).Single(i => i.Id == a.Id).SomenteRevisao.Should().BeFalse();
    }

    [Fact]
    public async Task Ordem_dentro_do_dia()
    {
        Nova("beta");
        Nova("Álvaro");
        Concluida("alfa");
        Suspensa("Zeta");
        Cancelada("omega");
        Nova("Dia anterior", Dia.AddDays(-1));

        Titulos(await ListarOk(Diana, Consulta(encerradas: true)))
            .Should().Equal("Dia anterior", "Álvaro", "beta", "alfa", "Zeta", "omega");
    }

    [Fact]
    public async Task Atrasada_pela_regra_da_7()
    {
        var ontem = _c.Calendario.Hoje.AddDays(-1);
        Nova("Aberta", ontem, revisor: Diana, responsaveis: _pedro);
        Suspensa("Suspensa", ontem);
        Nova("Hoje", _c.Calendario.Hoje);

        var itens = await ListarOk(Diana, Consulta(encerradas: true));

        itens.Single(i => i.Titulo == "Aberta").Atrasada.Should().BeTrue();
        itens.Single(i => i.Titulo == "Suspensa").Atrasada.Should().BeFalse();
        itens.Single(i => i.Titulo == "Hoje").Atrasada.Should().BeFalse();
    }

    [Fact]
    public async Task Nomes_do_resultado()
    {
        Nova("A", area: _trabalhista.Id, revisor: _davi, responsaveis: [_pedro, _ester]);

        var item = (await ListarOk(Diana, Consulta())).Single();

        item.AreaNome.Should().Be("Trabalhista");
        item.Responsaveis.Should().Equal("Ester", "Pedro");
        item.RevisorNome.Should().Be("Davi Diretor");
        item.DataEntrega.Should().Be(Dia);
        item.Status.Should().Be(StatusAtividade.EmAndamento);
    }

    [Fact]
    public void Detalhe_da_auditoria()
    {
        var poucas = Consulta([_pedro.Id], semResponsavel: true, area: _trabalhista.Id);
        poucas.TipoRecurso.Should().Be("Atividade");
        poucas.Acao.Should().Be(AcaoDeAcesso.Listou);
        poucas.Detalhe.Should().Be(
            "{\"De\":\"2026-10-01\",\"Ate\":\"2026-11-01\",\"AreaAtuacaoId\":\"" + _trabalhista.Id
            + "\",\"SemArea\":false,\"IncluirEncerradasESuspensas\":false,\"SemResponsavel\":true,\"PessoaIds\":[\""
            + _pedro.Id + "\"]}");

        var quarentaEUma = Consulta([.. Enumerable.Range(0, 41).Select(_ => Guid.NewGuid())]);
        quarentaEUma.Detalhe.Should().Contain("\"PessoasQuantidade\":41").And.NotContain("PessoaIds");

        var quarenta = Consulta([.. Enumerable.Range(0, 40).Select(_ => Guid.NewGuid())]);
        quarenta.Detalhe.Should().Contain("\"PessoaIds\":[").And.EndWith("]}");
        quarenta.Detalhe!.Length.Should().BeLessThan(2000);

        Consulta([.. Enumerable.Range(0, 500).Select(_ => Guid.NewGuid())]).Detalhe!.Length.Should().BeLessThan(2000);
    }
}
