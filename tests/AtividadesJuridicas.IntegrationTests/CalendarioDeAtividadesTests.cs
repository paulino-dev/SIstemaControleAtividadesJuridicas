using AtividadesJuridicas.Application.Atividades;
using AtividadesJuridicas.Application.Cadastros;
using AtividadesJuridicas.Application.Identidade;
using AtividadesJuridicas.Domain.Atividades;
using AtividadesJuridicas.Domain.Cadastros;
using AtividadesJuridicas.Domain.Identidade;
using AtividadesJuridicas.Infrastructure.Persistencia;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace AtividadesJuridicas.IntegrationTests;

[Collection(ColecaoBanco.Nome)]
public class CalendarioDeAtividadesTests(BancoFixture banco) : TesteComBanco(banco)
{
    private static readonly DateOnly De = new(2090, 10, 1);
    private static readonly DateOnly Ate = new(2090, 11, 1);
    private static readonly DateOnly Dia = new(2090, 10, 20);
    private static readonly DateOnly Hoje = new(2090, 10, 10);

    private Guid _diana, _davi, _pedro, _paula, _ester, _maria, _trabalhista;

    public override async Task InitializeAsync()
    {
        await base.InitializeAsync();
        _diana = await IdDoAdminAsync();
        _davi = await NovoUsuarioAsync("Davi Diretor", "davi@x.com", TipoPerfil.Diretoria);
        _pedro = await NovoUsuarioAsync("Pedro", "pedro@x.com", TipoPerfil.Producao);
        _paula = await NovoUsuarioAsync("Paula", "paula@x.com", TipoPerfil.Producao);
        _ester = await NovoUsuarioAsync("Ester", "ester@x.com", TipoPerfil.Producao);
        _trabalhista = (await ExecutarAsync(_diana, new SalvarAreaAtuacao(null, "Trabalhista"))).Valor;
        _maria = (await ExecutarAsync(_diana, new SalvarClientePessoaFisica(
            null, new DadosDoClienteEntrada("Maria Silva", null, null, new EnderecoEntrada(), null), "529.982.247-25", null, null))).Valor;
    }

    private async Task<Guid> NovoUsuarioAsync(string nome, string email, TipoPerfil tipo)
    {
        var perfil = await IdDoPerfilAsync(tipo);
        var criado = await ExecutarAsync(_diana, new CriarUsuario(nome, email, "senha-do-" + nome[..3].ToLowerInvariant(), perfil, null));
        criado.Sucesso.Should().BeTrue(criado.Mensagem);
        return criado.Valor;
    }

    private async Task<Guid> CriarAsync(string titulo, DateOnly? entrega = null, Guid? area = null, Guid? cliente = null,
        bool semData = false)
    {
        var criada = await ExecutarAsync(_diana, new SalvarAtividade(
            null, titulo, "Descrição.", semData ? null : entrega ?? Dia, cliente, null, area, 1, false));
        criada.Sucesso.Should().BeTrue(criada.Mensagem);
        return criada.Valor;
    }

    private async Task DirecionarAsync(Guid id, Guid revisor, params Guid[] responsaveis)
    {
        var definido = await ExecutarAsync(_diana, new DefinirResponsaveisDaAtividade(
            id, [.. responsaveis.Select(r => new ResponsavelEntrada(r, null))], revisor));
        definido.Sucesso.Should().BeTrue(definido.Mensagem);
    }

    private async Task<Guid> DirecionadaAsync(string titulo, DateOnly? entrega = null, Guid? revisor = null, params Guid[] responsaveis)
    {
        var id = await CriarAsync(titulo, entrega);
        await DirecionarAsync(id, revisor ?? _diana, responsaveis.Length > 0 ? responsaveis : [_pedro]);
        return id;
    }

    private Task<IReadOnlyList<AtividadeNoCalendario>> NoRepositorioAsync(
        IReadOnlyCollection<Guid>? pessoas = null, bool semResponsavel = false, Guid? area = null, bool semArea = false,
        bool encerradas = false, DateOnly? de = null, DateOnly? ate = null, DateOnly? hoje = null) =>
        EmEscopoAsync(null, sp => sp.GetRequiredService<IAtividadeRepositorio>().ListarDoCalendarioAsync(
            new FiltroDoCalendario(de ?? De, ate ?? Ate, area, semArea, pessoas, semResponsavel, null, encerradas, hoje ?? Hoje),
            default));

    private static IEnumerable<string> Titulos(IEnumerable<AtividadeNoCalendario> itens) =>
        itens.Select(i => i.Titulo).Order(StringComparer.Ordinal);

    [Fact]
    public async Task Periodo_semiaberto()
    {
        await CriarAsync("No primeiro dia", De);
        await CriarAsync("No último dia", Ate.AddDays(-1));
        await CriarAsync("No dia seguinte", Ate);

        Titulos(await NoRepositorioAsync()).Should().Equal("No primeiro dia", "No último dia");
    }

    [Fact]
    public async Task Mes_em_semanas_inteiras_e_semana_que_cruza_meses()
    {
        await CriarAsync("30 de setembro", new DateOnly(2090, 9, 30));
        await CriarAsync("31 de dezembro", new DateOnly(2090, 12, 31));
        await CriarAsync("2 de janeiro", new DateOnly(2091, 1, 2));
        await CriarAsync("9 de janeiro", new DateOnly(2091, 1, 9));

        Titulos(await NoRepositorioAsync(de: new DateOnly(2090, 9, 25), ate: new DateOnly(2090, 11, 6)))
            .Should().Equal("30 de setembro");
        Titulos(await NoRepositorioAsync(de: new DateOnly(2090, 12, 26), ate: new DateOnly(2091, 1, 2).AddDays(1)))
            .Should().Equal("2 de janeiro", "31 de dezembro");
    }

    [Fact]
    public async Task Sem_data_fica_de_fora()
    {
        await CriarAsync("Sem data", semData: true);

        (await NoRepositorioAsync(encerradas: true)).Should().BeEmpty();
    }

    [Fact]
    public async Task Em_aberto_por_padrao_e_encerradas_com_a_caixa()
    {
        await DirecionadaAsync("Aberta");
        var concluida = await DirecionadaAsync("Concluída");
        (await ExecutarAsync(_pedro, new ConcluirMinhaParte(concluida))).Sucesso.Should().BeTrue();
        (await ExecutarAsync(_diana, new AprovarAtividade(concluida))).Sucesso.Should().BeTrue();
        var suspensa = await DirecionadaAsync("Suspensa");
        (await ExecutarAsync(_diana, new SuspenderAtividade(suspensa, "Cliente pediu para aguardar"))).Sucesso.Should().BeTrue();
        var cancelada = await DirecionadaAsync("Cancelada");
        (await ExecutarAsync(_diana, new CancelarAtividade(cancelada, "O cliente desistiu"))).Sucesso.Should().BeTrue();

        Titulos(await NoRepositorioAsync()).Should().Equal("Aberta");
        Titulos(await NoRepositorioAsync(encerradas: true)).Should().Equal("Aberta", "Cancelada", "Concluída", "Suspensa");
    }

    [Fact]
    public async Task Area_sem_area_e_todas()
    {
        await CriarAsync("Trabalhista", area: _trabalhista);
        await CriarAsync("Nenhuma");

        Titulos(await NoRepositorioAsync(area: _trabalhista)).Should().Equal("Trabalhista");
        Titulos(await NoRepositorioAsync(semArea: true)).Should().Equal("Nenhuma");
        Titulos(await NoRepositorioAsync()).Should().Equal("Nenhuma", "Trabalhista");
    }

    [Fact]
    public async Task Pessoas_por_inclusao_e_sem_responsavel()
    {
        await DirecionadaAsync("A", revisor: _diana, responsaveis: _pedro);
        await DirecionadaAsync("B", revisor: _davi, responsaveis: _ester);
        await DirecionadaAsync("C", revisor: _davi, responsaveis: [_pedro, _ester]);
        await CriarAsync("D");

        Titulos(await NoRepositorioAsync([_pedro])).Should().Equal("A", "C");
        Titulos(await NoRepositorioAsync([_davi])).Should().Equal("B", "C");
        Titulos(await NoRepositorioAsync([_pedro, _paula])).Should().Equal("A", "C");
        Titulos(await NoRepositorioAsync([], semResponsavel: true)).Should().Equal("D");
        Titulos(await NoRepositorioAsync([_pedro], semResponsavel: true)).Should().Equal("A", "C", "D");
        Titulos(await NoRepositorioAsync()).Should().Equal("A", "B", "C", "D");
    }

    [Fact]
    public async Task Responsavel_removido_nao_conta()
    {
        var c = await DirecionadaAsync("C", revisor: _davi, responsaveis: [_pedro, _ester]);
        await DirecionarAsync(c, _davi, _pedro);

        (await NoRepositorioAsync([_ester])).Should().BeEmpty();
        Titulos(await NoRepositorioAsync([_pedro])).Should().Equal("C");
    }

    [Fact]
    public async Task Pessoa_inativa_continua_filtravel()
    {
        await DirecionadaAsync("Da Paula", responsaveis: _paula);
        (await ExecutarAsync(_diana, new DefinirAtivoUsuario(_paula, false))).Sucesso.Should().BeTrue();

        Titulos(await NoRepositorioAsync([_paula])).Should().Equal("Da Paula");
    }

    [Fact]
    public async Task Excluida_fica_de_fora()
    {
        var id = await CriarAsync("Excluída");
        (await ExecutarAsync(_diana, new ExcluirAtividade(id))).Sucesso.Should().BeTrue();

        (await NoRepositorioAsync()).Should().BeEmpty();
    }

    [Fact]
    public async Task Producao_ve_so_as_suas()
    {
        await DirecionadaAsync("Do Pedro", responsaveis: _pedro);
        await DirecionadaAsync("Da Ester", responsaveis: _ester);

        var resultado = await ExecutarAsync(_pedro, new ListarAtividadesDoCalendario(De, Ate, PessoaIds: [_ester]));

        resultado.Sucesso.Should().BeTrue(resultado.Mensagem);
        Titulos(resultado.Valor!).Should().Equal("Do Pedro");
    }

    [Fact]
    public async Task Atrasada_com_hoje_fixo()
    {
        var ontem = Hoje.AddDays(-1);
        await DirecionadaAsync("Aberta", ontem);
        var suspensa = await DirecionadaAsync("Suspensa", ontem);
        (await ExecutarAsync(_diana, new SuspenderAtividade(suspensa, "Cliente pediu para aguardar"))).Sucesso.Should().BeTrue();

        var itens = await NoRepositorioAsync(encerradas: true);

        itens.Single(i => i.Titulo == "Aberta").Atrasada.Should().BeTrue();
        itens.Single(i => i.Titulo == "Suspensa").Atrasada.Should().BeFalse();
    }

    [Fact]
    public async Task Somente_revisao()
    {
        await DirecionadaAsync("A", revisor: _diana, responsaveis: _pedro);

        (await NoRepositorioAsync([_diana])).Single().SomenteRevisao.Should().BeTrue();
        (await NoRepositorioAsync([_diana, _pedro])).Single().SomenteRevisao.Should().BeFalse();
        (await NoRepositorioAsync()).Single().SomenteRevisao.Should().BeFalse();
    }

    [Fact]
    public async Task Nomes_de_excluidos_continuam()
    {
        var id = await CriarAsync("Da Maria", area: _trabalhista, cliente: _maria);
        await DirecionarAsync(id, _davi, _pedro, _ester);
        await EmEscopoAsync(_diana, async sp =>
        {
            var db = sp.GetRequiredService<AppDbContext>();
            (await db.Clientes.SingleAsync(c => c.Id == _maria)).MarcarExcluido(DateTime.UtcNow, _diana);
            (await db.AreasAtuacao.SingleAsync(a => a.Id == _trabalhista)).MarcarExcluido(DateTime.UtcNow, _diana);
            (await db.Usuarios.SingleAsync(u => u.Id == _davi)).MarcarExcluido(DateTime.UtcNow, _diana);
            await db.SaveChangesAsync();
            return 0;
        });

        var item = (await NoRepositorioAsync()).Single();

        item.ClienteNome.Should().Be("Maria Silva");
        item.AreaNome.Should().Be("Trabalhista");
        item.RevisorNome.Should().Be("Davi Diretor");
        item.Responsaveis.Should().Equal("Ester", "Pedro");
        item.DataEntrega.Should().Be(Dia);
        item.Status.Should().Be(StatusAtividade.EmAndamento);
    }
}
