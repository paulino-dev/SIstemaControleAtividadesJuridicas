using AtividadesJuridicas.Application.Relatorios;
using ClosedXML.Excel;
using ClosedXML.Graphics;

namespace AtividadesJuridicas.Infrastructure.Relatorios;

/// <summary>
/// Escreve um <see cref="Relatorio"/> em Excel (ClosedXML): a aba "Resumo" e uma aba por tabela. Datas e números saem
/// com tipo, para somar e filtrar; texto nunca vira fórmula.
/// </summary>
public sealed class GeradorDeExcel
{
    private const string AbaDoResumo = "Resumo";
    private const string AbaPadrao = "Tabela";
    private const int MaximoDoNomeDeAba = 31;
    private const string FormatoDeData = "dd/mm/yyyy";
    private const string FormatoDeDataHora = "dd/mm/yyyy hh:mm";
    private const int LarguraMinima = 8;
    private const int LarguraMaxima = 60;
    private const int LarguraDoTextoLongo = 80;
    private static readonly XLColor FundoDoAviso = XLColor.FromHtml("#FCEBC7");
    private static readonly char[] ProibidosNaAba = ['[', ']', ':', '*', '?', '/', '\\'];

    // A ClosedXML mede texto com a SixLabors.Fonts e falha num contêiner sem fontes: o motor só conhece a Hanken
    // embutida, usada como reserva para qualquer nome de fonte. Criado uma vez e compartilhado (seguro entre threads).
    private static readonly Lazy<LoadOptions> Opcoes = new(() =>
    {
        using var fonte = RecursosDeRelatorio.Abrir(RecursosDeRelatorio.HankenRegular);
        return new LoadOptions { GraphicEngine = DefaultGraphicEngine.CreateOnlyWithFonts(fonte) };
    }, LazyThreadSafetyMode.ExecutionAndPublication);

    public byte[] Gerar(Relatorio relatorio)
    {
        ArgumentNullException.ThrowIfNull(relatorio);

        using var livro = new XLWorkbook(Opcoes.Value);
        livro.Properties.Author = RecursosDeRelatorio.Autor;
        livro.Properties.LastModifiedBy = RecursosDeRelatorio.Autor;
        livro.Properties.Title = relatorio.Titulo;
        var usados = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { AbaDoResumo };

        Resumo(livro.AddWorksheet(AbaDoResumo), relatorio);
        foreach (var tabela in relatorio.Tabelas)
        {
            var aba = livro.AddWorksheet(NomeDeAba(tabela.Titulo, usados));
            Tabela(aba, tabela, relatorio.Aviso);
        }

        using var saida = new MemoryStream();
        livro.SaveAs(saida);
        return saida.ToArray();
    }

    /// <summary>Escreve o aviso na linha 1, quando houver, e devolve a linha onde o conteúdo começa.</summary>
    private static int Aviso(IXLWorksheet aba, string? aviso, int colunas)
    {
        if (aviso is null) return 1;

        var faixa = aba.Range(1, 1, 1, Math.Max(colunas, 1));
        faixa.Style.Fill.BackgroundColor = FundoDoAviso;
        Texto(aba.Cell(1, 1), aviso).Style.Font.Bold = true;
        return 3;
    }

    private static void Resumo(IXLWorksheet aba, Relatorio relatorio)
    {
        var linha = Aviso(aba, relatorio.Aviso, 2);

        var titulo = Texto(aba.Cell(linha, 1), relatorio.Titulo);
        titulo.Style.Font.Bold = true;
        titulo.Style.Font.FontSize = 14;
        linha += 2;

        foreach (var item in relatorio.Cabecalho) Texto(Par(aba, linha++, item.Rotulo).CellRight(), item.Valor);
        if (relatorio.Cabecalho.Count > 0) linha++;

        foreach (var total in relatorio.Totais)
        {
            var valor = Par(aba, linha++, total.Rotulo).CellRight();
            valor.Value = total.Valor;
            if (total.Destaque) valor.Style.Font.Bold = true;
        }
        if (relatorio.Totais.Count > 0) linha++;

        var emitido = Par(aba, linha++, "Emitido em").CellRight();
        emitido.Value = relatorio.EmitidoEm;
        emitido.Style.NumberFormat.Format = FormatoDeDataHora;
        emitido.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Left;
        if (relatorio.EmitidoPor is { } quem) Texto(Par(aba, linha++, "Emitido por").CellRight(), quem);

        if (relatorio.Observacao is { } observacao)
        {
            var celula = Texto(aba.Cell(linha + 1, 1), observacao);
            aba.Range(linha + 1, 1, linha + 1, 2).Merge();
            celula.Style.Alignment.WrapText = true;
            celula.Style.Alignment.Vertical = XLAlignmentVerticalValues.Top;
            aba.Row(linha + 1).Height = 15 * Math.Max(1, Math.Ceiling(observacao.Length / 90.0));
        }

        var rotulos = relatorio.Cabecalho.Select(i => i.Rotulo).Concat(relatorio.Totais.Select(t => t.Rotulo))
            .Append("Emitido por");
        var valores = relatorio.Cabecalho.Select(i => i.Valor).Append(relatorio.EmitidoPor ?? "").Append("00/00/0000 00:00");
        aba.Column(1).Width = Largura(rotulos);
        aba.Column(2).Width = Largura(valores);
    }

    private static IXLCell Par(IXLWorksheet aba, int linha, string rotulo)
    {
        var celula = Texto(aba.Cell(linha, 1), rotulo);
        celula.Style.Font.Bold = true;
        return celula;
    }

    private static void Tabela(IXLWorksheet aba, TabelaDoRelatorio tabela, string? aviso)
    {
        var comGrupo = tabela.RotuloDoGrupo is not null;
        var deslocamento = comGrupo ? 1 : 0;
        var totalDeColunas = tabela.Colunas.Count + deslocamento;
        var cabecalho = Aviso(aba, aviso, totalDeColunas);

        if (comGrupo) Texto(aba.Cell(cabecalho, 1), tabela.RotuloDoGrupo!);
        for (var i = 0; i < tabela.Colunas.Count; i++) Texto(aba.Cell(cabecalho, i + 1 + deslocamento), tabela.Colunas[i].Titulo);
        aba.Range(cabecalho, 1, cabecalho, totalDeColunas).Style.Font.Bold = true;

        var linha = cabecalho + 1;
        foreach (var grupo in tabela.Grupos)
        {
            foreach (var celulas in grupo.Linhas)
            {
                if (comGrupo && grupo.Titulo is { } tituloDoGrupo) Texto(aba.Cell(linha, 1), tituloDoGrupo);
                for (var i = 0; i < celulas.Count; i++)
                    Celula(aba.Cell(linha, i + 1 + deslocamento), celulas[i], tabela.Colunas[i]);
                linha++;
            }
        }

        if (tabela.TotalDeLinhas == 0)
        {
            // Uma tabela do Excel precisa de ao menos uma linha de dados: sem linhas, só o cabeçalho e o aviso de vazio.
            Texto(aba.Cell(cabecalho + 1, 1), tabela.TextoDeVazio);
        }
        else
        {
            aba.Range(cabecalho, 1, linha - 1, totalDeColunas).CreateTable().ShowAutoFilter = true;
            aba.SheetView.FreezeRows(cabecalho);
        }

        if (comGrupo)
            aba.Column(1).Width = Largura(tabela.Grupos.Select(g => g.Titulo ?? "").Append(tabela.RotuloDoGrupo!));
        for (var i = 0; i < tabela.Colunas.Count; i++)
        {
            var coluna = tabela.Colunas[i];
            aba.Column(i + 1 + deslocamento).Width = coluna.Tipo == TipoDeColuna.TextoLongo
                ? LarguraDoTextoLongo
                : Largura(tabela.Grupos.SelectMany(g => g.Linhas)
                    .Select(l => FormatacaoDeRelatorio.Texto(l[i], coluna with { TextoQuandoZero = null }))
                    .Append(coluna.Titulo));
        }
    }

    private static void Celula(IXLCell celula, CelulaDoRelatorio valor, ColunaDoRelatorio coluna)
    {
        switch (valor)
        {
            case CelulaDeTexto { Valor: { } texto }:
                Texto(celula, texto);
                if (coluna.Tipo == TipoDeColuna.TextoLongo)
                {
                    celula.Style.Alignment.WrapText = true;
                    celula.Style.Alignment.Vertical = XLAlignmentVerticalValues.Top;
                }
                break;
            case CelulaDeData { Valor: { } data }:
                celula.Value = data.ToDateTime(TimeOnly.MinValue);
                celula.Style.NumberFormat.Format = FormatoDeData;
                break;
            case CelulaDeDataHora { Valor: { } dataHora }:
                celula.Value = dataHora;
                celula.Style.NumberFormat.Format = FormatoDeDataHora;
                break;
            case CelulaDeNumero { Valor: { } numero }:
                celula.Value = numero;
                break;
        }
    }

    /// <summary>
    /// Grava como texto (nunca fórmula). Texto que começa como fórmula também leva o prefixo de texto, para continuar
    /// texto se alguém editar a célula.
    /// </summary>
    private static IXLCell Texto(IXLCell celula, string texto)
    {
        celula.Value = texto;
        if (texto.Length > 0 && texto[0] is '=' or '+' or '-' or '@') celula.Style.IncludeQuotePrefix = true;
        return celula;
    }

    /// <summary>Largura pelo número de caracteres do maior valor, entre 8 e 60.</summary>
    private static double Largura(IEnumerable<string> valores) =>
        Math.Clamp(valores.Select(v => v.Length).DefaultIfEmpty(0).Max() + 2, LarguraMinima, LarguraMaxima);

    /// <summary>
    /// O nome da aba: sem <c>[ ] : * ? / \</c>, sem apóstrofo nas pontas e com até 31 caracteres. Vazio vira "Tabela";
    /// repetido (sem diferença de maiúsculas, como o Excel compara) ganha " (2)", " (3)", sempre dentro dos 31.
    /// </summary>
    internal static string NomeDeAba(string titulo, ISet<string> usados)
    {
        var limpo = Aparar(Cortar(Aparar(
            new string([.. titulo.Where(c => Array.IndexOf(ProibidosNaAba, c) < 0 && !char.IsControl(c))])), MaximoDoNomeDeAba));
        if (limpo.Length == 0) limpo = AbaPadrao;

        var nome = limpo;
        for (var n = 2; !usados.Add(nome); n++)
        {
            var sufixo = $" ({n})";
            nome = Aparar(Cortar(limpo, MaximoDoNomeDeAba - sufixo.Length)) + sufixo;
        }

        return nome;
    }

    /// <summary>Sem espaço nem apóstrofo nas pontas (o Excel recusa o apóstrofo), depois de cada corte.</summary>
    private static string Aparar(string texto) => texto.Trim().Trim('\'').Trim();

    /// <summary>Até <paramref name="maximo"/> caracteres, sem partir um par de surrogates (emoji).</summary>
    private static string Cortar(string texto, int maximo)
    {
        if (texto.Length <= maximo) return texto;
        return char.IsHighSurrogate(texto[maximo - 1]) ? texto[..(maximo - 1)] : texto[..maximo];
    }
}
