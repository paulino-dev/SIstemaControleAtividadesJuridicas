using AtividadesJuridicas.Application.Comum;

namespace AtividadesJuridicas.Application.Relatorios;

/// <summary>
/// Desenha um relatório no formato pedido. O arquivo devolvido leva o nome (<see cref="Relatorio.NomeDoArquivo"/> com a
/// extensão do formato) e o tipo de conteúdo do formato.
/// </summary>
public interface IGeradorDeRelatorio
{
    ArquivoParaBaixar Gerar(Relatorio relatorio, FormatoDeRelatorio formato);
}
