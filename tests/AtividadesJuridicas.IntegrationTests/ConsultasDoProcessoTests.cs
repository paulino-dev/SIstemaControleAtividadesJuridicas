using AtividadesJuridicas.Application.Auditoria;
using AtividadesJuridicas.Application.Cadastros;
using AtividadesJuridicas.Application.Comum;
using AtividadesJuridicas.Application.Identidade;
using AtividadesJuridicas.Domain.Auditoria;
using AtividadesJuridicas.Domain.Cadastros;
using AtividadesJuridicas.Domain.Identidade;
using AtividadesJuridicas.Infrastructure.Persistencia;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace AtividadesJuridicas.IntegrationTests;

/// <summary>Os casos de uso das consultas do processo de ponta a ponta, pelo executor e contra o banco.</summary>
[Collection(ColecaoBanco.Nome)]
public class ConsultasDoProcessoTests(BancoFixture banco) : TesteComBanco(banco)
{
    // Sempre no passado: o domínio recusa consulta futura pelo relógio real.
    private static readonly DateTime Consulta = new(2026, 11, 30, 13, 15, 0, DateTimeKind.Utc);

    private Guid _admin, _pedro, _paula, _processo;

    public override async Task InitializeAsync()
    {
        await base.InitializeAsync();
        _admin = await IdDoAdminAsync();
        var perfil = await IdDoPerfilAsync(TipoPerfil.Producao);
        _pedro = (await ExecutarAsync(_admin, new CriarUsuario("Pedro", "pedro@x.com", "senha-do-pedro", perfil, null))).Valor;
        _paula = (await ExecutarAsync(_admin, new CriarUsuario("Paula", "paula@x.com", "senha-da-paula", perfil, null))).Valor;
        var area = (await ExecutarAsync(_admin, new SalvarAreaAtuacao(null, "Trabalhista"))).Valor;
        var maria = (await ExecutarAsync(_admin, new SalvarClientePessoaFisica(
            null, new DadosDoClienteEntrada("Maria Silva", null, null, new EnderecoEntrada(), null), "529.982.247-25", null, null))).Valor;
        var criado = await ExecutarAsync(_admin, new SalvarProcesso(
            null, new DadosDoProcessoEntrada(null, "Reclamação trabalhista", area, null, null, null, null, null, null),
            [new ClienteDoProcessoEntrada(maria, PoloProcessual.Ativo)]));
        criado.Sucesso.Should().BeTrue(criado.Mensagem);
        _processo = criado.Valor;
    }

    private async Task<Guid> RegistrarAsync(Guid autor, string texto = "Concluso para sentença.")
    {
        var registrada = await ExecutarAsync(autor, new RegistrarConsultaDoProcesso(_processo, Consulta, null, texto));
        registrada.Sucesso.Should().BeTrue(registrada.Mensagem);
        return registrada.Valor;
    }

    private Task<Resultado<bool>> CorrigirAsync(Guid ator, Guid consulta, int versaoVista, string texto) =>
        ExecutarAsync(ator, new CorrigirConsultaDoProcesso(consulta, versaoVista, Consulta, null, texto));

    private Task<Processo> ProcessoNoBancoAsync() => EmEscopoAsync(null, sp =>
        sp.GetRequiredService<AppDbContext>().Processos.AsNoTracking().SingleAsync(p => p.Id == _processo));

    [Fact]
    public async Task Registrar_e_corrigir_nao_tocam_no_processo()
    {
        var antes = await ProcessoNoBancoAsync();

        var id = await RegistrarAsync(_pedro);
        (await CorrigirAsync(_admin, id, 1, "Concluso para decisão.")).Valor.Should().BeTrue();

        var depois = await ProcessoNoBancoAsync();
        depois.Status.Should().Be(antes.Status);
        depois.AtualizadoEm.Should().Be(antes.AtualizadoEm);
        depois.AtualizadoPor.Should().Be(antes.AtualizadoPor);
        depois.Versao.Should().Be(antes.Versao);
    }

    [Fact]
    public async Task Trilha_de_registrar_e_de_corrigir()
    {
        var id = await RegistrarAsync(_pedro, "Primeira.");
        (await CorrigirAsync(_pedro, id, 1, "Segunda.")).Valor.Should().BeTrue();

        var trilha = await AuditoriaAsync();

        var criacao = trilha.Should().ContainSingle(r => r.Entidade == "ProcessoConsulta" && r.Operacao == OperacaoAuditada.Criacao).Subject;
        criacao.EntidadeId.Should().Be(id);
        criacao.UsuarioId.Should().Be(_pedro);
        criacao.Dados.Should().Contain("Primeira.");
        var alteracao = trilha.Should().ContainSingle(r => r.Entidade == "ProcessoConsulta" && r.Operacao == OperacaoAuditada.Alteracao).Subject;
        alteracao.EntidadeId.Should().Be(id);
        alteracao.Dados.Should().Contain("Primeira.").And.Contain("Segunda.");
        var versao = trilha.Should().ContainSingle(r => r.Entidade == "ProcessoConsultaVersao" && r.Operacao == OperacaoAuditada.Criacao).Subject;
        versao.Dados.Should().Contain("Primeira.");
        versao.IdCorrelacao.Should().Be(alteracao.IdCorrelacao);
    }

    [Fact]
    public async Task Producao_corrigindo_consulta_alheia_registra_acesso_negado()
    {
        var id = await RegistrarAsync(_pedro);

        var corrigida = await CorrigirAsync(_paula, id, 1, "Tentativa da Paula.");

        corrigida.Erro.Should().Be(TipoErro.Validacao);
        corrigida.Mensagem.Should().Be(ConsultasDoProcessoOpcoes.SoAutorOuDiretoria);
        var negado = (await AuditoriaAsync()).Should().ContainSingle(r => r.Evento == EventosDeSeguranca.AcessoNegado).Subject;
        negado.UsuarioId.Should().Be(_paula);
        negado.Entidade.Should().Be("ProcessoConsulta");
        negado.EntidadeId.Should().Be(id);
        negado.Dados.Should().Contain("CorrigirConsultaDoProcesso").And.Contain("validacao");
        (await ExecutarAsync(_paula, new ListarConsultasDoProcesso(_processo))).Valor!.Itens.Single().Texto
            .Should().Be("Concluso para sentença.");
    }

    [Fact]
    public async Task Salvar_por_cima_depois_do_conflito_guarda_as_duas_versoes()
    {
        var id = await RegistrarAsync(_pedro, "Original.");

        // A e B abriram a versão 1; A grava primeiro.
        (await CorrigirAsync(_admin, id, 1, "Pela Diana.")).Valor.Should().BeTrue();
        var deB = await CorrigirAsync(_pedro, id, 1, "Pelo Pedro.");
        deB.Erro.Should().Be(TipoErro.Conflito);
        deB.Mensagem.Should().Be(ConsultasDoProcessoOpcoes.Alterada);

        var porCima = await CorrigirAsync(_pedro, id, 2, "Pelo Pedro.");

        porCima.Valor.Should().BeTrue(porCima.Mensagem);
        var atual = (await ExecutarAsync(_pedro, new ListarConsultasDoProcesso(_processo))).Valor!.Itens.Single();
        atual.NumeroDaVersao.Should().Be(3);
        atual.Texto.Should().Be("Pelo Pedro.");
        atual.PodeCorrigir.Should().BeTrue();
        var versoes = (await ExecutarAsync(_pedro, new ListarVersoesDaConsulta(id))).Valor!;
        versoes.Select(v => (v.Numero, v.Texto)).Should().Equal((2, "Pela Diana."), (1, "Original."));
    }

    [Fact]
    public async Task Leituras_ficam_registradas_com_o_filtro_no_detalhe()
    {
        var id = await RegistrarAsync(_pedro);

        await ExecutarAsync(_paula, new ListarConsultasDoProcesso(_processo, Todas: true));
        await ExecutarAsync(_paula, new ListarVersoesDaConsulta(id));

        var acessos = await EmEscopoAsync(null, sp => sp.GetRequiredService<AppDbContext>().RegistrosAcesso.AsNoTracking()
            .Where(r => r.UsuarioId == _paula).ToListAsync());
        var lista = acessos.Should().ContainSingle(r => r.TipoRecurso == "ProcessoConsulta").Subject;
        lista.Acao.Should().Be(AcaoDeAcesso.Listou);
        lista.RecursoId.Should().BeNull();
        lista.Detalhe.Should().Be($"{{\"ProcessoId\":\"{_processo}\",\"Todas\":true}}");
        var versoes = acessos.Should().ContainSingle(r => r.TipoRecurso == "ProcessoConsultaVersao").Subject;
        versoes.RecursoId.Should().BeNull();
        versoes.Detalhe.Should().Be($"{{\"ConsultaId\":\"{id}\"}}");
    }
}
