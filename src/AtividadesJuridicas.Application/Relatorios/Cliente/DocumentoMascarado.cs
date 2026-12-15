namespace AtividadesJuridicas.Application.Relatorios.Cliente;

/// <summary>
/// O documento do cliente na versão para o cliente: mostra o miolo e esconde o começo e os verificadores (spec do
/// relatório do cliente, seção 5). Recebe o valor guardado, sem pontuação.
/// </summary>
public static class DocumentoMascarado
{
    /// <summary>"28574196355" vira "***.741.963-**".</summary>
    public static string Cpf(string digitos)
    {
        ArgumentNullException.ThrowIfNull(digitos);
        if (digitos.Length != 11 || !digitos.All(char.IsAsciiDigit))
            throw new ArgumentException("O CPF precisa ter onze dígitos, sem pontuação.", nameof(digitos));

        return $"***.{digitos[3..6]}.{digitos[6..9]}-**";
    }

    /// <summary>"12345678000190" vira "**.345.678/0001-**". Vale também para o CNPJ alfanumérico.</summary>
    public static string Cnpj(string valor)
    {
        ArgumentNullException.ThrowIfNull(valor);
        if (valor.Length != 14 || !valor.All(char.IsAsciiLetterOrDigit))
            throw new ArgumentException("O CNPJ precisa ter catorze caracteres, sem pontuação.", nameof(valor));

        return $"**.{valor[2..5]}.{valor[5..8]}/{valor[8..12]}-**";
    }
}
