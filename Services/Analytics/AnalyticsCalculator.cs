namespace Services.Analytics;

using Models.Enums;
using Utils;

public enum AnalyticsPeriod
{
    Day,
    Week,
    Month
}

public sealed record AnalyticsProposalRow(
    Guid Id,
    Guid ClientId,
    string ClientName,
    ProposalStatus Status,
    DateTime CreatedAt,
    DateTime OriginalIssuedAt,
    DateTime? ApprovedAt,
    decimal FinalPrice);

public sealed record AnalyticsServiceLineRow(
    Guid ProposalId,
    Guid ServiceId,
    string Description,
    ServiceType Type,
    int Quantity,
    decimal LineTotal,
    ProposalStatus ProposalStatus);

public sealed record StatusAggregate(ProposalStatus Status, int Count, decimal TotalValue);
public sealed record RevenueAggregate(DateOnly PeriodStart, string Label, int ApprovedCount, decimal Revenue);
public sealed record ClientAggregate(Guid ClientId, string ClientName, int ProposalCount, int ApprovedCount, decimal ApprovedRevenue);
public sealed record ServiceAggregate(
    Guid ServiceId,
    string Description,
    ServiceType Type,
    int ProposalCount,
    int Quantity,
    int ApprovedCount,
    decimal TotalValue,
    decimal ApprovedValue);
public sealed record DealTimeAggregate(int ApprovedCount, double? AverageDays, double? MedianDays, double? MinDays, double? MaxDays);

/// <summary>Agregações puras (sem banco) usadas pelos endpoints /analytics.</summary>
public static class AnalyticsCalculator
{
    public static IReadOnlyList<StatusAggregate> ProposalsByStatus(IEnumerable<AnalyticsProposalRow> rows) =>
        rows.GroupBy(r => r.Status)
            .OrderBy(g => g.Key)
            .Select(g => new StatusAggregate(g.Key, g.Count(), g.Sum(r => r.FinalPrice)))
            .ToList();

    /// <summary>
    /// Receita aprovada por período (data de aprovação, fuso de Brasília). Períodos sem aprovação aparecem zerados.
    /// </summary>
    public static IReadOnlyList<RevenueAggregate> RevenueByPeriod(
        IEnumerable<AnalyticsProposalRow> rows,
        AnalyticsPeriod period,
        DateOnly from,
        DateOnly to)
    {
        if (to < from)
        {
            throw new ArgumentException("A data final deve ser maior ou igual à inicial.");
        }

        var grouped = rows
            .Where(r => r.Status == ProposalStatus.Aprovada && r.ApprovedAt.HasValue)
            .Select(r => (Start: PeriodStart(DateOnly.FromDateTime(BrazilTime.ToLocal(r.ApprovedAt!.Value)), period), r.FinalPrice))
            .Where(x => x.Start >= PeriodStart(from, period) && x.Start <= PeriodStart(to, period))
            .GroupBy(x => x.Start)
            .ToDictionary(g => g.Key, g => (Count: g.Count(), Revenue: g.Sum(x => x.FinalPrice)));

        var result = new List<RevenueAggregate>();
        for (var start = PeriodStart(from, period); start <= to; start = Next(start, period))
        {
            grouped.TryGetValue(start, out var bucket);
            result.Add(new RevenueAggregate(start, Label(start, period), bucket.Count, bucket.Revenue));
        }

        return result;
    }

    public static IReadOnlyList<ClientAggregate> TopClients(IEnumerable<AnalyticsProposalRow> rows, int limit, bool rankByRevenue)
    {
        var clients = rows
            .GroupBy(r => r.ClientId)
            .Select(g =>
            {
                var approved = g.Where(r => r.Status == ProposalStatus.Aprovada).ToList();
                var name = g.OrderByDescending(r => r.CreatedAt).First().ClientName;
                return new ClientAggregate(g.Key, name, g.Count(), approved.Count, approved.Sum(r => r.FinalPrice));
            });

        var ordered = rankByRevenue
            ? clients.OrderByDescending(c => c.ApprovedRevenue).ThenByDescending(c => c.ApprovedCount)
            : clients.OrderByDescending(c => c.ApprovedCount).ThenByDescending(c => c.ProposalCount);

        return ordered.ThenBy(c => c.ClientName).Take(limit).ToList();
    }

    public static IReadOnlyList<ServiceAggregate> TopServices(IEnumerable<AnalyticsServiceLineRow> lines, int limit, bool rankByRevenue)
    {
        var services = lines
            .GroupBy(l => l.ServiceId)
            .Select(g =>
            {
                var latest = g.Last();
                var approved = g.Where(l => l.ProposalStatus == ProposalStatus.Aprovada).ToList();
                return new ServiceAggregate(
                    g.Key,
                    latest.Description,
                    latest.Type,
                    g.Select(l => l.ProposalId).Distinct().Count(),
                    g.Sum(l => l.Quantity),
                    approved.Select(l => l.ProposalId).Distinct().Count(),
                    g.Sum(l => l.LineTotal),
                    approved.Sum(l => l.LineTotal));
            });

        var ordered = rankByRevenue
            ? services.OrderByDescending(s => s.ApprovedValue).ThenByDescending(s => s.ProposalCount)
            : services.OrderByDescending(s => s.ProposalCount).ThenByDescending(s => s.Quantity);

        return ordered.ThenBy(s => s.Description).Take(limit).ToList();
    }

    /// <summary>Tempo de fechamento: dias corridos entre a emissão da Rev.00 e a aprovação.</summary>
    public static DealTimeAggregate AverageDealTime(IEnumerable<AnalyticsProposalRow> rows)
    {
        var days = rows
            .Where(r => r.Status == ProposalStatus.Aprovada && r.ApprovedAt.HasValue)
            .Select(r => Math.Max(0d, (r.ApprovedAt!.Value - r.OriginalIssuedAt).TotalDays))
            .OrderBy(d => d)
            .ToList();

        if (days.Count == 0)
        {
            return new DealTimeAggregate(0, null, null, null, null);
        }

        var middle = days.Count / 2;
        var median = days.Count % 2 == 0 ? (days[middle - 1] + days[middle]) / 2 : days[middle];
        return new DealTimeAggregate(
            days.Count,
            Round(days.Average()),
            Round(median),
            Round(days[0]),
            Round(days[^1]));
    }

    public static DateOnly PeriodStart(DateOnly date, AnalyticsPeriod period) => period switch
    {
        AnalyticsPeriod.Day => date,
        AnalyticsPeriod.Week => date.AddDays(-(((int)date.DayOfWeek + 6) % 7)),
        AnalyticsPeriod.Month => new DateOnly(date.Year, date.Month, 1),
        _ => throw new ArgumentOutOfRangeException(nameof(period))
    };

    private static DateOnly Next(DateOnly start, AnalyticsPeriod period) => period switch
    {
        AnalyticsPeriod.Day => start.AddDays(1),
        AnalyticsPeriod.Week => start.AddDays(7),
        AnalyticsPeriod.Month => start.AddMonths(1),
        _ => throw new ArgumentOutOfRangeException(nameof(period))
    };

    private static string Label(DateOnly start, AnalyticsPeriod period) => period switch
    {
        AnalyticsPeriod.Day => start.ToString("dd/MM/yyyy"),
        AnalyticsPeriod.Week => $"Semana de {start:dd/MM/yyyy}",
        AnalyticsPeriod.Month => start.ToString("MM/yyyy"),
        _ => throw new ArgumentOutOfRangeException(nameof(period))
    };

    private static double Round(double value) => Math.Round(value, 1, MidpointRounding.AwayFromZero);
}
