using AtividadesJuridicas.Domain.Agenda;
using AtividadesJuridicas.Domain.Cadastros;
using AtividadesJuridicas.Domain.Solicitacoes;

namespace AtividadesJuridicas.Application.Relatorios.Cliente;

public enum VersaoDoRelatorioDoCliente { ParaOCliente = 1, Interna = 2 }

/// <summary><paramref name="Documento"/>: o CPF ou o CNPJ guardado, sem pontuação; nulo sem documento.</summary>
public sealed record ClienteLido(Guid Id, string Nome, TipoCliente Tipo, string? Documento);

/// <summary>
/// Uma atividade viva do cliente, candidata ao período. Sem descrição, direcionamento nem motivo: o que o relatório não
/// mostra nem chega aqui. <paramref name="Responsaveis"/>: os nomes, em qualquer ordem.
/// </summary>
public sealed record AtividadeLida(
    Guid Id, string Titulo, string? AreaNome, Guid? ProcessoId, string? ProcessoNumero, string? ProcessoTitulo,
    DateOnly? DataEntrega, IReadOnlyList<string> Responsaveis, string? RevisorNome, DateTime? SolicitacaoAbertaEm,
    IReadOnlyList<TransicaoLida> Transicoes);

/// <summary>
/// O vínculo do cliente com um processo. <paramref name="MaisAntigoEm"/>: a criação do mais antigo de todos os vínculos
/// do par, vivos ou removidos. <paramref name="PoloVivo"/>: o polo do vínculo vivo hoje; nulo sem vínculo vivo.
/// </summary>
public sealed record VinculoLido(DateTime MaisAntigoEm, PoloProcessual? PoloVivo);

/// <summary>Um processo vivo ligado ao cliente por vínculo (vivo ou removido) ou por atividade.</summary>
public sealed record ProcessoLido(
    Guid Id, string Titulo, string? NumeroCnj, string? AreaNome, StatusProcesso Status, string? ParteContraria,
    VinculoLido? Vinculo);

/// <summary>A consulta vigente de um processo, com quem escreveu o texto da versão vigente.</summary>
public sealed record ConsultaLida(
    Guid Id, Guid ProcessoId, DateTime ConsultadaEm, DateTime RegistradaEm, DateOnly? UltimaMovimentacaoEm, string Texto,
    string EscritaPor, DateTime EscritaEm);

/// <summary>
/// Um evento vivo candidato. <paramref name="AtividadeEhDoCliente"/>: a atividade ligada é uma atividade viva do cliente.
/// <paramref name="Participantes"/>: os nomes, em qualquer ordem.
/// </summary>
public sealed record EventoLido(
    Guid Id, TipoEvento Tipo, DateTime InicioEm, string Titulo, string? Local, Guid? ClienteId, Guid? ProcessoId,
    string? ProcessoNumero, string? ProcessoTitulo, string? AtividadeTitulo, bool AtividadeEhDoCliente,
    IReadOnlyList<string> Participantes);

/// <summary>
/// Uma solicitação viva do cliente aberta no período. <paramref name="Trecho"/>: o trecho do portal.
/// <paramref name="AtividadeTitulo"/> e <paramref name="TransicoesDaAtividade"/>: da atividade viva ligada, se houver.
/// </summary>
public sealed record SolicitacaoLida(
    Guid Id, DateTime AbertaEm, string SolicitanteNome, string Trecho, UrgenciaDaSolicitacao Urgencia,
    DateTime? CanceladaEm, string? AtividadeTitulo, IReadOnlyList<TransicaoLida>? TransicoesDaAtividade);

/// <summary>Os dados crus que o montador recebe. Os filtros finos (período, versão) são dele.</summary>
public sealed record DadosDoRelatorioDoCliente(
    ClienteLido Cliente, IReadOnlyList<AtividadeLida> Atividades, IReadOnlyList<ProcessoLido> Processos,
    IReadOnlyList<ConsultaLida> Consultas, IReadOnlyList<EventoLido> Eventos, IReadOnlyList<SolicitacaoLida> Solicitacoes);

/// <summary>
/// O pedido já validado. <paramref name="InicioUtc"/> e <paramref name="FimUtc"/>: o período <c>[inicio, fim)</c>.
/// <paramref name="AgoraUtc"/>: o instante da emissão. <paramref name="EmitidoPor"/>: o nome de quem emite (só a
/// interna o mostra).
/// </summary>
public sealed record ParametrosDoRelatorioDoCliente(
    VersaoDoRelatorioDoCliente Versao, DateOnly De, DateOnly Ate, DateTime InicioUtc, DateTime FimUtc, DateTime AgoraUtc,
    string? EmitidoPor);

/// <summary>A leitura dos dados do relatório do cliente, sem rastreamento e sem os textos que ele não mostra.</summary>
public interface IDadosDoRelatorioDoCliente
{
    /// <summary>O cliente vivo; nulo se não existe ou foi excluído.</summary>
    Task<ClienteLido?> ObterClienteAsync(Guid clienteId, CancellationToken ct);

    Task<DadosDoRelatorioDoCliente> LerAsync(ClienteLido cliente, DateTime inicioUtc, DateTime fimUtc, CancellationToken ct);
}
