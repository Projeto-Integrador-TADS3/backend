namespace Utils;

/// <summary>
/// Datas do banco são UTC; filtros e agrupamentos por dia/mês usam o horário de Brasília.
/// </summary>
public static class BrazilTime
{
    private static readonly TimeZoneInfo Zone = ResolveZone();

    private static TimeZoneInfo ResolveZone()
    {
        foreach (var id in new[] { "America/Sao_Paulo", "E. South America Standard Time" })
        {
            try
            {
                return TimeZoneInfo.FindSystemTimeZoneById(id);
            }
            catch (TimeZoneNotFoundException)
            {
            }
            catch (InvalidTimeZoneException)
            {
            }
        }

        return TimeZoneInfo.CreateCustomTimeZone("BRT", TimeSpan.FromHours(-3), "Brasília", "Brasília");
    }

    public static DateTime ToLocal(DateTime utc) =>
        TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), Zone);

    /// <summary>Converte uma data local (00:00 em Brasília) para UTC.</summary>
    public static DateTime StartOfLocalDayUtc(DateTime localDate) =>
        TimeZoneInfo.ConvertTimeToUtc(DateTime.SpecifyKind(localDate.Date, DateTimeKind.Unspecified), Zone);

    public static DateTime Today => ToLocal(DateTime.UtcNow).Date;

    public static string MonthKey(DateTime utc)
    {
        var local = ToLocal(utc);
        return $"{local.Year:0000}-{local.Month:00}";
    }
}
