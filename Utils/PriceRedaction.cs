namespace Utils;

using System.Security.Claims;

public static class PriceRedaction
{
    public static decimal Redact(decimal value, ClaimsPrincipal user) =>
        user.IsInRole("Engenheiro") ? 0m : value;
}
