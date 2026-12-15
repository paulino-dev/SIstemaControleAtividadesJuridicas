using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.WebUtilities;

namespace AtividadesJuridicas.Web.Infra;

/// <summary>
/// O pedido de abrir o diálogo de Minha senha pelo endereço: o favorito antigo de <c>/minha-senha</c> leva ao Início com
/// <c>?abrir=minha-senha</c>, e o layout abre o diálogo e tira o pedido do endereço. O pedido é de mão única: só o Início
/// e só o valor exato contam, e o diálogo aberto nunca o escreve de volta no endereço.
/// </summary>
public static class AberturaDaMinhaSenha
{
    public const string Parametro = "abrir";

    public const string Valor = "minha-senha";

    /// <summary>O destino do endereço antigo de Minha senha.</summary>
    public const string Endereco = "/?" + Parametro + "=" + Valor;

    /// <summary>
    /// O caminho relativo à base (o de <c>NavigationManager.ToBaseRelativePath</c>, com a consulta) pede o diálogo: o
    /// Início (caminho vazio) com <c>abrir=minha-senha</c>, comparado letra a letra.
    /// </summary>
    public static bool Pede(string caminhoRelativo)
    {
        var (caminho, consulta) = Separar(caminhoRelativo);
        return caminho.Length == 0
            && QueryHelpers.ParseQuery(consulta).TryGetValue(Parametro, out var valores)
            && valores.Any(v => string.Equals(v, Valor, StringComparison.Ordinal));
    }

    /// <summary>O mesmo caminho relativo sem o parâmetro <c>abrir</c>, com os outros na ordem; sem consulta que sobre, só o caminho.</summary>
    public static string SemOPedido(string caminhoRelativo)
    {
        var (caminho, consulta) = Separar(caminhoRelativo);
        var resto = QueryHelpers.ParseQuery(consulta)
            .Where(p => !string.Equals(p.Key, Parametro, StringComparison.Ordinal))
            .SelectMany(p => p.Value.Select(v => new KeyValuePair<string, string?>(p.Key, v)));
        return caminho + QueryString.Create(resto).ToUriComponent();
    }

    // O caminho e a consulta (com o "?"); o fragmento fica de fora.
    private static (string Caminho, string Consulta) Separar(string caminhoRelativo)
    {
        var semFragmento = caminhoRelativo.Split('#', 2)[0];
        var interrogacao = semFragmento.IndexOf('?');
        return interrogacao < 0
            ? (semFragmento, string.Empty)
            : (semFragmento[..interrogacao], semFragmento[interrogacao..]);
    }
}
