namespace Utils;

using System.Reflection;
using System.Security.Claims;
using System.Text.Json.Serialization.Metadata;
using System.Text.RegularExpressions;

[AttributeUsage(AttributeTargets.Property)]
public sealed class MoneyAttribute : Attribute;

[AttributeUsage(AttributeTargets.Property)]
public sealed class NotMoneyAttribute : Attribute;

[AttributeUsage(AttributeTargets.Class)]
public sealed class ClientFacingAttribute : Attribute;

public static class MoneySerialization
{
    private static readonly Regex MoneyLikeName = new(
        "(price|value|revenue|ticket|spent|subtotal|linetotal|rate|weight|discount|amount)",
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
