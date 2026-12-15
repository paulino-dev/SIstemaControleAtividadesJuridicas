using System.Text.RegularExpressions;
using AtividadesJuridicas.Application.Relatorios;
using UglyToad.PdfPig;

namespace AtividadesJuridicas.IntegrationTests;

/// <summary>Relatórios de exemplo para os testes dos geradores, e a leitura do PDF gerado (pelo texto, nunca pelos bytes).</summary>
public static partial class RelatorioDeExemplo
{
    public static readonly DateTime EmitidoEm = new(2026, 11, 5, 14, 7, 0);

    public static readonly ColunaDoRelatorio Titulo = new("Título", TipoDeColuna.Texto, 3);
    public static readonly ColunaDoRelatorio Entrega = new("Entrega combinada", TipoDeColuna.Data, 1.2f);
    public static readonly ColunaDoRelatorio Quando = new("Registrado em", TipoDeColuna.DataHora, 1.5f);
    public static readonly ColunaDoRelatorio Atraso = new("Dias de atraso", TipoDeColuna.Numero, 1, "No prazo");

    public static IReadOnlyList<CelulaDoRelatorio> Linha(string titulo, DateOnly? entrega, DateTime? quando, int? atraso) =>
        [new CelulaDeTexto(titulo), new CelulaDeData(entrega), new CelulaDeDataHora(quando), new CelulaDeNumero(atraso)];

    /// <summary>Uma tabela agrupada com dois grupos com linhas e um vazio.</summary>
    public static TabelaDoRelatorio Agrupada(int linhasNoPrimeiro = 2) => new(
        "Atividades concluídas",
        [Titulo, Entrega, Quando, Atraso],
        [
            new GrupoDaTabela("Complexidade 1", [.. Enumerable.Range(1, linhasNoPrimeiro).Select(i =>
                Linha($"Petição {i}", new DateOnly(2026, 11, 3), new DateTime(2026, 11, 4, 9, 30, 0), i == 1 ? 0 : 2))]),
            new GrupoDaTabela("Complexidade 2", []),
            new GrupoDaTabela("Complexidade 3", [Linha("Recurso", null, null, null)]),
        ],
        "Nenhuma atividade.",
        RotuloDoGrupo: "Complexidade");

    public static Relatorio Com(
        IReadOnlyList<TabelaDoRelatorio>? tabelas = null, string titulo = "Relatório de produtividade",
        string? emitidoPor = "Diana Diretora", string? aviso = null, string? observacao = "Números calculados na emissão.",
        OrientacaoDoRelatorio orientacao = OrientacaoDoRelatorio.Paisagem) => new(
        titulo, "produtividade-pedro-2026-11", orientacao,
        [new ItemDoCabecalho("Produtor", "Pedro Produção"), new ItemDoCabecalho("Período", "novembro/2026")],
        [new TotalDoRelatorio("Complexidade 1", 2), new TotalDoRelatorio("Total", 3, true), new TotalDoRelatorio("Entregues com atraso", 1)],
        tabelas ?? [Agrupada()],
        EmitidoEm, emitidoPor, aviso, observacao);

    /// <summary>O texto de cada página do PDF, com os espaços colapsados.</summary>
    public static IReadOnlyList<string> Paginas(byte[] pdf)
    {
        using var documento = PdfDocument.Open(pdf);
        return [.. documento.GetPages().Select(p => Espacos().Replace(string.Join(' ', p.GetWords().Select(w => w.Text)), " "))];
    }

    public static string Texto(byte[] pdf) => string.Join(' ', Paginas(pdf));

    [GeneratedRegex(@"\s+")]
    private static partial Regex Espacos();
}
