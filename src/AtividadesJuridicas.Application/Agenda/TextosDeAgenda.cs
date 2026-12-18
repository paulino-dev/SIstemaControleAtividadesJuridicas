using AtividadesJuridicas.Domain.Agenda;

namespace AtividadesJuridicas.Application.Agenda;

/// <summary>Os nomes dos tipos de evento, iguais na tela e nos relatórios.</summary>
public static class TextosDeAgenda
{
    public static string Tipo(TipoEvento tipo) => tipo switch
    {
        TipoEvento.Audiencia => "Audiência",
        TipoEvento.Reuniao => "Reunião",
        TipoEvento.Prazo => "Prazo",
        TipoEvento.Outro => "Outro",
        _ => tipo.ToString(),
    };
}
