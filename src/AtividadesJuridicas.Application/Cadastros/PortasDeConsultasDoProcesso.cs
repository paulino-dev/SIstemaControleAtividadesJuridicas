using AtividadesJuridicas.Domain.Cadastros;

namespace AtividadesJuridicas.Application.Cadastros;

public static class ConsultasDoProcessoOpcoes
{
    /// <summary>Quantas consultas a ficha mostra antes de "Mostrar todas".</summary>
    public const int Primeiras = 10;

    public const string NaoEncontrada = "Consulta não encontrada.";
    public const string Alterada = "Esta consulta foi corrigida por outra pessoa. Confira a versão atual.";
    public const string SoAutorOuDiretoria = "Só quem registrou a consulta e a Diretoria podem corrigi-la.";
    public const string ForaDeUtc = "A data da consulta deve estar em UTC.";
}

/// <summary>
/// Uma consulta processual como a ficha a mostra. Os nomes são nulos quando o usuário não é encontrado (o excluído
/// logicamente continua vindo). <paramref name="PodeCorrigir"/> depende de quem pede: o repositório o devolve falso
/// e o caso de uso o preenche.
/// </summary>
public sealed record ConsultaDoProcessoDetalhe(
    Guid Id, DateTime ConsultadaEm, DateOnly? UltimaMovimentacaoEm, string Texto, Guid AutorId, string? AutorNome,
    DateTime RegistradaEm, int NumeroDaVersao, string? VersaoEscritaPorNome, DateTime VersaoEscritaEm, bool PodeCorrigir);

/// <summary>As consultas pedidas e o total do processo, para o "Mostrar todas (N)" e a aba.</summary>
public sealed record ListaDeConsultasDoProcesso(IReadOnlyList<ConsultaDoProcessoDetalhe> Itens, int Total);

/// <summary>Uma versão substituída por correção; o nome de quem a escreveu é nulo se o usuário não é encontrado.</summary>
public sealed record VersaoDaConsultaDetalhe(
    int Numero, DateTime ConsultadaEm, DateOnly? UltimaMovimentacaoEm, string Texto, string? EscritaPorNome, DateTime EscritaEm);

public interface IProcessoConsultaRepositorio
{
    void Adicionar(ProcessoConsulta consulta);

    /// <summary>A consulta, sem as versões anteriores (a correção só acrescenta).</summary>
    Task<ProcessoConsulta?> ObterPorIdAsync(Guid id, CancellationToken ct);

    /// <summary>
    /// Da mais recente para a mais antiga (consulta, registro e identificador, todos decrescentes), até
    /// <paramref name="limite"/> itens (nulo: todas), com o total do processo.
    /// </summary>
    Task<ListaDeConsultasDoProcesso> ListarDoProcessoAsync(Guid processoId, int? limite, CancellationToken ct);

    /// <summary>As versões anteriores, da mais nova para a mais antiga.</summary>
    Task<IReadOnlyList<VersaoDaConsultaDetalhe>> ListarVersoesAsync(Guid consultaId, CancellationToken ct);
}
