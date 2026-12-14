using AtividadesJuridicas.Application.Cadastros;
using AtividadesJuridicas.Application.Comum;
using AtividadesJuridicas.Application.Identidade;
using AtividadesJuridicas.Domain.Cadastros;
using AtividadesJuridicas.Domain.Identidade;
using AtividadesJuridicas.Infrastructure.Persistencia;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace AtividadesJuridicas.IntegrationTests;

/// <summary>As consultas do processo e as versões anteriores no banco, pelo repositório e pela unidade de trabalho.</summary>
[Collection(ColecaoBanco.Nome)]
public class ConsultasDoProcessoPersistenciaTests(BancoFixture banco) : TesteComBanco(banco)
{
    private static readonly DateTime Base = new(2026, 12, 1, 12, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime Agora = new(2026, 12, 14, 15, 0, 0, DateTimeKind.Utc);

    private Guid _admin, _pedro, _processo;

    public override async Task InitializeAsync()
    {
        await base.InitializeAsync();
        _admin = await IdDoAdminAsync();
        var perfil = await IdDoPerfilAsync(TipoPerfil.Producao);
        _pedro = (await ExecutarAsync(_admin, new CriarUsuario("Pedro", "pedro@x.com", "senha-do-pedro", perfil, null))).Valor;
        var area = (await ExecutarAsync(_admin, new SalvarAreaAtuacao(null, "Trabalhista"))).Valor;
        var maria = (await ExecutarAsync(_admin, new SalvarClientePessoaFisica(
            null, new DadosDoClienteEntrada("Maria Silva", null, null, new EnderecoEntrada(), null), "529.982.247-25", null, null))).Valor;
        var criado = await ExecutarAsync(_admin, new SalvarProcesso(
            null, new DadosDoProcessoEntrada(null, "Reclamação trabalhista", area, null, null, null, null, null, null),
            [new ClienteDoProcessoEntrada(maria, PoloProcessual.Ativo)]));
        criado.Sucesso.Should().BeTrue(criado.Mensagem);
        _processo = criado.Valor;
    }

    private Task<Guid> RegistrarAsync(Guid autor, DateTime consultadaEm, DateTime registradaEm, string texto = "Concluso para sentença.") =>
        EmEscopoAsync(autor, async sp =>
        {
            var consulta = ProcessoConsulta.Registrar(
                _processo, autor, consultadaEm, null, DateOnly.FromDateTime(consultadaEm), texto, registradaEm);
            sp.GetRequiredService<IProcessoConsultaRepositorio>().Adicionar(consulta);
            await sp.GetRequiredService<IUnidadeDeTrabalho>().SalvarAsync(default);
            return consulta.Id;
        });

    private Task CorrigirAsync(Guid id, Guid escritor, string texto, DateTime agora) =>
        EmEscopoAsync(escritor, async sp =>
        {
            var consulta = (await sp.GetRequiredService<IProcessoConsultaRepositorio>().ObterPorIdAsync(id, default))!;
            consulta.Corrigir(escritor, consulta.ConsultadaEm, null, DateOnly.FromDateTime(consulta.ConsultadaEm), texto, agora)
                .Should().BeTrue();
            await sp.GetRequiredService<IUnidadeDeTrabalho>().SalvarAsync(default);
            return 0;
        });

    private Task<ListaDeConsultasDoProcesso> ListarAsync(int? limite) => EmEscopoAsync(null, sp =>
        sp.GetRequiredService<IProcessoConsultaRepositorio>().ListarDoProcessoAsync(_processo, limite, default));

    [Fact]
    public async Task Lista_em_ordem_com_desempate_e_limite()
    {
        var ids = new List<Guid>();
        for (var i = 0; i < 10; i++)
            ids.Add(await RegistrarAsync(_admin, Base.AddDays(i), Agora));
        // Duas consultas no mesmo instante: a registrada depois vem antes.
        var empateAntes = await RegistrarAsync(_admin, Base.AddDays(12), Agora.AddMinutes(-5));
        var empateDepois = await RegistrarAsync(_pedro, Base.AddDays(12), Agora);

        var primeiras = await ListarAsync(ConsultasDoProcessoOpcoes.Primeiras);
        var todas = await ListarAsync(null);

        primeiras.Total.Should().Be(12);
        primeiras.Itens.Should().HaveCount(10);
        todas.Itens.Should().HaveCount(12);
        todas.Itens.Select(c => c.Id).Should().Equal(
            [empateDepois, empateAntes, .. Enumerable.Reverse(ids)]);
        todas.Itens[0].AutorId.Should().Be(_pedro);
        todas.Itens[0].AutorNome.Should().Be("Pedro");
        todas.Itens[0].NumeroDaVersao.Should().Be(1);
        todas.Itens[0].VersaoEscritaPorNome.Should().Be("Pedro");
        todas.Itens.Should().OnlyContain(c => !c.PodeCorrigir);
    }

    [Fact]
    public async Task Lista_traz_os_nomes_mesmo_de_usuario_excluido()
    {
        var id = await RegistrarAsync(_pedro, Base, Agora);
        await CorrigirAsync(id, _admin, "Corrigido pela Diretoria.", Agora.AddHours(1));
        await EmEscopoAsync(_admin, async sp =>
        {
            var db = sp.GetRequiredService<AppDbContext>();
            (await db.Usuarios.SingleAsync(u => u.Id == _pedro)).MarcarExcluido(Agora, _admin);
            await db.SaveChangesAsync();
            return 0;
        });

        var consulta = (await ListarAsync(null)).Itens.Should().ContainSingle().Subject;

        consulta.AutorNome.Should().Be("Pedro");
        consulta.VersaoEscritaPorNome.Should().Be("Diana Diretora");
        consulta.VersaoEscritaEm.Should().Be(Agora.AddHours(1));
        consulta.NumeroDaVersao.Should().Be(2);
        consulta.Texto.Should().Be("Corrigido pela Diretoria.");
    }

    [Fact]
    public async Task Versoes_vem_da_mais_nova_para_a_mais_antiga()
    {
        var id = await RegistrarAsync(_pedro, Base, Agora, "Primeira.");
        await CorrigirAsync(id, _admin, "Segunda.", Agora.AddHours(1));
        await CorrigirAsync(id, _pedro, "Terceira.", Agora.AddHours(2));

        var versoes = await EmEscopoAsync(null, sp =>
            sp.GetRequiredService<IProcessoConsultaRepositorio>().ListarVersoesAsync(id, default));

        versoes.Select(v => (v.Numero, v.Texto, v.EscritaPorNome, v.EscritaEm)).Should().Equal(
            (2, "Segunda.", "Diana Diretora", Agora.AddHours(1)),
            (1, "Primeira.", "Pedro", Agora));
        versoes.Should().OnlyContain(v => v.ConsultadaEm == Base);
    }

    [Fact]
    public async Task Versao_anterior_nao_pode_ser_alterada_nem_excluida()
    {
        var id = await RegistrarAsync(_pedro, Base, Agora, "Primeira.");
        await CorrigirAsync(id, _admin, "Segunda.", Agora.AddHours(1));

        foreach (var mudanca in new Action<AppDbContext, ProcessoConsultaVersao>[]
                 {
                     (db, v) => db.Entry(v).Property(x => x.Texto).CurrentValue = "Reescrita.",
                     (db, v) => db.Remove(v),
                 })
        {
            var gravar = () => EmEscopoAsync(_admin, async sp =>
            {
                var db = sp.GetRequiredService<AppDbContext>();
                var versao = await db.Set<ProcessoConsultaVersao>().SingleAsync(v => v.ConsultaId == id);
                mudanca(db, versao);
                await db.SaveChangesAsync();
                return 0;
            });

            await gravar.Should().ThrowAsync<InvalidOperationException>().WithMessage("*somente de inserção*");
        }

        (await EmEscopoAsync(null, sp => sp.GetRequiredService<AppDbContext>().Set<ProcessoConsultaVersao>()
            .IgnoreQueryFilters().AsNoTracking().SingleAsync(v => v.ConsultaId == id)))
            .Texto.Should().Be("Primeira.");
    }

    [Fact]
    public async Task Correcao_concorrente_e_recusada_pelo_xmin()
    {
        var id = await RegistrarAsync(_pedro, Base, Agora, "Primeira.");

        // Dois escopos vivos ao mesmo tempo: EmEscopoAsync aninhado, cada chamada cria o seu.
        await EmEscopoAsync(_admin, async spB =>
        {
            var b = (await spB.GetRequiredService<IProcessoConsultaRepositorio>().ObterPorIdAsync(id, default))!;

            await CorrigirAsync(id, _pedro, "Pelo Pedro.", Agora.AddHours(1));

            b.Corrigir(_admin, Base, null, DateOnly.FromDateTime(Base), "Pela Diana.", Agora.AddHours(1));
            var gravarB = () => spB.GetRequiredService<IUnidadeDeTrabalho>().SalvarAsync(default);
            // A versão 1 copiada por B bate no índice único antes de a linha da consulta chegar ao xmin; as duas
            // recusas querem dizer a mesma coisa, e o caso de uso responde as duas como conflito.
            (await gravarB.Should().ThrowAsync<Exception>()).Which.Should().Match<Exception>(e =>
                e is ExcecaoDeConcorrencia ||
                (e is ExcecaoDeConflito && ((ExcecaoDeConflito)e).Restricao == "ix_processos_consultas_versoes_consulta_id_numero"));
            return 0;
        });

        (await ListarAsync(null)).Itens.Single().Texto.Should().Be("Pelo Pedro.");
    }
}
