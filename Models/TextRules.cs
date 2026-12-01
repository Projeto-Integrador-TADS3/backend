namespace Models;

/// <summary>Normalização de texto dos cadastros: apara espaços e limita o tamanho.</summary>
public static class TextRules
{
    public static string Clean(string? value) => (value ?? string.Empty).Trim();

    public static string Limit(string? value, int max, string field)
    {
        var clean = Clean(value);
        if (clean.Length > max)
        {
            throw new ArgumentException($"{field} não pode exceder {max} caracteres.");
        }

        return clean;
    }

    /// <summary>Formato básico de e-mail: algo@dominio.ext, sem espaços.</summary>
    public static bool IsEmail(string? value) =>
        System.Text.RegularExpressions.Regex.IsMatch(
            Clean(value),
            @"^[^@\s]+@[^@\s]+\.[^@\s]+$");

    /// <summary>Valida um e-mail opcional: vazio passa; preenchido precisa ter formato válido.</summary>
    public static string OptionalEmail(string? value, int max, string field)
    {
        var clean = Limit(value, max, field);
        if (clean.Length > 0 && !IsEmail(clean))
        {
            throw new ArgumentException($"{field} inválido.");
        }

        return clean;
    }
}
