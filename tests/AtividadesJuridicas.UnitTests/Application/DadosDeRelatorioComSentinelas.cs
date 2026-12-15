using AtividadesJuridicas.Application.Relatorios;
using AtividadesJuridicas.Application.Relatorios.Cliente;
using AtividadesJuridicas.Domain.Agenda;
using AtividadesJuridicas.Domain.Atividades;
using AtividadesJuridicas.Domain.Cadastros;
using AtividadesJuridicas.Domain.Solicitacoes;

namespace AtividadesJuridicas.UnitTests.Application;

/// <summary>
/// Dados crus do relatório do cliente para os testes: novembro de 2026 (UTC−3), emitido em 14/12/2026. Os textos que
/// a versão para o cliente não pode mostrar levam uma sentinela.
/// </summary>
public static class DadosDeRelatorioComSentinelas
{
    public static readonly DateOnly De = new(2026, 11, 1);
    public static readonly DateOnly Ate = new(2026, 11, 30);
    public static readonly DateTime Inicio = new(2026, 11, 1, 3, 0, 0, DateTimeKind.Utc);
    public static readonly DateTime Fim = new(2026, 12, 1, 3, 0, 0, DateTimeKind.Utc);
    public static readonly DateTime Agora = new(2026, 12, 14, 15, 0, 0, DateTimeKind.Utc);

    public static readonly DateTime Antes = new(2026, 10, 10, 12, 0, 0, DateTimeKind.Utc);
    public static readonly DateTime Dentro = new(2026, 11, 10, 12, 0, 0, DateTimeKind.Utc);
    public static readonly DateTime Depois = new(2026, 12, 10, 12, 0, 0, DateTimeKind.Utc);

    public const string CpfCompleto = "285.741.963-55";

    public static readonly IReadOnlyList<string> Sentinelas =
    [
        "SENTINELA-RESPONSAVEL", "SENTINELA-REVISOR", "SENTINELA-PARTICIPANTE", "SENTINELA-ANDAMENTO",
        "SENTINELA-PARTE-CONTRARIA", "SENTINELA-ATIVIDADE-DA-SOLICITACAO", "SENTINELA-EMISSOR",
        "SENTINELA-TITULO-DO-PROCESSO", "SENTINELA-EVENTO", CpfCompleto,
    ];

    public static readonly Guid ClienteId = Guid.Parse("0193b000-0000-7000-8000-000000000001");
    public static readonly Guid OutroClienteId = Guid.Parse("0193b000-0000-7000-8000-000000000002");
    public static readonly Guid ProcessoComNumero = Guid.Parse("0193b000-0000-7000-8000-000000000101");

    public static ClienteLido Cliente(string nome = "Ana Beatriz Moura") =>
        new(ClienteId, nome, TipoCliente.PessoaFisica, "28574196355");

    public static ParametrosDoRelatorioDoCliente Parametros(
        VersaoDoRelatorioDoCliente versao, string? emitidoPor = "SENTINELA-EMISSOR") =>
        new(versao, De, Ate, Inicio, Fim, Agora, emitidoPor);

    public static TransicaoLida[] Transicoes(params (DateTime Quando, StatusAtividade Status)[] transicoes) =>
        [.. transicoes.Select((t, i) => new TransicaoLida(t.Quando, i + 1, t.Status))];

    private static int _sequencia;

    public static Guid NovoId() => Guid.CreateVersion7(DateTimeOffset.UnixEpoch.AddSeconds(Interlocked.Increment(ref _sequencia)));

    public static AtividadeLida Atividade(
        string titulo, TransicaoLida[] transicoes, string? area = "Trabalhista", Guid? processoId = null,
        string? processoNumero = null, string? processoTitulo = null, DateOnly? entrega = null,
        IReadOnlyList<string>? responsaveis = null, string? revisor = null, DateTime? solicitacaoAbertaEm = null) =>
        new(NovoId(), titulo, area, processoId, processoNumero, processoTitulo, entrega, responsaveis ?? [], revisor,
            solicitacaoAbertaEm, transicoes);

    public static SolicitacaoLida Solicitacao(
        string trecho, DateTime abertaEm, DateTime? canceladaEm = null, string? atividadeTitulo = null,
        TransicaoLida[]? transicoesDaAtividade = null, UrgenciaDaSolicitacao urgencia = UrgenciaDaSolicitacao.Media,
        string solicitante = "Carla Cliente") =>
        new(NovoId(), abertaEm, solicitante, trecho, urgencia, canceladaEm, atividadeTitulo, transicoesDaAtividade);

    public static ProcessoLido Processo(
        string titulo, VinculoLido? vinculo, StatusProcesso status = StatusProcesso.Ativo, string? numero = null,
        string? parteContraria = null, Guid? id = null) =>
        new(id ?? NovoId(), titulo, numero, "Trabalhista", status, parteContraria, vinculo);

    public static EventoLido Evento(
        string titulo, DateTime inicioEm, Guid? clienteId = null, Guid? processoId = null, bool atividadeDoCliente = false,
        TipoEvento tipo = TipoEvento.Audiencia, IReadOnlyList<string>? participantes = null, string? atividadeTitulo = null,
        string? processoNumero = null, string? processoTitulo = null, string? local = null) =>
        new(NovoId(), tipo, inicioEm, titulo, local, clienteId, processoId, processoNumero, processoTitulo, atividadeTitulo,
            atividadeDoCliente, participantes ?? []);

    public static ConsultaLida Consulta(
        Guid processoId, DateTime consultadaEm, string texto, DateTime? registradaEm = null, string escritaPor = "Diana Diretora") =>
        new(NovoId(), processoId, consultadaEm, registradaEm ?? consultadaEm, new DateOnly(2026, 11, 5), texto, escritaPor,
            registradaEm ?? consultadaEm);

    public static DadosDoRelatorioDoCliente Dados(
        IReadOnlyList<AtividadeLida>? atividades = null, IReadOnlyList<ProcessoLido>? processos = null,
        IReadOnlyList<ConsultaLida>? consultas = null, IReadOnlyList<EventoLido>? eventos = null,
        IReadOnlyList<SolicitacaoLida>? solicitacoes = null, ClienteLido? cliente = null) =>
        new(cliente ?? Cliente(), atividades ?? [], processos ?? [], consultas ?? [], eventos ?? [], solicitacoes ?? []);

    /// <summary>Uma atividade de cada caso da seção 4, solicitações, processos, consultas e eventos, com as sentinelas.</summary>
    public static DadosDoRelatorioDoCliente Completo()
    {
        var vinculo = new VinculoLido(Antes, PoloProcessual.Passivo);
        var processo = Processo(
            "SENTINELA-TITULO-DO-PROCESSO", vinculo, numero: "0001234-56.2026.5.07.0001",
            parteContraria: "SENTINELA-PARTE-CONTRARIA", id: ProcessoComNumero);

        AtividadeLida[] atividades =
        [
            Atividade("Contestação", Transicoes((Antes, StatusAtividade.Criada), (Dentro, StatusAtividade.Concluida)),
                processoId: processo.Id, processoNumero: processo.NumeroCnj, processoTitulo: processo.Titulo,
                entrega: new DateOnly(2026, 11, 20), responsaveis: ["SENTINELA-RESPONSAVEL", "Bruno"],
                revisor: "SENTINELA-REVISOR", solicitacaoAbertaEm: Antes),
            Atividade("Recurso suspenso", Transicoes((Antes, StatusAtividade.Criada), (Antes.AddDays(1), StatusAtividade.Suspensa))),
            Atividade("Acordo cancelado", Transicoes((Antes, StatusAtividade.Criada), (Dentro, StatusAtividade.Cancelada))),
            Atividade("Concluída antes", Transicoes((Antes, StatusAtividade.Criada), (Antes.AddDays(2), StatusAtividade.Concluida))),
            Atividade("Criada depois", Transicoes((Depois, StatusAtividade.Criada))),
        ];

        SolicitacaoLida[] solicitacoes =
        [
            Solicitacao("Preciso da certidão.", Dentro, atividadeTitulo: "SENTINELA-ATIVIDADE-DA-SOLICITACAO",
                transicoesDaAtividade: Transicoes((Dentro.AddHours(1), StatusAtividade.Criada))),
        ];

        EventoLido[] eventos =
        [
            Evento("SENTINELA-EVENTO", Dentro, clienteId: ClienteId, participantes: ["SENTINELA-PARTICIPANTE"]),
            Evento("SENTINELA-EVENTO futuro", Agora.AddDays(5), clienteId: ClienteId),
        ];

        ConsultaLida[] consultas = [Consulta(processo.Id, Dentro, "SENTINELA-ANDAMENTO: audiência marcada.")];

        return Dados(atividades, [processo], consultas, eventos, solicitacoes);
    }

    /// <summary>Todo o texto do relatório: pares, totais, títulos, colunas, células, aviso, observação e emissor.</summary>
    public static string TodoOTexto(Relatorio relatorio) =>
        string.Join("\n",
        [
            relatorio.Titulo, relatorio.NomeDoArquivo, relatorio.Aviso ?? "", relatorio.Observacao ?? "",
            relatorio.EmitidoPor ?? "",
            .. relatorio.Cabecalho.Select(c => c.Rotulo + ": " + c.Valor),
            .. relatorio.Totais.Select(t => t.Rotulo + ": " + t.Valor),
            .. relatorio.Tabelas.SelectMany(t => new[] { t.Titulo, t.TextoDeVazio }
                .Concat(t.Colunas.Select(c => c.Titulo))
                .Concat(t.Grupos.SelectMany(g => g.Linhas.SelectMany(l => l.Select(c => c switch
                {
                    CelulaDeTexto x => x.Valor ?? "",
                    _ => c.ToString(),
                })))))
        ]);
}
