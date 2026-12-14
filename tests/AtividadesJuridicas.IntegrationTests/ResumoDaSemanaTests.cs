using AtividadesJuridicas.Application.Agenda;
using AtividadesJuridicas.Application.Cadastros;
using AtividadesJuridicas.Application.Comum;
using AtividadesJuridicas.Application.Identidade;
using AtividadesJuridicas.Domain.Agenda;
using AtividadesJuridicas.Domain.Cadastros;
using AtividadesJuridicas.Domain.Identidade;
using AtividadesJuridicas.Infrastructure.Persistencia;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace AtividadesJuridicas.IntegrationTests;

/// <summary>
/// O resumo da semana contra o banco, com o relógio parado e o calendário real (America/Sao_Paulo). Relógio padrão:
/// quarta, 16/12/2026, 13:00 UTC (10:00 de lá); a semana vai de 14 a 20/12 e acaba em 21/12, 03:00 UTC.
/// </summary>
[Collection(ColecaoBanco.Nome)]
public class ResumoDaSemanaTests(BancoFixture banco) : TesteComBanco(banco)
{
    private static readonly DateTime Agora = new(2026, 12, 16, 13, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime FimDaSemana = new(2026, 12, 21, 3, 0, 0, DateTimeKind.Utc);

    private readonly RelogioDeTeste _relogio = new(Agora);
    private Guid _diana, _pedro, _paula, _ana;

    protected override void ConfigurarServicos(IServiceCollection servicos)
    {
        servicos.RemoveAll<IRelogio>();
        servicos.AddSingleton<IRelogio>(_relogio);
    }

    public override async Task InitializeAsync()
    {
        await base.InitializeAsync();
        _diana = await IdDoAdminAsync();
        _pedro = await NovoUsuarioAsync("Pedro", "pedro@x.com", TipoPerfil.Producao);
        _paula = await NovoUsuarioAsync("Paula", "paula@x.com", TipoPerfil.Producao);
        _ana = await NovoUsuarioAsync("Ana Souza", "ana@x.com", TipoPerfil.Producao);
    }

    private async Task<Guid> NovoUsuarioAsync(string nome, string email, TipoPerfil tipo)
    {
        var perfil = await IdDoPerfilAsync(tipo);
        var criado = await ExecutarAsync(_diana, new CriarUsuario(nome, email, "senha-do-" + nome[..3].ToLowerInvariant(), perfil, null));
        criado.Sucesso.Should().BeTrue(criado.Mensagem);
        return criado.Valor;
    }

    private async Task<Guid> CriarAsync(
        Guid quem, TipoEvento tipo, DateTime inicio, int minutos = 60, string titulo = "Audiência de instrução",
        string? local = null, Guid? processo = null, params Guid[] participantes)
    {
        var criado = await ExecutarAsync(quem, new SalvarEvento(
            null, titulo, null, local, tipo, inicio, minutos, null, processo, null, participantes));
        criado.Sucesso.Should().BeTrue(criado.Mensagem);
        return criado.Valor!.Id;
    }

    private async Task<ResumoDaSemana> ResumoAsync(Guid quem)
    {
        var resultado = await ExecutarAsync(quem, new ObterResumoDaSemana());
        resultado.Sucesso.Should().BeTrue(resultado.Mensagem);
        return resultado.Valor!;
    }

    private Task<int> ExecutarSqlAsync(FormattableString sql) =>
        EmEscopoAsync(null, sp => sp.GetRequiredService<AppDbContext>().Database.ExecuteSqlInterpolatedAsync(sql));

    private async Task<Guid> ProcessoAsync(string titulo)
    {
        var area = (await ExecutarAsync(_diana, new SalvarAreaAtuacao(null, "Cível " + titulo))).Valor;
        var cliente = (await ExecutarAsync(_diana, new SalvarClientePessoaFisica(
            null, new DadosDoClienteEntrada("Maria Silva", null, null, new EnderecoEntrada(), null), "529.982.247-25", null, null))).Valor;
        var processo = await ExecutarAsync(_diana, new SalvarProcesso(
            null, new DadosDoProcessoEntrada(null, titulo, area, null, null, null, null, null, null),
            [new ClienteDoProcessoEntrada(cliente, PoloProcessual.Ativo)]));
        processo.Sucesso.Should().BeTrue(processo.Mensagem);
        return processo.Valor;
    }

    [Fact]
    public async Task Conta_so_o_que_comeca_de_agora_ate_o_fim_do_domingo()
    {
        // Contam: a que começa agora, a reunião de domingo 23:30 de lá e o evento de três dias que começa nesta semana.
        await CriarAsync(_diana, TipoEvento.Audiencia, Agora);
        await CriarAsync(_diana, TipoEvento.Reuniao, FimDaSemana.AddMinutes(-30));
        await CriarAsync(_diana, TipoEvento.Reuniao, new DateTime(2026, 12, 17, 12, 0, 0, DateTimeKind.Utc), minutos: 3 * 24 * 60);
        // Não contam.
        await CriarAsync(_diana, TipoEvento.Audiencia, Agora.AddMinutes(-1), minutos: 120);
        await CriarAsync(_diana, TipoEvento.Audiencia, FimDaSemana);
        await CriarAsync(_diana, TipoEvento.Reuniao, new DateTime(2026, 12, 22, 13, 0, 0, DateTimeKind.Utc));
        await CriarAsync(_diana, TipoEvento.Reuniao, new DateTime(2026, 12, 12, 13, 0, 0, DateTimeKind.Utc), minutos: 7 * 24 * 60);
        await CriarAsync(_diana, TipoEvento.Prazo, Agora.AddHours(1));
        await CriarAsync(_diana, TipoEvento.Outro, Agora.AddHours(1));
        var excluido = await CriarAsync(_diana, TipoEvento.Audiencia, Agora.AddHours(2));
        var versao = (await ExecutarAsync(_diana, new ObterEvento(excluido))).Valor!.Versao;
        (await ExecutarAsync(_diana, new ExcluirEvento(excluido, versao))).Sucesso.Should().BeTrue();

        var resumo = await ResumoAsync(_diana);

        resumo.Audiencias.Should().Be(1);
        resumo.Reunioes.Should().Be(2);
        resumo.Segunda.Should().Be(new DateOnly(2026, 12, 14));
        resumo.Hoje.Should().Be(new DateOnly(2026, 12, 16));
    }

    [Fact]
    public async Task Limite_do_fuso_segunda_02h30_utc_e_domingo_23h30_em_Sao_Paulo()
    {
        _relogio.AgoraUtc = new DateTime(2026, 12, 21, 2, 0, 0, DateTimeKind.Utc);
        await CriarAsync(_diana, TipoEvento.Reuniao, new DateTime(2026, 12, 21, 2, 30, 0, DateTimeKind.Utc));
        await CriarAsync(_diana, TipoEvento.Reuniao, new DateTime(2026, 12, 21, 3, 30, 0, DateTimeKind.Utc));

        var resumo = await ResumoAsync(_diana);

        resumo.Hoje.Should().Be(new DateOnly(2026, 12, 20));
        resumo.Segunda.Should().Be(new DateOnly(2026, 12, 14));
        resumo.Reunioes.Should().Be(1);
    }

    [Fact]
    public async Task Producao_conta_o_que_criou_e_onde_participa_e_diretoria_tudo()
    {
        await CriarAsync(_pedro, TipoEvento.Audiencia, Agora.AddHours(1));
        await CriarAsync(_diana, TipoEvento.Audiencia, Agora.AddHours(2), participantes: [_pedro]);
        await CriarAsync(_paula, TipoEvento.Audiencia, Agora.AddHours(3));

        (await ResumoAsync(_pedro)).Audiencias.Should().Be(2);
        (await ResumoAsync(_paula)).Audiencias.Should().Be(1);
        (await ResumoAsync(_diana)).Audiencias.Should().Be(3);
    }

    [Fact]
    public async Task Producao_nao_recebe_a_proxima_audiencia_de_outra_pessoa_e_recebe_a_sua()
    {
        await CriarAsync(_paula, TipoEvento.Audiencia, Agora.AddHours(1), titulo: "Da Paula");
        var dele = await CriarAsync(_pedro, TipoEvento.Audiencia, Agora.AddDays(10), titulo: "Do Pedro");

        (await ResumoAsync(_pedro)).ProximaAudiencia!.Id.Should().Be(dele);
    }

    [Fact]
    public async Task Participacao_retirada_tira_a_proxima_audiencia_de_quem_nao_criou()
    {
        var id = await CriarAsync(_diana, TipoEvento.Audiencia, Agora.AddHours(1), participantes: [_pedro]);
        (await ResumoAsync(_pedro)).ProximaAudiencia!.Id.Should().Be(id);

        var versao = (await ExecutarAsync(_diana, new ObterEvento(id))).Valor!.Versao;
        (await ExecutarAsync(_diana, new SalvarEvento(
            id, "Audiência de instrução", null, null, TipoEvento.Audiencia, Agora.AddHours(1), 60, null, null, null,
            [_diana], versao))).Sucesso.Should().BeTrue();

        (await ResumoAsync(_pedro)).ProximaAudiencia.Should().BeNull();
    }

    [Fact]
    public async Task Diretoria_recebe_a_proxima_audiencia_de_qualquer_pessoa()
    {
        var da = await CriarAsync(_paula, TipoEvento.Audiencia, Agora.AddHours(1));
        await CriarAsync(_diana, TipoEvento.Audiencia, Agora.AddHours(2));

        (await ResumoAsync(_diana)).ProximaAudiencia!.Id.Should().Be(da);
    }

    [Fact]
    public async Task Proxima_audiencia_traz_local_titulo_participantes_em_ordem_e_processo_vivo()
    {
        var processo = await ProcessoAsync("Ação de cobrança");
        await CriarAsync(_diana, TipoEvento.Reuniao, Agora.AddMinutes(30));
        var id = await CriarAsync(
            _pedro, TipoEvento.Audiencia, Agora.AddDays(8), titulo: "Audiência de conciliação",
            local: "Fórum Central, sala 3", processo: processo, participantes: [_paula, _ana]);

        var proxima = (await ResumoAsync(_diana)).ProximaAudiencia!;

        proxima.Id.Should().Be(id);
        proxima.Titulo.Should().Be("Audiência de conciliação");
        proxima.InicioEm.Should().Be(Agora.AddDays(8));
        proxima.Local.Should().Be("Fórum Central, sala 3");
        proxima.ProcessoTitulo.Should().Be("Ação de cobrança");
        proxima.Participantes.Should().Equal("Ana Souza", "Paula", "Pedro");
    }

    [Fact]
    public async Task Processo_excluido_vem_nulo_na_proxima_audiencia()
    {
        var processo = await ProcessoAsync("Ação de cobrança");
        await CriarAsync(_diana, TipoEvento.Audiencia, Agora.AddHours(1), processo: processo);
        await ExecutarSqlAsync($"UPDATE processos SET excluido_em = {Agora} WHERE id = {processo}");

        (await ResumoAsync(_diana)).ProximaAudiencia!.ProcessoTitulo.Should().BeNull();
    }

    [Fact]
    public async Task Empate_de_inicio_fica_com_o_menor_id()
    {
        var a = await CriarAsync(_diana, TipoEvento.Audiencia, Agora.AddHours(1));
        var b = await CriarAsync(_diana, TipoEvento.Audiencia, Agora.AddHours(1));

        (await ResumoAsync(_diana)).ProximaAudiencia!.Id.Should().Be(a.CompareTo(b) < 0 ? a : b);
    }

    [Fact]
    public async Task Consulta_nao_gera_registro_de_acesso()
    {
        Task<int> Acessos() => EmEscopoAsync(null, sp => sp.GetRequiredService<AppDbContext>().RegistrosAcesso.CountAsync());
        var antes = await Acessos();

        await ResumoAsync(_diana);

        (await Acessos()).Should().Be(antes);
    }
}
