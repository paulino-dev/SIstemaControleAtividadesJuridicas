using AtividadesJuridicas.Application.Auditoria;
using AtividadesJuridicas.Application.Identidade;
using AtividadesJuridicas.Domain.Atividades;

namespace AtividadesJuridicas.Application.Atividades;

/// <summary>A regra de quem vê uma atividade e as respostas comuns dos casos de uso.</summary>
internal static class AcessoAAtividade
{
    public const string NaoEncontrada = "Atividade não encontrada.";
    public const string Alterada = "A atividade foi alterada por outra pessoa. Recarregue e tente novamente.";

    /// <summary>A Diretoria vê todas; os demais, só as atividades em que são responsáveis.</summary>
    public static bool PodeVer(UsuarioAutenticado ator, Atividade atividade) =>
        ator.EhDiretoria || atividade.EhResponsavel(ator.Id);

    /// <summary>
    /// A montagem única do filtro da lista, usada também pelos quadros do início. A Produção fica sempre nas
    /// atividades em que é responsável, qualquer que seja o filtro pedido, e o "Minhas" não muda nada para ela; para a
    /// Diretoria, <see cref="ListarAtividades.SomenteMinhas"/> põe o "Minhas" dela.
    /// </summary>
    public static FiltroDeAtividades Filtro(UsuarioAutenticado ator, ListarAtividades consulta, DateOnly hoje) =>
        new(consulta.Status, ator.EhDiretoria ? consulta.ResponsavelId : ator.Id, consulta.RevisorId, consulta.ClienteId,
            consulta.ProcessoId, consulta.Prazo, consulta.Busca, hoje, consulta.Grupo, consulta.SomenteUrgentes,
            ator.EhDiretoria && consulta.SomenteMinhas ? ator.Id : null);

    /// <summary>Os enums do filtro vêm de fora (a URL): valor fora do definido é filtro inválido.</summary>
    public static bool FiltroValido(ListarAtividades consulta) =>
        (consulta.Grupo is not { } grupo || Enum.IsDefined(grupo)) && (consulta.Prazo is not { } prazo || Enum.IsDefined(prazo));

    /// <summary>O usuário como a atividade o conhece: o autenticado é sempre um usuário ativo.</summary>
    public static PessoaDaAtividade Pessoa(UsuarioAutenticado ator) => new(ator.Id, ator.TipoPerfil, true);

    /// <summary>Para quem pediu, a atividade não existe; a tentativa fica registrada.</summary>
    public static Task RegistrarNegadoAsync(IAuditoria auditoria, Guid atividadeId, string requisicao) =>
        auditoria.RegistrarAsync(
            EventosDeSeguranca.AcessoNegado, "Atividade", atividadeId,
            new { requisicao, resposta = "nao_encontrado" }, ct: CancellationToken.None);
}
