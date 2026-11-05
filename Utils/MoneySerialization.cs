namespace Utils;

using System.Reflection;
using System.Security.Claims;
using System.Text.Json.Serialization.Metadata;
using System.Text.RegularExpressions;

/// <summary>Campo de valor monetário: só é serializado para quem pode ver preço (Comercial/Admin).</summary>
[AttributeUsage(AttributeTargets.Property)]
public sealed class MoneyAttribute : Attribute;

/// <summary>Campo com nome "de dinheiro" que não é dinheiro (ex.: taxa de conversão em %).</summary>
[AttributeUsage(AttributeTargets.Property)]
public sealed class NotMoneyAttribute : Attribute;

/// <summary>DTO de visão do cliente (link público): mostra os valores da própria proposta.</summary>
[AttributeUsage(AttributeTargets.Class)]
public sealed class ClientFacingAttribute : Attribute;

/// <summary>
/// Ponto ÚNICO que esconde valores no JSON. Qualquer propriedade com [Money] some da resposta
/// quando o usuário não pode ver preço — mesmo que o controller esqueça de redigir o campo.
/// </summary>
public static class MoneySerialization
{
    private static readonly Regex MoneyLikeName = new(
        "(price|value|revenue|ticket|spent|subtotal|linetotal|rate|weight)",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    public static Action<JsonTypeInfo> HideMoneyFor(IHttpContextAccessor accessor) => typeInfo =>
    {
        foreach (var property in typeInfo.Properties)
        {
            if (property.AttributeProvider?.IsDefined(typeof(MoneyAttribute), inherit: true) != true)
            {
                continue;
            }

            property.ShouldSerialize = (_, value) =>
                value != null && PriceRedaction.CanSeePrices(accessor.HttpContext?.User ?? new ClaimsPrincipal());
        }
    };

    /// <summary>
    /// Trava de desenvolvimento: falha na subida se algum DTO de saída tiver campo decimal com
    /// nome de dinheiro sem classificação explícita ([Money] ou [NotMoney]).
    /// </summary>
    public static void AssertDtosClassified(Assembly assembly)
    {
        var unclassified = assembly.GetTypes()
            .Where(t => t.Namespace == "DTOs" && t.IsClass && !t.Name.EndsWith("Request")
                        && t.GetCustomAttribute<ClientFacingAttribute>() == null)
            .SelectMany(t => t.GetProperties(BindingFlags.Public | BindingFlags.Instance)
                .Where(p => (p.PropertyType == typeof(decimal) || p.PropertyType == typeof(decimal?))
                            && MoneyLikeName.IsMatch(p.Name)
                            && p.GetCustomAttribute<MoneyAttribute>() == null
                            && p.GetCustomAttribute<NotMoneyAttribute>() == null)
                .Select(p => $"{t.Name}.{p.Name}"))
            .ToList();

        if (unclassified.Count > 0)
        {
            throw new InvalidOperationException(
                "Campos com cara de valor monetário sem [Money]/[NotMoney]: " + string.Join(", ", unclassified));
        }
    }
}
