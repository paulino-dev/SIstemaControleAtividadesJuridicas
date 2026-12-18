using AtividadesJuridicas.Application;
using AtividadesJuridicas.Infrastructure;
using AtividadesJuridicas.Infrastructure.Persistencia;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace AtividadesJuridicas.IntegrationTests;

/// <summary>
/// A migration da tabela dos lembretes vistos: só estado de leitura, sem auditoria, com a chave na ordem da consulta
/// (usuário e dia primeiro) e as duas FKs restritas.
/// </summary>
[Collection(ColecaoBanco.Nome)]
public class MigracaoDosLembretesVistosTests(BancoFixture banco) : IAsyncLifetime
{
    private const string Anterior = "UrgenciaDaAtividade";
    private const string Migration = "LembretesVistos";

    private readonly string _conexao = banco.NovaConexao();
    private readonly string _pasta = Path.Combine(Path.GetTempPath(), "atividades-testes", Guid.NewGuid().ToString("N"));
    private ServiceProvider _raiz = null!;

    public Task InitializeAsync()
    {
        _raiz = new ServiceCollection()
            .AddApplication()
            .AddInfrastructure(_ => _conexao, _ => _pasta, criarPastaDeArquivos: true)
            .BuildServiceProvider();
        return Task.CompletedTask;
    }

    public async Task DisposeAsync()
    {
        try
        {
            await _raiz.DisposeAsync();
            if (Directory.Exists(_pasta)) Directory.Delete(_pasta, recursive: true);
        }
        finally
        {
            await banco.RemoverAsync(_conexao);
        }
    }

    [Fact]
    public async Task Tabela_tem_a_chave_e_as_fks_restritas()
    {
        await MigrarAsync(Migration);

        var chave = (string)(await ComandoAsync(
            "SELECT string_agg(a.attname, ',' ORDER BY k.ordem) " +
            "FROM pg_constraint c " +
            "CROSS JOIN LATERAL unnest(c.conkey) WITH ORDINALITY AS k(coluna, ordem) " +
            "JOIN pg_attribute a ON a.attrelid = c.conrelid AND a.attnum = k.coluna " +
            "WHERE c.conrelid = 'lembretes_vistos'::regclass AND c.contype = 'p'"))!;
        chave.Should().Be("usuario_id,dia,atividade_id,data_entrega,ordem_situacao");

        (await ComandoAsync("SELECT confdeltype FROM pg_constraint WHERE conrelid = 'lembretes_vistos'::regclass " +
            "AND contype = 'f' AND confrelid = 'usuarios'::regclass")).Should().Be('r');
        (await ComandoAsync("SELECT confdeltype FROM pg_constraint WHERE conrelid = 'lembretes_vistos'::regclass " +
            "AND contype = 'f' AND confrelid = 'atividades'::regclass")).Should().Be('r');

        (await ComandoAsync("SELECT string_agg(column_name || ':' || data_type || ':' || is_nullable, ',' " +
            "ORDER BY ordinal_position) FROM information_schema.columns WHERE table_name = 'lembretes_vistos'"))
            .Should().Be("usuario_id:uuid:NO,dia:date:NO,atividade_id:uuid:NO,data_entrega:date:NO," +
                "ordem_situacao:integer:NO,visto_em:timestamp with time zone:NO");
    }

    [Fact]
    public async Task Down_remove_a_tabela()
    {
        await MigrarAsync(Migration);

        await MigrarAsync(Anterior);

        (await ComandoAsync("SELECT count(*) FROM information_schema.tables WHERE table_name = 'lembretes_vistos'"))
            .Should().Be(0L);
    }

    private async Task MigrarAsync(string alvo)
    {
        await using var escopo = _raiz.CreateAsyncScope();
        await escopo.ServiceProvider.GetRequiredService<AppDbContext>().GetService<IMigrator>().MigrateAsync(alvo);
    }

    private async Task<object?> ComandoAsync(string sql)
    {
        await using var conexao = new NpgsqlConnection(_conexao);
        await conexao.OpenAsync();
        await using var comando = conexao.CreateCommand();
        comando.CommandText = sql;
        return await comando.ExecuteScalarAsync();
    }
}
