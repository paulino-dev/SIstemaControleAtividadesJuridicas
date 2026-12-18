using AtividadesJuridicas.Application.Atividades;
using AtividadesJuridicas.Application.Cadastros;
using AtividadesJuridicas.Application.Comum;
using AtividadesJuridicas.Application.Identidade;
using AtividadesJuridicas.Application.Lembretes;
using AtividadesJuridicas.Domain.Atividades;
using AtividadesJuridicas.Domain.Identidade;
using AtividadesJuridicas.Infrastructure.Persistencia;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace AtividadesJuridicas.IntegrationTests;

/// <summary>
/// Os lembretes de prazo no Postgres (issue #11): quem recebe, os tipos, o "novo" e a contagem, com o calendário real
/// do escritório sobre um relógio de teste.
/// </summary>
[Collection(ColecaoBanco.Nome)]
public class LembretesDePrazoTests(BancoFixture banco) : TesteComBanco(banco)
{
    // Quarta, 16/12/2026, meio-dia em São Paulo (UTC−3). O próximo dia útil é a quinta, 17/12.
    private static readonly DateOnly Quarta = new(2026, 12, 16);
    private static readonly DateOnly Quinta = new(2026, 12, 17);

    private readonly RelogioDeTeste _relogio = new(new DateTime(2026, 12, 16, 15, 0, 0, DateTimeKind.Utc));
    private Guid _diana, _davi, _pedro, _paula;

    protected override void ConfigurarServicos(IServiceCollection servicos)
    {
        servicos.RemoveAll<IRelogio>();
        servicos.AddSingleton<IRelogio>(_relogio);
    }

    public override async Task InitializeAsync()
    {
        await base.InitializeAsync();
        _diana = await IdDoAdminAsync();
        _davi = await NovoUsuarioAsync("Davi Diretor", "davi@x.com", TipoPerfil.Diretoria);
        _pedro = await NovoUsuarioAsync("Pedro", "pedro@x.com", TipoPerfil.Producao);
        _paula = await NovoUsuarioAsync("Paula", "paula@x.com", TipoPerfil.Producao);
    }

    private async Task<Guid> NovoUsuarioAsync(string nome, string email, TipoPerfil tipo)
    {
        var perfil = await IdDoPerfilAsync(tipo);
        var criado = await ExecutarAsync(_diana, new CriarUsuario(nome, email, "senha-do-" + nome[..3].ToLowerInvariant(), perfil, null));
        criado.Sucesso.Should().BeTrue(criado.Mensagem);
        return criado.Valor;
    }

    private async Task Ok(Guid ator, IRequisicao<Resultado> requisicao)
    {
        var resultado = await ExecutarAsync(ator, requisicao);
        resultado.Sucesso.Should().BeTrue($"{requisicao}: {resultado.Mensagem}");
    }

    private async Task<Guid> CriadaAsync(string titulo, DateOnly? entrega, Guid? clienteId = null)
    {
        var criada = await ExecutarAsync(_diana, new SalvarAtividade(
            null, titulo, "Prazo de 15 dias.", entrega, clienteId, null, null, 1, false));
        criada.Sucesso.Should().BeTrue(criada.Mensagem);
        return criada.Valor;
    }

    /// <summary>Uma atividade distribuída (Em andamento) aos responsáveis, com o revisor.</summary>
    private async Task<Guid> DistribuidaAsync(string titulo, DateOnly entrega, Guid revisor, params Guid[] responsaveis)
    {
        var id = await CriadaAsync(titulo, entrega);
        await Ok(_diana, new DefinirResponsaveisDaAtividade(id, [.. responsaveis.Select(r => new ResponsavelEntrada(r, null))], revisor));
        return id;
    }

    private async Task<LembretesDoDia> ListarAsync(Guid ator)
    {
        var lista = await ExecutarAsync(ator, new ListarMeusLembretes());
        lista.Sucesso.Should().BeTrue(lista.Mensagem);
        return lista.Valor!;
    }

    private async Task<int> ContarAsync(Guid ator)
    {
        var contagem = await ExecutarAsync(ator, new ContarMeusLembretesNovos());
        contagem.Sucesso.Should().BeTrue(contagem.Mensagem);
        return contagem.Valor;
    }

    private async Task<LembreteDoDia?> DeAsync(Guid ator, Guid atividade) =>
        (await ListarAsync(ator)).Itens.SingleOrDefault(l => l.AtividadeId == atividade);

    private Task<int> SqlAsync(FormattableString sql) =>
        EmEscopoAsync(null, sp => sp.GetRequiredService<AppDbContext>().Database.ExecuteSqlAsync(sql));

    [Fact]
    public async Task Criada_com_data_vai_para_todos_os_diretores_ativos()
    {
        var id = await CriadaAsync("Contestação", Quarta);

        foreach (var diretor in new[] { _diana, _davi })
        {
            var lembrete = (await DeAsync(diretor, id))!;
            lembrete.Razao.Should().Be(RazaoDoLembrete.NaoDistribuida);
            lembrete.Tipo.Should().Be(TipoDeLembrete.VenceHoje);
            lembrete.Novo.Should().BeTrue();
        }
        (await ListarAsync(_pedro)).Itens.Should().BeEmpty();

        // Diretor inativado deixa de receber (nem entra mais no sistema; a porta não o conta).
        await Ok(_diana, new DefinirAtivoUsuario(_davi, false));
        var doDavi = await EmEscopoAsync(null, sp =>
            sp.GetRequiredService<ILembretesDePrazo>().ListarAsync(_davi, Quarta, Quinta, default));
        doDavi.Should().BeEmpty();
    }

    [Fact]
    public async Task Criada_sem_data_nao_gera()
    {
        await CriadaAsync("Sem data", null);

        (await ListarAsync(_diana)).Total.Should().Be(0);
        (await ContarAsync(_diana)).Should().Be(0);
    }

    [Fact]
    public async Task Responsavel_com_parte_concluida_nao_recebe()
    {
        var id = await DistribuidaAsync("Parecer", Quarta.AddDays(-2), _diana, _pedro, _paula);
        await Ok(_pedro, new ConcluirMinhaParte(id));

        (await DeAsync(_pedro, id)).Should().BeNull();
        var daPaula = (await DeAsync(_paula, id))!;
        daPaula.Razao.Should().Be(RazaoDoLembrete.PartePendente);
        daPaula.Tipo.Should().Be(TipoDeLembrete.Vencida);
        daPaula.DiasDeAtraso.Should().Be(2);
        (await DeAsync(_diana, id)).Should().BeNull();
    }

    [Fact]
    public async Task Um_pendente_ativo_e_outro_inativo_so_o_ativo_recebe()
    {
        var id = await DistribuidaAsync("Parecer", Quarta, _diana, _pedro, _paula);
        await Ok(_diana, new DefinirAtivoUsuario(_paula, false));

        (await DeAsync(_pedro, id))!.Razao.Should().Be(RazaoDoLembrete.PartePendente);
        (await DeAsync(_diana, id)).Should().BeNull();
        (await DeAsync(_davi, id)).Should().BeNull();
    }

    [Fact]
    public async Task Pendentes_todos_inativos_repassa_a_Diretoria()
    {
        var id = await DistribuidaAsync("Parecer", Quarta, _davi, _pedro, _paula);
        await Ok(_pedro, new ConcluirMinhaParte(id));
        await Ok(_diana, new DefinirAtivoUsuario(_paula, false));

        // Pedro já concluiu e Paula está inativa: ninguém ativo com parte pendente.
        (await DeAsync(_pedro, id)).Should().BeNull();
        (await DeAsync(_diana, id))!.Razao.Should().Be(RazaoDoLembrete.SemNinguemAtivo);
        (await DeAsync(_davi, id))!.Razao.Should().Be(RazaoDoLembrete.SemNinguemAtivo);
    }

    [Fact]
    public async Task Revisor_so_em_Feita_e_Corrigida()
    {
        var id = await DistribuidaAsync("Recurso", Quarta, _diana, _pedro);
        (await DeAsync(_diana, id)).Should().BeNull("em andamento, a vez é do responsável");

        await Ok(_pedro, new ConcluirMinhaParte(id));
        (await DeAsync(_diana, id))!.Razao.Should().Be(RazaoDoLembrete.AguardaRevisao);
        (await DeAsync(_pedro, id)).Should().BeNull();
        (await DeAsync(_davi, id)).Should().BeNull();

        await Ok(_diana, new DevolverAtividade(id, "Ajustar", [_pedro]));
        (await DeAsync(_diana, id)).Should().BeNull("para correção, a vez volta ao responsável");
        (await DeAsync(_pedro, id))!.Razao.Should().Be(RazaoDoLembrete.PartePendente);

        await Ok(_pedro, new ConcluirMinhaParte(id));
        (await DeAsync(_diana, id))!.Razao.Should().Be(RazaoDoLembrete.AguardaRevisao);
    }

    [Fact]
    public async Task Revisor_inativo_repassa()
    {
        var id = await DistribuidaAsync("Recurso", Quarta, _davi, _pedro);
        await Ok(_pedro, new ConcluirMinhaParte(id));
        await Ok(_diana, new DefinirAtivoUsuario(_davi, false));

        (await DeAsync(_diana, id))!.Razao.Should().Be(RazaoDoLembrete.SemNinguemAtivo);
    }

    [Fact]
    public async Task Revisor_rebaixado_repassa()
    {
        var id = await DistribuidaAsync("Recurso", Quarta, _davi, _pedro);
        await Ok(_pedro, new ConcluirMinhaParte(id));
        var producao = await IdDoPerfilAsync(TipoPerfil.Producao);
        await Ok(_diana, new EditarUsuario(_davi, "Davi Diretor", "davi@x.com", producao, null));

        (await DeAsync(_davi, id)).Should().BeNull();
        (await DeAsync(_diana, id))!.Razao.Should().Be(RazaoDoLembrete.SemNinguemAtivo);
    }

    [Fact]
    public async Task Mesma_pessoa_por_dois_caminhos_recebe_um_so_com_a_razao_direta()
    {
        // Diana é responsável pendente e Diretoria: um lembrete só, pela parte. A consulta dá uma linha por atividade, e a
        // razão sai por precedência (a parte antes da revisão e do repasse).
        var id = await DistribuidaAsync("Parecer", Quarta, _davi, _diana, _davi);

        var daDiana = (await ListarAsync(_diana)).Itens.Where(l => l.AtividadeId == id).ToList();
        daDiana.Should().ContainSingle().Which.Razao.Should().Be(RazaoDoLembrete.PartePendente);
    }

    [Fact]
    public async Task Producao_nunca_recebe_atividade_em_que_nao_e_responsavel()
    {
        await CriadaAsync("Não distribuída", Quarta);
        var revisao = await DistribuidaAsync("Revisão", Quarta, _diana, _pedro);
        await Ok(_pedro, new ConcluirMinhaParte(revisao));
        var semNinguem = await DistribuidaAsync("Sem ninguém", Quarta, _diana, _pedro);
        await Ok(_diana, new DefinirAtivoUsuario(_pedro, false));
        await DistribuidaAsync("Do Davi", Quarta, _davi, _davi);

        (await ListarAsync(_paula)).Itens.Should().BeEmpty();
        (await ContarAsync(_paula)).Should().Be(0);
        (await DeAsync(_diana, semNinguem))!.Razao.Should().Be(RazaoDoLembrete.SemNinguemAtivo);
    }

    [Fact]
    public async Task Excluida_concluida_suspensa_e_cancelada_nao_geram()
    {
        var excluida = await CriadaAsync("Excluída", Quarta);
        await Ok(_diana, new ExcluirAtividade(excluida));
        var concluida = await DistribuidaAsync("Concluída", Quarta, _diana, _pedro);
        await Ok(_pedro, new ConcluirMinhaParte(concluida));
        await Ok(_diana, new AprovarAtividade(concluida));
        var suspensa = await DistribuidaAsync("Suspensa", Quarta, _diana, _pedro);
        await Ok(_diana, new SuspenderAtividade(suspensa, "Aguardando o cliente"));
        var cancelada = await DistribuidaAsync("Cancelada", Quarta, _diana, _pedro);
        await Ok(_diana, new CancelarAtividade(cancelada, "O cliente desistiu"));

        foreach (var pessoa in new[] { _diana, _davi, _pedro })
            (await ListarAsync(pessoa)).Itens.Should().BeEmpty();
    }

    [Fact]
    public async Task Tipos_e_limite_do_proximo_dia_util()
    {
        var maria = (await ExecutarAsync(_diana, new SalvarClientePessoaFisica(
            null, new DadosDoClienteEntrada("Maria Silva", null, null, new EnderecoEntrada(), null), "529.982.247-25", null, null))).Valor;
        var ontem = await DistribuidaAsync("Ontem", Quarta.AddDays(-1), _diana, _pedro);
        var hoje = await DistribuidaAsync("Hoje", Quarta, _diana, _pedro);
        var amanha = await CriadaAsync("Amanhã", Quinta, maria);
        await Ok(_diana, new DefinirResponsaveisDaAtividade(amanha, [new ResponsavelEntrada(_pedro, null)], _diana));
        await DistribuidaAsync("Sexta", Quinta.AddDays(1), _diana, _pedro);

        var lista = await ListarAsync(_pedro);

        lista.Dia.Should().Be(Quarta);
        lista.Itens.Select(l => (l.AtividadeId, l.Tipo, l.DiasDeAtraso)).Should().Equal(
            (ontem, TipoDeLembrete.Vencida, 1), (hoje, TipoDeLembrete.VenceHoje, 0), (amanha, TipoDeLembrete.Vespera, 0));
        lista.Itens.Single(l => l.AtividadeId == amanha).ClienteNome.Should().Be("Maria Silva");
        lista.Itens.Single(l => l.AtividadeId == hoje).ClienteNome.Should().BeNull();
        lista.Itens.Should().OnlyContain(l => l.OrdemDaSituacao > 0);
    }

    [Fact]
    public async Task Virada_do_dia_no_fuso()
    {
        var id = await DistribuidaAsync("Contestação", Quarta, _diana, _pedro);

        // 02h30 UTC de quinta ainda é 23h30 de quarta em São Paulo.
        _relogio.AgoraUtc = new DateTime(2026, 12, 17, 2, 30, 0, DateTimeKind.Utc);
        var antes = await ListarAsync(_pedro);
        antes.Dia.Should().Be(Quarta);
        antes.Itens.Single(l => l.AtividadeId == id).Tipo.Should().Be(TipoDeLembrete.VenceHoje);

        _relogio.AgoraUtc = new DateTime(2026, 12, 17, 3, 30, 0, DateTimeKind.Utc);
        var depois = await ListarAsync(_pedro);
        depois.Dia.Should().Be(Quinta);
        var lembrete = depois.Itens.Single(l => l.AtividadeId == id);
        lembrete.Tipo.Should().Be(TipoDeLembrete.Vencida);
        lembrete.DiasDeAtraso.Should().Be(1);
    }

    [Fact]
    public async Task Contagem_igual_aos_novos_da_lista()
    {
        var ids = new List<Guid>();
        for (var i = 0; i < 4; i++) ids.Add(await DistribuidaAsync($"Atividade {i}", Quarta.AddDays(-i), _diana, _pedro));
        var lista = await ListarAsync(_pedro);

        // Duas vistas hoje com a chave certa; uma vista ontem; uma com outra ordem de situação: só as duas contam.
        var agora = _relogio.AgoraUtc;
        foreach (var lembrete in lista.Itens.Take(2))
            await SqlAsync($"""
                INSERT INTO lembretes_vistos (usuario_id, dia, atividade_id, data_entrega, ordem_situacao, visto_em)
                VALUES ({_pedro}, {Quarta}, {lembrete.AtividadeId}, {lembrete.DataEntrega}, {lembrete.OrdemDaSituacao}, {agora})
                """);
        var terceiro = lista.Itens[2];
        await SqlAsync($"""
            INSERT INTO lembretes_vistos (usuario_id, dia, atividade_id, data_entrega, ordem_situacao, visto_em)
            VALUES ({_pedro}, {Quarta.AddDays(-1)}, {terceiro.AtividadeId}, {terceiro.DataEntrega}, {terceiro.OrdemDaSituacao}, {agora})
            """);
        var quarto = lista.Itens[3];
        await SqlAsync($"""
            INSERT INTO lembretes_vistos (usuario_id, dia, atividade_id, data_entrega, ordem_situacao, visto_em)
            VALUES ({_pedro}, {Quarta}, {quarto.AtividadeId}, {quarto.DataEntrega}, {quarto.OrdemDaSituacao + 1}, {agora})
            """);

        var depois = await ListarAsync(_pedro);
        depois.Total.Should().Be(4);
        depois.Novos.Should().Be(2);
        depois.Itens.Where(l => !l.Novo).Select(l => l.AtividadeId).Should().BeEquivalentTo(lista.Itens.Take(2).Select(l => l.AtividadeId));
        (await ContarAsync(_pedro)).Should().Be(depois.Novos);
        // Os vistos de Pedro não mexem nos de Diana (que não recebe nenhuma: Pedro está pendente).
        (await ContarAsync(_diana)).Should().Be(0);
    }

    [Fact]
    public async Task Cento_e_vinte_lembretes()
    {
        for (var i = 0; i < 120; i++) await DistribuidaAsync($"Vencida {i:000}", Quarta.AddDays(-1 - i % 30), _diana, _pedro);

        var lista = await ListarAsync(_pedro);

        lista.Total.Should().Be(120);
        lista.Novos.Should().Be(120);
        lista.Itens.Should().HaveCount(120);
        (await ContarAsync(_pedro)).Should().Be(120);
    }

    // ---------- Marcar como visto ----------

    private static LembreteMostrado Mostrado(LembreteDoDia lembrete) => new(lembrete.AtividadeId, lembrete.DataEntrega);

    private Task<List<LembreteVisto>> VistosAsync() => EmEscopoAsync(null, sp =>
        sp.GetRequiredService<AppDbContext>().Set<LembreteVisto>().AsNoTracking().ToListAsync());

    private Task<(int Auditoria, int Acessos)> RegistrosAsync() => EmEscopoAsync(null, async sp =>
    {
        var db = sp.GetRequiredService<AppDbContext>();
        return (await db.RegistrosAuditoria.CountAsync(), await db.RegistrosAcesso.CountAsync());
    });

    private async Task MarcarAsync(Guid ator, LembretesDoDia lista, params LembreteDoDia[] lembretes) =>
        await Ok(ator, new MarcarLembretesVistos(lista.Dia, [.. lembretes.Select(Mostrado)]));

    [Fact]
    public async Task Marcar_e_listar()
    {
        var a = await DistribuidaAsync("Contestação", Quarta, _diana, _pedro);
        var b = await DistribuidaAsync("Recurso", Quarta.AddDays(-3), _diana, _pedro);
        var lista = await ListarAsync(_pedro);

        await MarcarAsync(_pedro, lista, lista.Itens.Single(l => l.AtividadeId == a));

        var depois = await ListarAsync(_pedro);
        depois.Total.Should().Be(2);
        depois.Novos.Should().Be(1);
        depois.Itens.Single(l => l.AtividadeId == a).Novo.Should().BeFalse("o visto continua na lista, sem ser novo");
        depois.Itens.Single(l => l.AtividadeId == b).Novo.Should().BeTrue();
        (await ContarAsync(_pedro)).Should().Be(1);

        var visto = (await VistosAsync()).Should().ContainSingle().Subject;
        visto.UsuarioId.Should().Be(_pedro);
        visto.Dia.Should().Be(Quarta);
        visto.DataEntrega.Should().Be(Quarta);
        visto.VistoEm.Should().Be(_relogio.AgoraUtc);
    }

    [Fact]
    public async Task Volta_como_novo_no_dia_seguinte()
    {
        await DistribuidaAsync("Contestação", Quarta, _diana, _pedro);
        var lista = await ListarAsync(_pedro);
        await MarcarAsync(_pedro, lista, lista.Itens[0]);
        (await ContarAsync(_pedro)).Should().Be(0);

        _relogio.AgoraUtc = _relogio.AgoraUtc.AddDays(1);

        var amanha = await ListarAsync(_pedro);
        amanha.Itens.Should().ContainSingle().Which.Should().Match<LembreteDoDia>(l => l.Novo && l.Tipo == TipoDeLembrete.Vencida);
        (await ContarAsync(_pedro)).Should().Be(1);
    }

    [Fact]
    public async Task Prazo_trocado_volta_como_novo()
    {
        var id = await DistribuidaAsync("Contestação", Quarta, _diana, _pedro);
        var lista = await ListarAsync(_pedro);
        await MarcarAsync(_pedro, lista, lista.Itens[0]);

        var salva = await ExecutarAsync(_diana, new SalvarAtividade(id, "Contestação", "Prazo de 15 dias.", Quinta, null, null, null, 1, false));
        salva.Sucesso.Should().BeTrue(salva.Mensagem);

        var lembrete = (await ListarAsync(_pedro)).Itens.Should().ContainSingle().Subject;
        lembrete.DataEntrega.Should().Be(Quinta);
        lembrete.Tipo.Should().Be(TipoDeLembrete.Vespera);
        lembrete.Novo.Should().BeTrue();
    }

    [Fact]
    public async Task Devolvida_para_correcao_no_mesmo_dia_volta_como_nova()
    {
        var id = await DistribuidaAsync("Contestação", Quarta, _diana, _pedro);
        var lista = await ListarAsync(_pedro);
        await MarcarAsync(_pedro, lista, lista.Itens[0]);
        (await DeAsync(_pedro, id))!.Novo.Should().BeFalse();

        await Ok(_pedro, new ConcluirMinhaParte(id));
        await Ok(_diana, new DevolverAtividade(id, "Ajustar", [_pedro]));

        var devolvida = (await DeAsync(_pedro, id))!;
        devolvida.Novo.Should().BeTrue();
        devolvida.OrdemDaSituacao.Should().BeGreaterThan(lista.Itens[0].OrdemDaSituacao);
    }

    [Fact]
    public async Task Marcar_duas_vezes_nao_da_erro()
    {
        await DistribuidaAsync("Contestação", Quarta, _diana, _pedro);
        var lista = await ListarAsync(_pedro);

        await MarcarAsync(_pedro, lista, lista.Itens[0]);
        await MarcarAsync(_pedro, lista, lista.Itens[0]);
        await Ok(_pedro, new MarcarLembreteDaAtividadeVisto(lista.Itens[0].AtividadeId));

        (await VistosAsync()).Should().ContainSingle();
    }

    [Fact]
    public async Task Limpeza_apaga_so_dias_anteriores_do_proprio_usuario()
    {
        var id = await DistribuidaAsync("Contestação", Quarta, _diana, _pedro, _paula);
        var ontem = Quarta.AddDays(-1);
        var agora = _relogio.AgoraUtc;
        foreach (var pessoa in new[] { _pedro, _paula })
            await SqlAsync($"""
                INSERT INTO lembretes_vistos (usuario_id, dia, atividade_id, data_entrega, ordem_situacao, visto_em)
                VALUES ({pessoa}, {ontem}, {id}, {Quarta}, 1, {agora})
                """);

        var lista = await ListarAsync(_pedro);
        await MarcarAsync(_pedro, lista, lista.Itens[0]);

        var vistos = await VistosAsync();
        vistos.Select(v => (v.UsuarioId, v.Dia)).Should().BeEquivalentTo([(_pedro, Quarta), (_paula, ontem)]);
    }

    [Fact]
    public async Task Marcar_ignora_o_que_mudou_desde_a_lista()
    {
        var concluida = await DistribuidaAsync("Concluída", Quarta, _diana, _pedro);
        await Ok(_pedro, new ConcluirMinhaParte(concluida));
        var excluida = await DistribuidaAsync("Excluída", Quarta, _diana, _diana);
        var trocada = await DistribuidaAsync("Prazo trocado", Quarta, _diana, _diana);
        var quarta = await DistribuidaAsync("Continua", Quarta, _diana, _diana);
        var lista = await ListarAsync(_diana);
        lista.Total.Should().Be(4);

        await Ok(_diana, new AprovarAtividade(concluida));
        await Ok(_diana, new ExcluirAtividade(excluida));
        var salva = await ExecutarAsync(_diana, new SalvarAtividade(trocada, "Prazo trocado", "Prazo de 15 dias.", Quinta, null, null, null, 1, false));
        salva.Sucesso.Should().BeTrue(salva.Mensagem);

        await MarcarAsync(_diana, lista, [.. lista.Itens]);

        (await VistosAsync()).Should().ContainSingle().Which.AtividadeId.Should().Be(quarta);
        var depois = await ListarAsync(_diana);
        depois.Itens.Single(l => l.AtividadeId == trocada).Novo.Should().BeTrue();
        depois.Itens.Single(l => l.AtividadeId == quarta).Novo.Should().BeFalse();
    }

    [Fact]
    public async Task Atividade_alheia_e_ignorada_sem_auditoria()
    {
        var doPedro = await DistribuidaAsync("Do Pedro", Quarta, _diana, _pedro);
        var lista = await ListarAsync(_pedro);
        var antes = await RegistrosAsync();

        // Paula manda o par de uma atividade em que não tem lembrete (nem acesso).
        await Ok(_paula, new MarcarLembretesVistos(lista.Dia, [Mostrado(lista.Itens[0])]));
        await Ok(_paula, new MarcarLembreteDaAtividadeVisto(doPedro));

        (await VistosAsync()).Should().BeEmpty();
        (await RegistrosAsync()).Should().Be(antes);
    }

    [Fact]
    public async Task Marcar_de_outro_dia_nao_grava()
    {
        await DistribuidaAsync("Contestação", Quarta, _diana, _pedro);
        var lista = await ListarAsync(_pedro);

        await Ok(_pedro, new MarcarLembretesVistos(Quarta.AddDays(-1), [Mostrado(lista.Itens[0])]));

        (await VistosAsync()).Should().BeEmpty();
    }

    [Fact]
    public async Task Marcar_pela_ficha()
    {
        var a = await DistribuidaAsync("Contestação", Quarta, _diana, _pedro);
        var b = await DistribuidaAsync("Recurso", Quarta, _diana, _pedro);
        var semLembrete = await DistribuidaAsync("Longe", Quarta.AddDays(20), _diana, _pedro);

        await Ok(_pedro, new MarcarLembreteDaAtividadeVisto(a));
        await Ok(_pedro, new MarcarLembreteDaAtividadeVisto(semLembrete));

        (await VistosAsync()).Should().ContainSingle().Which.AtividadeId.Should().Be(a);
        (await DeAsync(_pedro, b))!.Novo.Should().BeTrue();
        (await ContarAsync(_pedro)).Should().Be(1);
    }
}
