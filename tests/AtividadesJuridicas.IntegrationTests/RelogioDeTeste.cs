using AtividadesJuridicas.Application.Comum;

namespace AtividadesJuridicas.IntegrationTests;

/// <summary>Um relógio parado no instante informado, que o teste pode mudar.</summary>
public sealed class RelogioDeTeste(DateTime agora) : IRelogio
{
    public DateTime AgoraUtc { get; set; } = agora;
}
