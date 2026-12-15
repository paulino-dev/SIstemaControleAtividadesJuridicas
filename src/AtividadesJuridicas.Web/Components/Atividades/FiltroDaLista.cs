using AtividadesJuridicas.Application.Atividades;

namespace AtividadesJuridicas.Web.Components.Atividades;

/// <summary>
/// O filtro aplicado da lista de atividades: o que a lista está mostrando. Só o "Buscar", o "Filtrar" do painel, os
/// chips e o endereço o trocam; a consulta lê só ele.
/// </summary>
public sealed record FiltroDaLista(
    string? Busca, FiltroDeSituacao Situacao, PrazoDoFiltro? Prazo, bool SomenteUrgentes, bool SomenteMinhas,
    Guid? ResponsavelId, Guid? RevisorId)
{
    public static readonly FiltroDaLista Nenhum = new(null, FiltroDeSituacao.Todas, null, false, false, null, null);

    /// <summary>A consulta da página pedida com este filtro.</summary>
    public ListarAtividades Consulta(int pagina) => new(
        Situacao.Status, ResponsavelId, RevisorId, null, null, Prazo, Busca, pagina, Situacao.Grupo, SomenteUrgentes,
        SomenteMinhas);

    /// <summary>
    /// Algum filtro do painel está aplicado: situação ou grupo, prazo, "Só urgentes", "Só as minhas", responsável ou
    /// revisor. A busca não conta: ela tem campo próprio à vista. Sem nenhum, o chip "Todas" fica pressionado.
    /// </summary>
    public bool TemFiltroDoPainel =>
        Situacao != FiltroDeSituacao.Todas || Prazo is not null || SomenteUrgentes || SomenteMinhas
        || ResponsavelId is not null || RevisorId is not null;

    /// <summary>Algum filtro aplicado, a busca inclusive: a linha de filtros aparece.</summary>
    public bool TemAlgumFiltro => TemFiltroDoPainel || !string.IsNullOrWhiteSpace(Busca);
}
