namespace Utils;

/// <summary>
/// Validação e formatação de CNPJ. O CNPJ é gravado sempre como 00.000.000/0000-00 e a busca por
/// duplicidade compara os dígitos, para que a mesma empresa não entre duas vezes com outra formatação.
/// </summary>
public static class CnpjRules
{
    private static readonly int[] FirstWeights = [5, 4, 3, 2, 9, 8, 7, 6, 5, 4, 3, 2];
    private static readonly int[] SecondWeights = [6, 5, 4, 3, 2, 9, 8, 7, 6, 5, 4, 3, 2];

    public static string Digits(string? value) =>
        new((value ?? string.Empty).Where(char.IsDigit).ToArray());

    public static bool IsValid(string? value)
    {
        var digits = Digits(value);
        if (digits.Length != 14 || digits.Distinct().Count() == 1)
        {
            return false;
        }

        return digits[12] - '0' == CheckDigit(digits, FirstWeights)
            && digits[13] - '0' == CheckDigit(digits, SecondWeights);
    }

    public static string Format(string digits) =>
        $"{digits[..2]}.{digits[2..5]}.{digits[5..8]}/{digits[8..12]}-{digits[12..]}";

    /// <summary>Valida e devolve o CNPJ formatado; lança <see cref="ArgumentException"/> se for inválido.</summary>
    public static string Normalize(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new ArgumentException("CNPJ é obrigatório.");
        }

        if (!IsValid(value))
        {
            throw new ArgumentException("CNPJ inválido. Confira os 14 dígitos.");
        }

        return Format(Digits(value));
    }

    private static int CheckDigit(string digits, int[] weights)
    {
        var sum = 0;
        for (var i = 0; i < weights.Length; i++)
        {
            sum += (digits[i] - '0') * weights[i];
        }

        var rest = sum % 11;
        return rest < 2 ? 0 : 11 - rest;
    }
}
