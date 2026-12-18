namespace AtividadesJuridicas.Domain.Atividades;

/// <summary>
/// O lembrete de prazo que a pessoa já viu naquele dia. É estado de leitura, não fato de negócio: não deriva de
/// <c>Entidade</c> (sem carimbos, exclusão lógica nem auditoria) e é gravado por SQL direto. A chave inclui a data de
/// entrega e a ordem da última mudança de situação, para o lembrete voltar como novo quando o prazo ou a situação
/// mudam no mesmo dia. Esta classe existe só para o mapeamento da tabela.
/// </summary>
public sealed class LembreteVisto
{
    private LembreteVisto() { }

    public Guid UsuarioId { get; private set; }

    /// <summary>O "hoje" do escritório em que o lembrete foi visto.</summary>
    public DateOnly Dia { get; private set; }

    public Guid AtividadeId { get; private set; }

    public DateOnly DataEntrega { get; private set; }

    public int OrdemSituacao { get; private set; }

    public DateTime VistoEm { get; private set; }
}
