namespace AtividadesJuridicas.Application.Relatorios;

/// <summary>O tipo de uma coluna: diz como o valor é gravado no Excel e formatado no PDF.</summary>
public enum TipoDeColuna
{
    /// <summary>Até <see cref="RelatorioLimites.TextoMaximo"/> caracteres.</summary>
    Texto = 1,

    /// <summary>Até <see cref="RelatorioLimites.TextoLongoMaximo"/> caracteres, com quebra de linha.</summary>
    TextoLongo = 2,

    /// <summary>Só o dia (<see cref="DateOnly"/>).</summary>
    Data = 3,

    /// <summary>Data e hora local do escritório (<see cref="DateTimeKind.Unspecified"/>).</summary>
    DataHora = 4,

    /// <summary>Inteiro.</summary>
    Numero = 5,
}

/// <summary>Uma célula de uma linha. O valor nulo é a célula vazia.</summary>
public abstract record CelulaDoRelatorio;

/// <summary>Célula das colunas <see cref="TipoDeColuna.Texto"/> e <see cref="TipoDeColuna.TextoLongo"/>.</summary>
public sealed record CelulaDeTexto(string? Valor) : CelulaDoRelatorio;

public sealed record CelulaDeData(DateOnly? Valor) : CelulaDoRelatorio;

/// <summary>Data e hora já no fuso do escritório.</summary>
public sealed record CelulaDeDataHora(DateTime? Valor) : CelulaDoRelatorio;

public sealed record CelulaDeNumero(int? Valor) : CelulaDoRelatorio;
