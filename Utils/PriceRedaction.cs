namespace Utils;

using System.Security.Claims;
using System.Text.Json.Nodes;

/// <summary>
/// Só Comercial e Admin veem valores. Engenheiro, usuário anônimo ou qualquer papel novo
/// nunca recebem preço: os campos são anuláveis e marcados com JsonIgnore(WhenWritingNull),
/// então a chave some do JSON. (Lista de permissão, não de bloqueio.)
/// </summary>
public static class PriceRedaction
{
    public static bool CanSeePrices(ClaimsPrincipal user) =>
        user.Identity?.IsAuthenticated == true && (user.IsInRole("Comercial") || user.IsInRole("Admin"));

    public static decimal? Redact(decimal value, ClaimsPrincipal user) =>
        CanSeePrices(user) ? value : null;

    private static readonly string[] SensitiveKeyParts = ["price", "rate", "revenue", "total", "weight"];

    /// <summary>Remove, em qualquer nível, chaves de valor de um snapshot JSON.</summary>
    public static JsonNode? RedactSnapshot(JsonNode? node, ClaimsPrincipal user)
    {
        if (node == null || CanSeePrices(user))
        {
            return node;
        }

        Strip(node);
        return node;
    }

    private static void Strip(JsonNode node)
    {
        switch (node)
        {
            case JsonObject obj:
                foreach (var key in obj.Select(x => x.Key).ToList())
                {
                    var lower = key.ToLowerInvariant();
                    if (SensitiveKeyParts.Any(lower.Contains))
                    {
                        obj.Remove(key);
                    }
                    else if (obj[key] is { } child)
                    {
                        Strip(child);
                    }
                }
                break;
            case JsonArray array:
                foreach (var child in array)
                {
                    if (child != null) Strip(child);
                }
                break;
        }
    }
}
