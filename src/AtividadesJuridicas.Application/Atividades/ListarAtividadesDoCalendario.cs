using System.Globalization;
using AtividadesJuridicas.Application.Auditoria;
using AtividadesJuridicas.Application.Comum;
using AtividadesJuridicas.Application.Identidade;
using AtividadesJuridicas.Domain.Atividades;
using AtividadesJuridicas.Domain.Auditoria;

namespace AtividadesJuridicas.Application.Atividades;

public static class CalendarioDeAtividadesOpcoes
{
    public const int MaximoDePessoas = 500;

    /// <summary>Acima disso, o detalhe da auditoria leva só a quantidade, para caber nos 2.000 caracteres.</summary>
    public const int PessoasNoDetalhe = 40;
}

/// <summary>
/// As atividades com entrega em <c>[De, Ate)</c>, de no máximo 92 dias. <paramref name="PessoaIds"/> nulo é "Todas";
/// <paramref name="SemResponsavel"/> só vale com uma lista (que pode ser vazia). Fora da Diretoria, o filtro de pessoas
/// é ignorado e valem só as atividades em que o usuário é responsável.
/// </summary>
public sealed record ListarAtividadesDoCalendario(
    DateOnly De, DateOnly Ate, Guid? AreaAtuacaoId = null, bool SemArea = false,
    IReadOnlyList<Guid>? PessoaIds = null, bool SemResponsavel = false, bool IncluirEncerradasESuspensas = false)
    : IRequisicao<Resultado<IReadOnlyList<AtividadeNoCalendario>>>, IConsultaAuditavel
{
    public string TipoRecurso => "Atividade";
    public AcaoDeAcesso Acao => AcaoDeAcesso.Listou;

    // PessoaIds vai por último: com muitas pessoas, só a quantidade, e os outros campos nunca ficam cortados.
    public string? Detalhe => DetalheDeConsulta.Serializar(PessoaIds is { Count: > CalendarioDeAtividadesOpcoes.PessoasNoDetalhe }
        ? new { De, Ate, AreaAtuacaoId, SemArea, IncluirEncerradasESuspensas, SemResponsavel, PessoasQuantidade = PessoaIds.Count }
        : (object)new { De, Ate, AreaAtuacaoId, SemArea, IncluirEncerradasESuspensas, SemResponsavel, PessoaIds });
}

public sealed class ListarAtividadesDoCalendarioManipulador(
    IContextoDeAcesso contexto, IAtividadeRepositorio atividades, ICalendarioDoEscritorio calendario)
    : IManipulador<ListarAtividadesDoCalendario, Resultado<IReadOnlyList<AtividadeNoCalendario>>>
{
    /// <summary>O título em pt-BR, sem diferenciar maiúsculas nem acentos.</summary>
    private static readonly StringComparer PorTitulo = StringComparer.Create(
        CultureInfo.GetCultureInfo("pt-BR"), CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace);

    public async Task<Resultado<IReadOnlyList<AtividadeNoCalendario>>> ManipularAsync(
        ListarAtividadesDoCalendario requisicao, CancellationToken ct)
    {
        if (await contexto.ObterAsync(ct) is not { EhCliente: false } ator)
            return Falha(TipoErro.AcessoNegado, "Acesso negado.");

        if (requisicao.De >= requisicao.Ate)
            return Falha(TipoErro.Validacao, "Período inválido.");
        if (requisicao.Ate.DayNumber - requisicao.De.DayNumber > ProdutividadeOpcoes.PeriodoMaximoEmDias)
            return Falha(TipoErro.Validacao, $"O período deve ter no máximo {ProdutividadeOpcoes.PeriodoMaximoEmDias} dias.");

        if (requisicao.AreaAtuacaoId == Guid.Empty)
            return Falha(TipoErro.Validacao, "Área de atuação inválida.");
        if (requisicao.AreaAtuacaoId is not null && requisicao.SemArea)
            return Falha(TipoErro.Validacao, "Escolha uma área ou 'Sem área', não as duas.");

        IReadOnlyCollection<Guid>? pessoas = null;
        var semResponsavel = false;
        if (ator.EhDiretoria)
        {
            if (requisicao.PessoaIds is { } ids)
            {
                if (ids.Contains(Guid.Empty) || (ids.Count == 0 && !requisicao.SemResponsavel))
                    return Falha(TipoErro.Validacao, "Marque ao menos uma pessoa.");
                pessoas = ids.Distinct().ToList();
                if (pessoas.Count > CalendarioDeAtividadesOpcoes.MaximoDePessoas)
                    return Falha(TipoErro.Validacao, $"Marque no máximo {CalendarioDeAtividadesOpcoes.MaximoDePessoas} pessoas.");
                semResponsavel = requisicao.SemResponsavel;
            }
            else if (requisicao.SemResponsavel)
            {
                return Falha(TipoErro.Validacao, "Marque ao menos uma pessoa.");
            }
        }

        // Fora da Diretoria só as atividades em que se é responsável, qualquer que seja o filtro pedido.
        var filtro = new FiltroDoCalendario(
            requisicao.De, requisicao.Ate, requisicao.AreaAtuacaoId, requisicao.SemArea, pessoas, semResponsavel,
            ator.EhDiretoria ? null : ator.Id, requisicao.IncluirEncerradasESuspensas, calendario.Hoje);

        var itens = await atividades.ListarDoCalendarioAsync(filtro, ct);

        return Resultado<IReadOnlyList<AtividadeNoCalendario>>.Ok([.. itens
            .OrderBy(a => a.DataEntrega)
            .ThenBy(a => Grupo(a.Status))
            .ThenBy(a => a.Titulo, PorTitulo)
            .ThenBy(a => a.Id)]);
    }

    /// <summary>No mesmo dia: as em aberto, depois as concluídas, as suspensas e as canceladas.</summary>
    private static int Grupo(StatusAtividade status) => status switch
    {
        StatusAtividade.Concluida => 1,
        StatusAtividade.Suspensa => 2,
        StatusAtividade.Cancelada => 3,
        _ => 0,
    };

    private static Resultado<IReadOnlyList<AtividadeNoCalendario>> Falha(TipoErro erro, string mensagem) =>
        Resultado<IReadOnlyList<AtividadeNoCalendario>>.Falha(erro, mensagem);
}
