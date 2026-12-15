using System.Globalization;
using AtividadesJuridicas.Application.Comum;
using AtividadesJuridicas.Application.Relatorios;

namespace AtividadesJuridicas.Application.Atividades;

/// <summary>
/// Monta o relatório de produtividade de um produtor num mês (spec da exportação, seção 7.4). Puro: recebe os dados já
/// buscados e devolve o modelo neutro, com as datas no fuso do escritório.
/// </summary>
public static class MontadorDoRelatorioDeProdutividade
{
    public const string Titulo = "Relatório de produtividade";
    public const string TituloDaTabela = "Atividades concluídas";
    public const string RotuloDoGrupo = "Complexidade";
    public const string TextoDeVazio = "Nenhuma atividade.";
    public const string NoPrazo = "No prazo";
    public const string EntreguesComAtraso = "Entregues com atraso";

    public const string Observacao =
        "Números calculados na emissão: uma atividade reaberta, excluída ou com a complexidade alterada muda meses " +
        "já passados. Dias de atraso contam do dia da entrega combinada atual até o dia em que o produtor concluiu " +
        "a parte dele; a data de entrega pode ter sido repactuada.";

    private const string PrefixoDoArquivo = "produtividade";

    private static readonly IReadOnlyList<ColunaDoRelatorio> Colunas =
    [
        new("Título", TipoDeColuna.Texto, 3),
        new("Cliente", TipoDeColuna.Texto, 2),
        new("Processo", TipoDeColuna.Texto, 3),
        new("Área", TipoDeColuna.Texto, 1.5f),
        new("Entrega combinada", TipoDeColuna.Data, 1.2f),
        new("Parte concluída em", TipoDeColuna.Data, 1.2f),
        new("Concluída em", TipoDeColuna.Data, 1.2f),
        new("Dias de atraso", TipoDeColuna.Numero, 1, NoPrazo),
    ];

    public static Relatorio Montar(
        ProdutividadeDoProdutor produtividade, DateOnly mes, ICalendarioDoEscritorio calendario, DateTime emitidoEmUtc,
        string? emitidoPor)
    {
        ArgumentNullException.ThrowIfNull(produtividade);
        ArgumentNullException.ThrowIfNull(calendario);

        var atrasos = produtividade.Grupos.SelectMany(g => g.Atividades)
            .Count(a => DiasDeAtraso(a.DataEntrega, a.ParteConcluidaEm, calendario) > 0);

        var grupos = produtividade.Grupos
            .Select(g => new GrupoDaTabela(
                TextosDeProdutividade.Coluna(g.Complexidade),
                [.. g.Atividades.Select(a => Linha(a, calendario))]))
            .ToList();

        var produtor = produtividade.Ativo ? produtividade.ProdutorNome : produtividade.ProdutorNome + " (inativo)";

        return new Relatorio(
            Titulo,
            NomeDoArquivo(produtividade.ProdutorNome, mes),
            OrientacaoDoRelatorio.Paisagem,
            [new ItemDoCabecalho("Produtor", produtor), new ItemDoCabecalho("Período", TextosDeProdutividade.Mes(mes))],
            [
                .. produtividade.Grupos.Select(g => new TotalDoRelatorio(TextosDeProdutividade.Coluna(g.Complexidade), g.Total)),
                new TotalDoRelatorio("Total", produtividade.Total, Destaque: true),
                new TotalDoRelatorio(EntreguesComAtraso, atrasos),
            ],
            [new TabelaDoRelatorio(TituloDaTabela, Colunas, grupos, TextoDeVazio, RotuloDoGrupo)],
            calendario.ParaLocal(emitidoEmUtc),
            emitidoPor,
            Aviso: null,
            Observacao: Observacao);
    }

    /// <summary>
    /// Dias entre a entrega combinada e o dia (no fuso do escritório) em que o produtor concluiu a parte dele; concluir
    /// no próprio dia da entrega é no prazo (zero). Sem entrega ou sem parte concluída, nulo.
    /// </summary>
    public static int? DiasDeAtraso(DateOnly? entrega, DateTime? parteConcluidaEmUtc, ICalendarioDoEscritorio calendario)
    {
        ArgumentNullException.ThrowIfNull(calendario);
        if (entrega is not { } prazo || parteConcluidaEmUtc is not { } parte) return null;

        return Math.Max(0, Dia(parte, calendario).DayNumber - prazo.DayNumber);
    }

    private static IReadOnlyList<CelulaDoRelatorio> Linha(AtividadeRealizada a, ICalendarioDoEscritorio calendario) =>
    [
        new CelulaDeTexto(a.Titulo),
        new CelulaDeTexto(a.ClienteNome),
        new CelulaDeTexto(Processo(a.ProcessoNumero, a.ProcessoTitulo)),
        new CelulaDeTexto(a.AreaNome),
        new CelulaDeData(a.DataEntrega),
        new CelulaDeData(a.ParteConcluidaEm is { } parte ? Dia(parte, calendario) : null),
        new CelulaDeData(Dia(a.ConcluidaEm, calendario)),
        new CelulaDeNumero(DiasDeAtraso(a.DataEntrega, a.ParteConcluidaEm, calendario)),
    ];

    /// <summary>"número — título"; só o título quando não há número; nulo sem processo.</summary>
    private static string? Processo(string? numero, string? titulo) =>
        (numero, titulo) switch
        {
            ({ } n, { } t) => $"{n} — {t}",
            (null, { } t) => t,
            ({ } n, null) => n,
            _ => null,
        };

    private static DateOnly Dia(DateTime utc, ICalendarioDoEscritorio calendario) =>
        DateOnly.FromDateTime(calendario.ParaLocal(utc));

    /// <summary>
    /// <c>NomeDeArquivo.Limpo("produtividade " + nome + " " + aaaa-MM)</c>, com o nome cortado antes do mês, para um
    /// nome muito longo não levar o mês embora no limite de tamanho.
    /// </summary>
    private static string NomeDoArquivo(string produtor, DateOnly mes)
    {
        var sufixo = "-" + mes.ToString("yyyy-MM", CultureInfo.InvariantCulture);
        var inicio = NomeDeArquivo.Limpo(PrefixoDoArquivo + " " + produtor);
        var maximo = RelatorioLimites.NomeDeArquivoMaximo - sufixo.Length;
        if (inicio.Length > maximo) inicio = inicio[..maximo].TrimEnd('-');
        return inicio + sufixo;
    }
}
