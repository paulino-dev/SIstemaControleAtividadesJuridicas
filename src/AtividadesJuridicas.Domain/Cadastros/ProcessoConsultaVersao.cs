using AtividadesJuridicas.Domain.Comum;

namespace AtividadesJuridicas.Domain.Cadastros;

/// <summary>
/// Uma versão de <see cref="ProcessoConsulta"/> substituída por uma correção, com quem a escreveu e quando. Só é
/// criada pela correção e nunca é alterada nem excluída (a gravação também recusa).
/// </summary>
public sealed class ProcessoConsultaVersao : Entidade
{
    private ProcessoConsultaVersao() { }

    internal ProcessoConsultaVersao(
        Guid consultaId, int numero, DateTime consultadaEm, DateOnly? ultimaMovimentacaoEm, string texto, Guid escritaPor,
        DateTime escritaEm)
    {
        ConsultaId = consultaId;
        Numero = numero;
        ConsultadaEm = consultadaEm;
        UltimaMovimentacaoEm = ultimaMovimentacaoEm;
        Texto = texto;
        EscritaPor = escritaPor;
        EscritaEm = escritaEm;
    }

    public Guid ConsultaId { get; private set; }

    /// <summary>O número que esta versão tinha na consulta (1, 2, …).</summary>
    public int Numero { get; private set; }

    public DateTime ConsultadaEm { get; private set; }
    public DateOnly? UltimaMovimentacaoEm { get; private set; }
    public string Texto { get; private set; } = null!;
    public Guid EscritaPor { get; private set; }
    public DateTime EscritaEm { get; private set; }
}
