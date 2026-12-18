using AtividadesJuridicas.Application.Comum;
using AtividadesJuridicas.Application.Identidade;
using AtividadesJuridicas.Application.Lembretes;

namespace AtividadesJuridicas.Web.Infra;

/// <summary>
/// O número de notificações novas do menu, no escopo do circuito. É o único que consulta
/// <see cref="ContarMeusLembretesNovos"/>: o layout mostra o que ele guarda e se atualiza pelo <see cref="Mudou"/>; as
/// telas que marcam lembretes como vistos pedem <see cref="AtualizarAsync"/>.
/// <list type="bullet">
/// <item>Só consulta com ator da equipe conhecido: a navegação do cliente não gera consulta nem acesso negado.</item>
/// <item>Vale a resposta do pedido mais recente; uma resposta atrasada de um pedido anterior é descartada.</item>
/// <item>Falha esconde o contador (nunca "0") até a próxima atualização; acesso negado esconde e para de consultar.</item>
/// </list>
/// </summary>
public sealed class ContadorDeLembretes(IDespachante despachante)
{
    private UsuarioAutenticado? _ator;
    private bool _parado;
    private int _ultimoPedido;

    /// <summary>Quantas notificações novas; nulo esconde o contador (ainda não consultado, falha ou sem acesso).</summary>
    public int? Novos { get; private set; }

    public event Action? Mudou;

    /// <summary>Quem está no circuito, como o layout leu. Sem ator da equipe, o contador some e não há consulta.</summary>
    public void ConhecerAtor(UsuarioAutenticado? ator)
    {
        _ator = ator;
        if (ator is not { EhInterno: true }) Mostrar(null);
    }

    public async Task AtualizarAsync()
    {
        if (_parado || _ator is not { EhInterno: true }) return;

        var pedido = ++_ultimoPedido;
        int? novos;
        try
        {
            var resultado = await despachante.EnviarAsync(new ContarMeusLembretesNovos());
            if (resultado.Erro == TipoErro.AcessoNegado) _parado = true;
            novos = resultado.Sucesso ? resultado.Valor : null;
        }
        catch (Exception)
        {
            // O contador é um aceno, não a tela: a falha (já registrada pelo despachante) só o esconde.
            novos = null;
        }

        if (pedido != _ultimoPedido) return;
        Mostrar(novos);
    }

    private void Mostrar(int? novos)
    {
        if (Novos == novos) return;
        Novos = novos;
        Mudou?.Invoke();
    }
}
