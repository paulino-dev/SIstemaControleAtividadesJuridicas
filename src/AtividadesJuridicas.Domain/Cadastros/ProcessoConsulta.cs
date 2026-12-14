using AtividadesJuridicas.Domain.Comum;

namespace AtividadesJuridicas.Domain.Cadastros;

/// <summary>
/// A consulta processual: o que a equipe encontrou ao consultar o processo no tribunal. Não faz parte do agregado
/// <see cref="Processo"/>: registrar ou corrigir uma consulta não grava o processo. Não há exclusão; a correção guarda
/// a versão substituída em <see cref="VersoesAnteriores"/>.
/// </summary>
public sealed class ProcessoConsulta : Entidade
{
    public const int TamanhoMaximoTexto = 4000;
    public const int AnoMinimo = 2000;

    private static readonly DateTime InicioDoAnoMinimo = new(AnoMinimo, 1, 1, 0, 0, 0, DateTimeKind.Utc);
    private static readonly DateOnly PrimeiroDiaDoAnoMinimo = new(AnoMinimo, 1, 1);

    private readonly List<ProcessoConsultaVersao> _versoesAnteriores = [];

    private ProcessoConsulta() { }

    public Guid ProcessoId { get; private set; }
    public Guid AutorId { get; private set; }
    public DateTime RegistradaEm { get; private set; }
    public DateTime ConsultadaEm { get; private set; }
    public DateOnly? UltimaMovimentacaoEm { get; private set; }
    public string Texto { get; private set; } = null!;
    public int NumeroDaVersao { get; private set; }
    public Guid VersaoEscritaPor { get; private set; }
    public DateTime VersaoEscritaEm { get; private set; }

    /// <summary>Versão da linha, mantida pelo banco (controle de concorrência otimista).</summary>
    [NaoAuditar]
    public uint Versao { get; private set; }

    /// <summary>As versões substituídas por correções. Só recebe acréscimos; não é carregada para corrigir.</summary>
    public IReadOnlyCollection<ProcessoConsultaVersao> VersoesAnteriores => _versoesAnteriores;

    /// <param name="diaDaConsulta">O dia da consulta no fuso do escritório; só valida a data da movimentação.</param>
    public static ProcessoConsulta Registrar(
        Guid processoId, Guid autorId, DateTime consultadaEmUtc, DateOnly? ultimaMovimentacaoEm, DateOnly diaDaConsulta,
        string texto, DateTime agoraUtc)
    {
        if (processoId == Guid.Empty) throw new ArgumentException("Informe o processo.", nameof(processoId));
        if (autorId == Guid.Empty) throw new ArgumentException("Informe o autor.", nameof(autorId));

        var (consultadaEm, aparado) = Validar(consultadaEmUtc, ultimaMovimentacaoEm, diaDaConsulta, texto, agoraUtc);

        return new ProcessoConsulta
        {
            ProcessoId = processoId,
            AutorId = autorId,
            RegistradaEm = agoraUtc,
            ConsultadaEm = consultadaEm,
            UltimaMovimentacaoEm = ultimaMovimentacaoEm,
            Texto = aparado,
            NumeroDaVersao = 1,
            VersaoEscritaPor = autorId,
            VersaoEscritaEm = agoraUtc,
        };
    }

    /// <summary>
    /// Substitui a versão vigente, guardando-a em <see cref="VersoesAnteriores"/>. Devolve se houve mudança: sem
    /// mudança (com o texto aparado e a hora truncada ao minuto), nada é alterado e nenhuma versão é criada.
    /// Quem pode corrigir e a versão vista são conferidos pelo caso de uso.
    /// </summary>
    public bool Corrigir(
        Guid escritorId, DateTime consultadaEmUtc, DateOnly? ultimaMovimentacaoEm, DateOnly diaDaConsulta, string texto,
        DateTime agoraUtc)
    {
        if (escritorId == Guid.Empty) throw new ArgumentException("Informe quem corrige.", nameof(escritorId));

        var (consultadaEm, aparado) = Validar(consultadaEmUtc, ultimaMovimentacaoEm, diaDaConsulta, texto, agoraUtc);

        if (consultadaEm == ConsultadaEm && ultimaMovimentacaoEm == UltimaMovimentacaoEm && aparado == Texto)
            return false;

        _versoesAnteriores.Add(new ProcessoConsultaVersao(
            Id, NumeroDaVersao, ConsultadaEm, UltimaMovimentacaoEm, Texto, VersaoEscritaPor, VersaoEscritaEm));

        ConsultadaEm = consultadaEm;
        UltimaMovimentacaoEm = ultimaMovimentacaoEm;
        Texto = aparado;
        NumeroDaVersao++;
        VersaoEscritaPor = escritorId;
        VersaoEscritaEm = agoraUtc;
        return true;
    }

    private static (DateTime ConsultadaEm, string Texto) Validar(
        DateTime consultadaEmUtc, DateOnly? ultimaMovimentacaoEm, DateOnly diaDaConsulta, string texto, DateTime agoraUtc)
    {
        if (consultadaEmUtc.Kind != DateTimeKind.Utc)
            throw new ArgumentException("A data da consulta deve estar em UTC.", nameof(consultadaEmUtc));
        if (agoraUtc.Kind != DateTimeKind.Utc)
            throw new ArgumentException("A data deve estar em UTC.", nameof(agoraUtc));

        if (string.IsNullOrWhiteSpace(texto)) throw new ExcecaoDeDominio("Escreva o andamento encontrado.");
        var aparado = texto.Trim();
        if (aparado.Length > TamanhoMaximoTexto)
            throw new ExcecaoDeDominio("O andamento deve ter até 4.000 caracteres.");

        var consultadaEm = new DateTime(
            consultadaEmUtc.Ticks - consultadaEmUtc.Ticks % TimeSpan.TicksPerMinute, DateTimeKind.Utc);
        if (consultadaEm > agoraUtc)
            throw new ExcecaoDeDominio("A data da consulta não pode estar no futuro.");
        if (consultadaEm < InicioDoAnoMinimo)
            throw new ExcecaoDeDominio("A data da consulta deve ser a partir do ano 2000.");

        if (ultimaMovimentacaoEm is { } movimentacao)
        {
            if (movimentacao < PrimeiroDiaDoAnoMinimo)
                throw new ExcecaoDeDominio("A data da última movimentação deve ser a partir do ano 2000.");
            if (movimentacao > diaDaConsulta)
                throw new ExcecaoDeDominio("A última movimentação não pode ser posterior à data da consulta.");
        }

        return (consultadaEm, aparado);
    }
}
