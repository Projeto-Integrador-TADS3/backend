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
}
