using System.Globalization;
using AtividadesJuridicas.Application.Lembretes;
using AtividadesJuridicas.Domain.Atividades;

namespace AtividadesJuridicas.Web.Components.Notificacoes;

/// <summary>
/// Os textos dos lembretes de prazo: o prazo ("Venceu há 3 dias", "Vence na segunda-feira, 21/12"), a razão, o número
/// do contador e o que o leitor de tela ouve ao lado dele. O domínio decide só o tipo; os textos ficam aqui.
/// </summary>
public static class RotulosDeLembrete
{
    private static readonly CultureInfo Cultura = CultureInfo.GetCultureInfo("pt-BR");

    /// <summary>A lista sem lembretes, na página e no quadro do Início.</summary>
    public const string Vazio = "Nenhum prazo vencido, para hoje ou para o próximo dia útil.";

    /// <summary>"Marcar todos" com a lista de outro dia (a tela ficou aberta na virada): nada foi marcado.</summary>
    public const string OutroDia = "A lista era de outro dia, e nada foi marcado. Confira os lembretes de hoje.";

    /// <summary>O texto do prazo, visto em <paramref name="hoje"/> (o dia da lista).</summary>
    public static string Prazo(LembreteDoDia lembrete, DateOnly hoje) => lembrete.Tipo switch
    {
        TipoDeLembrete.Vencida => lembrete.DiasDeAtraso <= 1 ? "Venceu ontem" : $"Venceu há {lembrete.DiasDeAtraso} dias",
        TipoDeLembrete.VenceHoje => "Vence hoje",
        _ when lembrete.DataEntrega == hoje.AddDays(1) => "Vence amanhã",
        // Sábado e domingo pedem "no"; os dias de semana ("segunda-feira"…) pedem "na".
        _ => $"Vence {Artigo(lembrete.DataEntrega.DayOfWeek)} {Cultura.DateTimeFormat.GetDayName(lembrete.DataEntrega.DayOfWeek)}, " +
             lembrete.DataEntrega.ToString("dd/MM", Cultura),
    };

    public static string Razao(RazaoDoLembrete razao) => razao switch
    {
        RazaoDoLembrete.NaoDistribuida => "Ainda não distribuída",
        RazaoDoLembrete.PartePendente => "Sua parte está pendente",
        RazaoDoLembrete.AguardaRevisao => "Aguarda a sua revisão",
        RazaoDoLembrete.SemNinguemAtivo => "Sem ninguém ativo para agir",
        _ => throw new ArgumentOutOfRangeException(nameof(razao), razao, "Razão desconhecida."),
    };

    /// <summary>O número da pílula e do selo: até 99, e "99+" acima disso.</summary>
    public static string Contador(int novos) => novos > 99 ? "99+" : novos.ToString(Cultura);

    /// <summary>O texto só para o leitor de tela, ao lado do número (que fica escondido dele).</summary>
    public static string ParaLeitor(int novos) =>
        novos == 1 ? ", 1 notificação nova" : $", {novos.ToString(Cultura)} notificações novas";

    /// <summary>O subtítulo da página: "5 lembretes · 2 novos"; sem lembretes, "Nenhum lembrete".</summary>
    public static string Subtitulo(int total, int novos) => total switch
    {
        0 => "Nenhum lembrete",
        _ => $"{total} {(total == 1 ? "lembrete" : "lembretes")} · " +
             (novos switch { 0 => "nenhum novo", 1 => "1 novo", _ => $"{novos} novos" }),
    };

    private static string Artigo(DayOfWeek dia) => dia is DayOfWeek.Saturday or DayOfWeek.Sunday ? "no" : "na";
}
