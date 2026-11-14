namespace Utils;

using System.Text.Json;
using System.Text.RegularExpressions;
using DTOs;
using Microsoft.AspNetCore.Mvc;

public static partial class ValidationErrorResponse
{
    public static IActionResult Build(ActionContext context)
    {
        var parameterNames = context.ActionDescriptor.Parameters.Select(p => p.Name).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var entries = context.ModelState
            .Where(e => e.Value?.Errors.Count > 0)
            .Select(e => (Key: FieldName(e.Key), Messages: e.Value!.Errors.Select(Translate).Distinct().ToArray()))
            .ToList();

        // O erro genérico do parâmetro (ex.: "req") só repete o erro do campo.
        if (entries.Any(e => !parameterNames.Contains(e.Key)))
        {
            entries.RemoveAll(e => parameterNames.Contains(e.Key));
        }

        var errors = entries.GroupBy(e => e.Key).ToDictionary(g => g.Key, g => g.SelectMany(e => e.Messages).Distinct().ToArray());
        var message = entries.Count == 0 || parameterNames.Contains(entries[0].Key)
            ? "Dados inválidos."
            : $"Dados inválidos no campo \"{entries[0].Key}\".";

        return new BadRequestObjectResult(new ApiErrorDto { Message = message, Errors = errors });
    }

    private static string FieldName(string key)
    {
        var trimmed = key.TrimStart('$', '.');
        return string.IsNullOrEmpty(trimmed) ? "body" : JsonNamingPolicy.CamelCase.ConvertName(trimmed);
    }

    private static string Translate(Microsoft.AspNetCore.Mvc.ModelBinding.ModelError error)
    {
        var message = error.ErrorMessage;
        if (error.Exception != null || string.IsNullOrWhiteSpace(message) || message.Contains("JSON", StringComparison.OrdinalIgnoreCase))
        {
            return "Valor inválido.";
        }

        return RequiredPattern().IsMatch(message) ? "Campo obrigatório." : message;
    }

    [GeneratedRegex(@"^The .+ field is required\.$")]
    private static partial Regex RequiredPattern();
}
