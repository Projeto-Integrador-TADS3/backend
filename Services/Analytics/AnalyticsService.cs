namespace Services.Analytics;

using Data;
using Microsoft.EntityFrameworkCore;
using Utils;

/// <summary>Carrega (com cache) as linhas usadas pelos endpoints /analytics. Considera só a revisão atual de cada proposta.</summary>
public class AnalyticsService
{
    private readonly AppDbContext _context;
    private readonly AnalyticsCache _cache;

    public AnalyticsService(AppDbContext context, AnalyticsCache cache)
    {
        _context = context;
        _cache = cache;
    }

    public Task<IReadOnlyList<AnalyticsProposalRow>> GetProposalsAsync(DateOnly? from, DateOnly? to) =>
        _cache.GetOrCreateAsync($"analytics:proposals:{from}:{to}", async () =>
        {
            var query = FilterByCreatedAt(_context.Proposals.AsNoTracking().Where(p => p.SupersededByProposalId == null), from, to);
            IReadOnlyList<AnalyticsProposalRow> rows = await query
                .Select(p => new AnalyticsProposalRow(
                    p.Id,
                    p.CompanyId,
                    p.ClientName,
                    p.Status,
                    p.CreatedAt,
                    p.OriginalIssuedAt,
                    p.ApprovedAt,
                    p.FinalPrice))
                .ToListAsync();
            return rows;
        });

    /// <summary>Propostas aprovadas com data de aprovação no intervalo (para receita por período).</summary>
    public Task<IReadOnlyList<AnalyticsProposalRow>> GetApprovedAsync(DateOnly from, DateOnly to) =>
        _cache.GetOrCreateAsync($"analytics:approved:{from}:{to}", async () =>
        {
            var start = BrazilTime.StartOfLocalDayUtc(from.ToDateTime(TimeOnly.MinValue));
            var end = BrazilTime.StartOfLocalDayUtc(to.AddDays(1).ToDateTime(TimeOnly.MinValue));
            IReadOnlyList<AnalyticsProposalRow> rows = await _context.Proposals
                .AsNoTracking()
                .Where(p => p.SupersededByProposalId == null
                            && p.Status == Models.Enums.ProposalStatus.Aprovada
                            && p.ApprovedAt >= start && p.ApprovedAt < end)
                .Select(p => new AnalyticsProposalRow(
                    p.Id,
                    p.CompanyId,
                    p.ClientName,
                    p.Status,
                    p.CreatedAt,
                    p.OriginalIssuedAt,
                    p.ApprovedAt,
                    p.FinalPrice))
                .ToListAsync();
            return rows;
        });

    public Task<IReadOnlyList<AnalyticsServiceLineRow>> GetServiceLinesAsync(DateOnly? from, DateOnly? to) =>
        _cache.GetOrCreateAsync($"analytics:service-lines:{from}:{to}", async () =>
        {
            var proposals = FilterByCreatedAt(_context.Proposals.AsNoTracking().Where(p => p.SupersededByProposalId == null), from, to);
            IReadOnlyList<AnalyticsServiceLineRow> rows = await _context.ProposalServices
                .AsNoTracking()
                .Join(proposals, s => s.ProposalId, p => p.Id, (s, p) => new { s, p.Status, p.CreatedAt })
                .OrderBy(x => x.CreatedAt)
                .Select(x => new AnalyticsServiceLineRow(
                    x.s.ProposalId,
                    x.s.ServiceId,
                    x.s.Description,
                    x.s.Type,
                    x.s.Quantity,
                    x.s.LineTotal,
                    x.Status))
                .ToListAsync();
            return rows;
        });

    private static IQueryable<Models.ProposalModel> FilterByCreatedAt(IQueryable<Models.ProposalModel> query, DateOnly? from, DateOnly? to)
    {
        if (from is { } f)
        {
            var start = BrazilTime.StartOfLocalDayUtc(f.ToDateTime(TimeOnly.MinValue));
            query = query.Where(p => p.CreatedAt >= start);
        }

        if (to is { } t)
        {
            var end = BrazilTime.StartOfLocalDayUtc(t.AddDays(1).ToDateTime(TimeOnly.MinValue));
            query = query.Where(p => p.CreatedAt < end);
        }

        return query;
    }
}
