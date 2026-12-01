namespace Models;

using System.Text.RegularExpressions;

/// <summary>Cláusula das condições gerais. O id é estável: o ajuste por proposta se refere a ele.</summary>
public sealed record DocumentClause(string Id, string Title, string Text, bool IsRequired, bool IsEnabledByDefault);

public sealed record DocumentTextSet(
    string Intro,
    string AnatelNotice,
    string Closing,
    IReadOnlyList<DocumentClause>? Clauses);

public sealed record DocumentTexts(DocumentTextSet Pt, DocumentTextSet En);

public sealed record DocumentSignatory(string Name, string Title, string Registration);

/// <summary>Cláusula como a proposta vai imprimir: pode estar desligada, editada ou ter sido criada só para ela.</summary>
public sealed record DocumentOverrideClause(string Id, string Title, string Text, bool Enabled, bool IsCustom);

/// <summary>Ajustes do comercial numa proposta. Campo nulo = vale o texto do modelo.</summary>
public sealed record DocumentOverride(
    string? Intro,
    string? AnatelNotice,
    string? Closing,
    IReadOnlyList<DocumentOverrideClause>? Clauses,
    DateTime UpdatedAt,
    string UpdatedByName);

/// <summary>Regras comuns de texto do documento, usadas pelo modelo do Admin e pelo ajuste por proposta.</summary>
public static class DocumentContentRules
{
    public const int MaxTextLength = 4000;
    public const int MaxClauses = 30;
    public const int MaxClauseTitleLength = 120;
    public const int MaxClauseTextLength = 2000;
    public const int MaxClauseIdLength = 40;

    /// <summary>Campos que os textos podem usar entre chaves, por exemplo {cliente}.</summary>
    public static readonly IReadOnlyList<string> AllowedTokens = new[]
    {
        "cliente", "contato", "codigo", "data", "validade", "validade_dias", "emissor", "responsavel"
    };

    private static readonly Regex TokenPattern = new(@"\{([^{}]*)\}", RegexOptions.Compiled);

    /// <summary>Normaliza quebras de linha, limita o tamanho e recusa campos entre chaves que não existem.</summary>
    public static string CleanText(string? value, int max, string field)
    {
        var text = (value ?? string.Empty).Replace("\r\n", "\n").Trim();
        if (text.Length > max)
        {
            throw new ArgumentException($"{field} não pode exceder {max} caracteres.");
        }

        var unknown = TokenPattern.Matches(text)
            .Select(m => m.Groups[1].Value.Trim())
            .FirstOrDefault(token => !AllowedTokens.Contains(token));

        if (unknown != null)
        {
            throw new ArgumentException(
                $"{field}: o campo {{{unknown}}} não existe. Campos válidos: {string.Join(", ", AllowedTokens.Select(t => $"{{{t}}}"))}.");
        }

        return text;
    }

    public static string CleanClauseId(string? id, string field)
    {
        var clean = TextRules.Clean(id);
        if (clean.Length == 0 || clean.Length > MaxClauseIdLength || !Regex.IsMatch(clean, "^[A-Za-z0-9_-]+$"))
        {
            throw new ArgumentException($"{field}: identificador de cláusula inválido.");
        }

        return clean;
    }

    public static string CleanClauseTitle(string? title, string field) =>
        CleanText(title, MaxClauseTitleLength, $"{field} (título)");

    public static string CleanClauseText(string? text, string field)
    {
        var clean = CleanText(text, MaxClauseTextLength, $"{field} (texto)");
        if (clean.Length == 0)
        {
            throw new ArgumentException($"{field}: o texto da cláusula é obrigatório.");
        }

        return clean;
    }

    public static void EnsureUniqueIds(IEnumerable<string> ids, string field)
    {
        if (ids.GroupBy(id => id, StringComparer.Ordinal).Any(g => g.Count() > 1))
        {
            throw new ArgumentException($"{field}: há cláusulas repetidas.");
        }
    }
}
