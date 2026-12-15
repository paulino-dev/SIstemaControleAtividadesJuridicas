using AtividadesJuridicas.Web.Components.Atividades;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Routing;

namespace AtividadesJuridicas.Web.Infra;

/// <summary>
/// O filtro aplicado no calendário de atividades. <paramref name="Pessoas"/> nulo: quem não é da Diretoria, que não
/// filtra por pessoas.
/// </summary>
public sealed record FiltroDoCalendarioAplicado(
    Guid? AreaAtuacaoId, bool SemArea, PessoasDoCalendario? Pessoas, bool IncluirEncerradasESuspensas);

/// <summary>
/// O filtro e o último período do calendário de atividades, guardados na conexão enquanto o usuário está na seção
/// Atividades (a lista, o calendário, a ficha e as telas da atividade). Sair da seção, ou clicar no item "Atividades"
/// do menu, apaga os dois. Vive no escopo do circuito, como <see cref="Recados"/>: o F5 começa vazio.
/// </summary>
public sealed class CalendarioDeAtividadesGuardado : IDisposable
{
    private readonly NavigationManager _navegacao;

    public CalendarioDeAtividadesGuardado(NavigationManager navegacao)
    {
        _navegacao = navegacao;
        _navegacao.LocationChanged += AoNavegar;
    }

    public FiltroDoCalendarioAplicado? Filtro { get; private set; }

    public PeriodoDoCalendario? Periodo { get; private set; }

    public void Guardar(FiltroDoCalendarioAplicado filtro) => Filtro = filtro;

    public void Guardar(PeriodoDoCalendario periodo) => Periodo = periodo;

    public void Limpar()
    {
        Filtro = null;
        Periodo = null;
    }

    /// <summary>O endereço do botão "Calendário": o do último período guardado, ou o mês de hoje.</summary>
    public string Endereco => Periodo?.Endereco ?? PeriodoDoCalendario.Rota;

    public void Dispose() => _navegacao.LocationChanged -= AoNavegar;

    private void AoNavegar(object? remetente, LocationChangedEventArgs e)
    {
        if (!NaSecao(_navegacao.ToBaseRelativePath(e.Location))) Limpar();
    }

    // O primeiro trecho do caminho, sem a consulta nem o fragmento, é "atividades".
    private static bool NaSecao(string relativo)
    {
        var caminho = relativo.Split('?', '#')[0];
        var primeiro = caminho.Split('/')[0];
        return string.Equals(primeiro, "atividades", StringComparison.OrdinalIgnoreCase);
    }
}
