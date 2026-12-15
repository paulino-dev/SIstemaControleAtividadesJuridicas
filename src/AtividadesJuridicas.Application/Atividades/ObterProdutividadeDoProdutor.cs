using AtividadesJuridicas.Application.Auditoria;
using AtividadesJuridicas.Application.Comum;
using AtividadesJuridicas.Application.Identidade;
using AtividadesJuridicas.Domain.Auditoria;

namespace AtividadesJuridicas.Application.Atividades;

/// <summary>
/// As atividades que o produtor realizou no período <c>[DeUtc, AteUtc)</c>, em UTC, separadas por complexidade.
/// Realizada é a atividade concluída em que ele é responsável; o período olha para a data da conclusão.
/// </summary>
public sealed record ObterProdutividadeDoProdutor(Guid ProdutorId, DateTime DeUtc, DateTime AteUtc)
    : IRequisicao<Resultado<ProdutividadeDoProdutor>>, IConsultaAuditavel
{
    public string TipoRecurso => "Produtividade";
    public AcaoDeAcesso Acao => AcaoDeAcesso.Visualizou;
    public Guid? RecursoId => ProdutorId;
    public string? Detalhe => DetalheDeConsulta.Serializar(new { DeUtc, AteUtc });
}

public sealed class ObterProdutividadeDoProdutorManipulador(
    IContextoDeAcesso contexto, IUsuarioRepositorio usuarios, IPerfilRepositorio perfis, IAtividadeRepositorio atividades)
    : IManipulador<ObterProdutividadeDoProdutor, Resultado<ProdutividadeDoProdutor>>
{
    public async Task<Resultado<ProdutividadeDoProdutor>> ManipularAsync(
        ObterProdutividadeDoProdutor requisicao, CancellationToken ct)
    {
        var verificacao = await AcessoAProdutividade.VerificarAsync(
            contexto, usuarios, perfis, requisicao.ProdutorId, () => ValidarPeriodo(requisicao), ct);
        if (verificacao.Falhou)
            return Resultado<ProdutividadeDoProdutor>.Falha(verificacao.Erro!.Value, verificacao.Mensagem!);

        return Resultado<ProdutividadeDoProdutor>.Ok(await AcessoAProdutividade.ConsultarAsync(
            atividades, verificacao.Produtor!, verificacao.Perfil!, requisicao.DeUtc, requisicao.AteUtc, ct));
    }

    private static string? ValidarPeriodo(ObterProdutividadeDoProdutor requisicao)
    {
        if (requisicao.DeUtc.Kind != DateTimeKind.Utc || requisicao.AteUtc.Kind != DateTimeKind.Utc
            || requisicao.DeUtc >= requisicao.AteUtc)
            return "Período inválido.";
        if (requisicao.AteUtc - requisicao.DeUtc > TimeSpan.FromDays(ProdutividadeOpcoes.PeriodoMaximoEmDias))
            return $"O período deve ter no máximo {ProdutividadeOpcoes.PeriodoMaximoEmDias} dias.";
        return null;
    }
}
