namespace AtividadesJuridicas.Application.Relatorios;

/// <summary>Os limites do modelo de relatório. Passar deles é erro de programação de quem monta o relatório.</summary>
public static class RelatorioLimites
{
    public const int TextoMaximo = 500;
    public const int TextoLongoMaximo = 4000;
    public const int AvisoMaximo = 200;
    public const int ObservacaoMaxima = 600;
    public const int NomeDeArquivoMaximo = 80;
}

public enum OrientacaoDoRelatorio { Retrato = 1, Paisagem = 2 }

/// <param name="Peso">A largura relativa da coluna no PDF.</param>
/// <param name="TextoQuandoZero">Só para número, no PDF e na prévia: o texto no lugar do zero ("No prazo").</param>
public sealed record ColunaDoRelatorio(string Titulo, TipoDeColuna Tipo, float Peso = 1, string? TextoQuandoZero = null);

/// <summary>Um grupo de linhas da tabela ("Complexidade 2"). A tabela sem agrupamento tem um grupo sem título.</summary>
public sealed record GrupoDaTabela(string? Titulo, IReadOnlyList<IReadOnlyList<CelulaDoRelatorio>> Linhas);

public sealed record TotalDoRelatorio(string Rotulo, int Valor, bool Destaque = false);

public sealed record ItemDoCabecalho(string Rotulo, string Valor);

/// <summary>
/// Uma seção do relatório: no PDF, um título e uma tabela por grupo; no Excel, uma aba, com os grupos numa lista
/// única quando há <see cref="RotuloDoGrupo"/>. A construção confere colunas, tipos e limites.
/// </summary>
public sealed record TabelaDoRelatorio
{
    public TabelaDoRelatorio(string Titulo, IReadOnlyList<ColunaDoRelatorio> Colunas, IReadOnlyList<GrupoDaTabela> Grupos,
        string TextoDeVazio, string? RotuloDoGrupo = null)
    {
        ArgumentNullException.ThrowIfNull(Titulo);
        ArgumentNullException.ThrowIfNull(Colunas);
        ArgumentNullException.ThrowIfNull(Grupos);
        ArgumentNullException.ThrowIfNull(TextoDeVazio);

        if (Colunas.Count == 0)
            throw new ArgumentException("A tabela precisa de pelo menos uma coluna.", nameof(Colunas));

        var titulos = Colunas.Select(c => c.Titulo).ToList();
        if (RotuloDoGrupo is not null) titulos.Add(RotuloDoGrupo);
        if (titulos.Distinct(StringComparer.OrdinalIgnoreCase).Count() != titulos.Count)
            throw new ArgumentException("Os títulos das colunas (e o do grupo) precisam ser únicos.", nameof(Colunas));
        if (Colunas.Any(c => c.TextoQuandoZero is not null && c.Tipo != TipoDeColuna.Numero))
            throw new ArgumentException("O texto no lugar do zero só vale para coluna de número.", nameof(Colunas));

        foreach (var linha in Grupos.SelectMany(g => g.Linhas))
        {
            if (linha.Count != Colunas.Count)
                throw new ArgumentException(
                    $"A linha tem {linha.Count} células e a tabela, {Colunas.Count} colunas.", nameof(Grupos));

            for (var i = 0; i < linha.Count; i++) ConferirCelula(linha[i], Colunas[i]);
        }

        this.Titulo = Titulo;
        this.Colunas = Colunas;
        this.Grupos = Grupos;
        this.TextoDeVazio = TextoDeVazio;
        this.RotuloDoGrupo = RotuloDoGrupo;
    }

    public string Titulo { get; }
    public IReadOnlyList<ColunaDoRelatorio> Colunas { get; }
    public IReadOnlyList<GrupoDaTabela> Grupos { get; }
    public string TextoDeVazio { get; }
    public string? RotuloDoGrupo { get; }

    /// <summary>Quantas linhas a tabela tem, somando os grupos.</summary>
    public int TotalDeLinhas => Grupos.Sum(g => g.Linhas.Count);

    private static void ConferirCelula(CelulaDoRelatorio celula, ColunaDoRelatorio coluna)
    {
        var certa = (coluna.Tipo, celula) switch
        {
            (TipoDeColuna.Texto, CelulaDeTexto t) => (t.Valor?.Length ?? 0) <= RelatorioLimites.TextoMaximo,
            (TipoDeColuna.TextoLongo, CelulaDeTexto t) => (t.Valor?.Length ?? 0) <= RelatorioLimites.TextoLongoMaximo,
            (TipoDeColuna.Data, CelulaDeData) => true,
            (TipoDeColuna.DataHora, CelulaDeDataHora) => true,
            (TipoDeColuna.Numero, CelulaDeNumero) => true,
            _ => false,
        };

        if (!certa)
            throw new ArgumentException(
                $"A célula {celula.GetType().Name} não cabe na coluna \"{coluna.Titulo}\" ({coluna.Tipo}).", nameof(celula));
    }
}

/// <summary>
/// Um relatório só de dados, já em português e já no fuso do escritório. Os geradores (PDF, Excel) só desenham o que
/// ele descreve. <see cref="EmitidoPor"/> nulo omite o nome de quem emitiu.
/// </summary>
public sealed record Relatorio
{
    public Relatorio(string Titulo, string NomeDoArquivo, OrientacaoDoRelatorio Orientacao,
        IReadOnlyList<ItemDoCabecalho> Cabecalho, IReadOnlyList<TotalDoRelatorio> Totais,
        IReadOnlyList<TabelaDoRelatorio> Tabelas, DateTime EmitidoEm, string? EmitidoPor,
        string? Aviso = null, string? Observacao = null)
    {
        ArgumentNullException.ThrowIfNull(Titulo);
        ArgumentNullException.ThrowIfNull(NomeDoArquivo);
        ArgumentNullException.ThrowIfNull(Cabecalho);
        ArgumentNullException.ThrowIfNull(Totais);
        ArgumentNullException.ThrowIfNull(Tabelas);

        if (NomeDoArquivo != NomeDeArquivo.Limpo(NomeDoArquivo))
            throw new ArgumentException("O nome do arquivo precisa vir de NomeDeArquivo.Limpo.", nameof(NomeDoArquivo));
        if (Aviso?.Length > RelatorioLimites.AvisoMaximo)
            throw new ArgumentException($"O aviso tem no máximo {RelatorioLimites.AvisoMaximo} caracteres.", nameof(Aviso));
        if (Observacao?.Length > RelatorioLimites.ObservacaoMaxima)
            throw new ArgumentException(
                $"A observação tem no máximo {RelatorioLimites.ObservacaoMaxima} caracteres.", nameof(Observacao));

        this.Titulo = Titulo;
        this.NomeDoArquivo = NomeDoArquivo;
        this.Orientacao = Orientacao;
        this.Cabecalho = Cabecalho;
        this.Totais = Totais;
        this.Tabelas = Tabelas;
        this.EmitidoEm = EmitidoEm;
        this.EmitidoPor = EmitidoPor;
        this.Aviso = Aviso;
        this.Observacao = Observacao;
    }

    public string Titulo { get; }
    public string NomeDoArquivo { get; }
    public OrientacaoDoRelatorio Orientacao { get; }
    public IReadOnlyList<ItemDoCabecalho> Cabecalho { get; }
    public IReadOnlyList<TotalDoRelatorio> Totais { get; }
    public IReadOnlyList<TabelaDoRelatorio> Tabelas { get; }

    /// <summary>Data e hora local do escritório.</summary>
    public DateTime EmitidoEm { get; }

    public string? EmitidoPor { get; }

    /// <summary>A faixa de aviso ("Uso interno"), em todas as páginas do PDF e no topo de cada aba do Excel.</summary>
    public string? Aviso { get; }

    /// <summary>O texto do rodapé.</summary>
    public string? Observacao { get; }
}
