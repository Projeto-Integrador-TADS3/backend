namespace Services;

using System.Globalization;
using Data;
using DTOs;
using Microsoft.EntityFrameworkCore;
using Models;
using Models.Enums;
using Queries;
using Utils;

public class RoleDashboardService
{
    private static readonly CultureInfo PtBr = new("pt-BR");
    private readonly AppDbContext _context;

    public RoleDashboardService(AppDbContext context)
    {
        _context = context;
    }

    public async Task<CommercialDashboardDto> BuildCommercialAsync(ProposalFilterQuery filter, bool includeByUser)
    {
        filter.IncludeSuperseded = false;
        var (start, end) = filter.ResolveRangeUtc();
        var undated = _context.Proposals.AsNoTracking().ApplyFilters(filter, applyDates: false);
        var inPeriod = InRange(undated, start, end);

        var dto = new CommercialDashboardDto
        {
            Period = BuildPeriod(start, end),
            Kpis = await CommercialKpisAsync(inPeriod)
        };

        if (start.HasValue && end.HasValue)
        {
            var length = end.Value - start.Value;
            dto.PreviousKpis = await CommercialKpisAsync(InRange(undated, start.Value - length, start.Value));
        }

        var monthlyRows = await InRange(undated, start ?? MonthsAgoUtc(11, end), end)
            .Select(p => new { p.CreatedAt, p.Status, p.FinalPrice })
            .ToListAsync();
        var byMonth = monthlyRows.ToLookup(r => BrazilTime.MonthKey(r.CreatedAt));
        dto.Monthly = BuildMonths(start, end)
            .Select(m =>
            {
                var month = byMonth[m.Key].ToList();
                return new CommercialMonthDto
                {
                    Month = m.Key,
                    Label = m.Label,
                    Issued = month.Count,
                    Approved = month.Count(r => r.Status == ProposalStatus.Aprovada),
                    Rejected = month.Count(r => r.Status == ProposalStatus.Reprovada),
                    IssuedValue = month.Sum(r => r.FinalPrice),
                    ApprovedValue = month.Where(r => r.Status == ProposalStatus.Aprovada).Sum(r => r.FinalPrice)
                };
            })
            .ToList();

        var statusCounts = await inPeriod.GroupBy(p => p.Status)
            .Select(g => new { g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.Key, x => x.Count);
        dto.ByStatus = Enum.GetValues<ProposalStatus>()
            .Select(s => new CountItemDto { Key = (int)s, Label = ProposalLabels.Status(s), Count = statusCounts.GetValueOrDefault(s) })
            .ToList();

        var stageCounts = await inPeriod.GroupBy(p => p.Stage)
            .Select(g => new { g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.Key, x => x.Count);
        dto.ByStage = Enum.GetValues<ProposalStage>()
            .Select(s => new CountItemDto { Key = (int)s, Label = ProposalLabels.Stage(s), Count = stageCounts.GetValueOrDefault(s) })
            .ToList();

        dto.TopClients = await TopClientsAsync(inPeriod);
        dto.TopEquipments = await _context.ProposalItems.AsNoTracking()
            .Where(i => inPeriod.Select(p => p.Id).Contains(i.ProposalId))
            .GroupBy(i => i.EquipmentId)
            .Select(g => new CommercialEquipmentDto
            {
                EquipmentId = g.Key,
                EquipmentName = g.Max(i => i.EquipmentName)!,
                ManufacturerName = g.Max(i => i.ManufacturerName)!,
                Proposals = g.Select(i => i.ProposalId).Distinct().Count(),
                Quantity = g.Sum(i => i.EquipmentQuantity),
                TotalValue = g.Sum(i => i.Subtotal)
            })
            .OrderByDescending(e => e.TotalValue)
            .Take(10)
            .ToListAsync();

        var today = BrazilTime.Today;
        var open = await undated.Where(p => p.Status == ProposalStatus.Emitida)
            .OrderBy(p => p.CreatedAt)
            .Take(15)
            .SelectRows()
            .ToListAsync();
        dto.FollowUps = open.Select(r => new FollowUpDto
        {
            Id = r.Id,
            DisplayCode = r.DisplayCode,
            ClientId = r.ClientId,
            ClientName = Display(r.ClientName, r.ClientTradeName),
            ContactName = r.ContactName,
            UserName = r.UserName,
            Stage = r.Stage,
            CreatedAt = r.CreatedAt,
            DaysOpen = (today - BrazilTime.ToLocal(r.CreatedAt).Date).Days,
            TotalPrice = r.TotalPrice,
            FinalPrice = r.FinalPrice
        }).ToList();

        if (includeByUser)
        {
            var users = await inPeriod
                .GroupBy(p => new { p.UserId, UserName = p.User!.Name })
                .Select(g => new
                {
                    g.Key.UserId,
                    g.Key.UserName,
                    Proposals = g.Count(),
                    Approved = g.Count(p => p.Status == ProposalStatus.Aprovada),
                    Rejected = g.Count(p => p.Status == ProposalStatus.Reprovada),
                    TotalValue = g.Sum(p => p.FinalPrice),
                    ApprovedValue = g.Sum(p => p.Status == ProposalStatus.Aprovada ? p.FinalPrice : 0m)
                })
                .ToListAsync();
            dto.ByUser = users
                .Select(u => new CommercialUserDto
                {
                    UserId = u.UserId,
                    UserName = u.UserName,
                    Proposals = u.Proposals,
                    Approved = u.Approved,
                    Rejected = u.Rejected,
                    ConversionRate = Conversion(u.Approved, u.Rejected),
                    TotalValue = u.TotalValue,
                    ApprovedValue = u.ApprovedValue
                })
                .OrderByDescending(u => u.ApprovedValue)
                .ToList();
        }

        return dto;
    }

    public async Task<EngineeringDashboardDto> BuildEngineeringAsync(ProposalFilterQuery filter)
    {
        filter.IncludeSuperseded = false;
        filter.Status = null;

        var (start, end) = filter.ResolveRangeUtc();
        var undated = _context.Proposals.AsNoTracking().ApplyFilters(filter, applyDates: false);
        var today = BrazilTime.Today;

        var openQuery = undated.Where(p => p.Status == ProposalStatus.Aprovada && p.Stage != ProposalStage.Concluida);
        var openRows = await openQuery.SelectRows().ToListAsync();

        var approvedQuery = undated.Where(p => p.Status == ProposalStatus.Aprovada && p.ApprovedAt != null);
        if (start.HasValue) approvedQuery = approvedQuery.Where(p => p.ApprovedAt >= start.Value);
        if (end.HasValue) approvedQuery = approvedQuery.Where(p => p.ApprovedAt < end.Value);
        var approvedInPeriod = await approvedQuery.CountAsync();
        var completedInPeriod = await approvedQuery.CountAsync(p => p.Stage == ProposalStage.Concluida);

        int? DaysRemaining(ProposalRow r) =>
            r.ExpectedDeliveryAt is { } due ? (BrazilTime.ToLocal(due).Date - today).Days : null;

        var dto = new EngineeringDashboardDto
        {
            Period = BuildPeriod(start, end),
            Kpis = new EngineeringKpisDto
            {
                OpenExecution = openRows.Count,
                AwaitingStart = openRows.Count(r => r.Stage is ProposalStage.EmAnalise or ProposalStage.AguardandoCliente),
                InExecution = openRows.Count(r => r.Stage == ProposalStage.EmExecucao),
                Overdue = openRows.Count(r => DaysRemaining(r) < 0),
                DueNext7Days = openRows.Count(r => DaysRemaining(r) is >= 0 and <= 7),
                ApprovedInPeriod = approvedInPeriod,
                CompletedInPeriod = completedInPeriod,
                OpenEngineerHours = openRows.Sum(r => r.EngineerHours),
                OpenTechnicianHours = openRows.Sum(r => r.TechnicianHours),
                OpenEquipmentQuantity = openRows.Sum(r => r.TotalEquipmentQuantity),
                OpenSampleQuantity = openRows.Sum(r => r.TotalSampleQuantity),
                PendingTechnicalAnalysis = await undated.CountAsync(p => p.Status == ProposalStatus.Emitida && p.Stage == ProposalStage.EmAnalise)
            },
            ByStage = Enum.GetValues<ProposalStage>()
                .Select(s => new CountItemDto
                {
                    Key = (int)s,
                    Label = ProposalLabels.Stage(s),
                    Count = s == ProposalStage.Concluida ? completedInPeriod : openRows.Count(r => r.Stage == s)
                })
                .ToList(),
            Queue = openRows
                .Select(r => new ExecutionQueueItemDto
                {
                    Id = r.Id,
                    DisplayCode = r.DisplayCode,
                    ClientId = r.ClientId,
                    ClientName = Display(r.ClientName, r.ClientTradeName),
                    Stage = r.Stage,
                    ApprovedAt = r.ApprovedAt,
                    ExpectedDeliveryAt = r.ExpectedDeliveryAt,
                    DaysRemaining = DaysRemaining(r),
                    ItemsCount = r.ItemsCount,
                    EquipmentQuantity = r.TotalEquipmentQuantity,
                    SampleQuantity = r.TotalSampleQuantity,
                    EngineerHours = r.EngineerHours,
                    TechnicianHours = r.TechnicianHours,
                    Deliverables = ProposalModel.ParseDeliverables(r.DeliverableCodes).ToList()
                })
                .OrderBy(q => q.DaysRemaining ?? int.MaxValue)
                .ToList()
        };

        var monthlyFrom = start ?? MonthsAgoUtc(11, end);
        var monthlyRows = await approvedQuery
            .Where(p => p.ApprovedAt >= monthlyFrom)
            .Select(p => new
            {
                ApprovedAt = p.ApprovedAt!.Value,
                EngineerHours = p.Items.Sum(i => (decimal?)i.EngineerHours) ?? 0m,
                TechnicianHours = p.Items.Sum(i => (decimal?)i.TechnicianHours) ?? 0m,
                p.TotalEquipmentQuantity,
                p.TotalSampleQuantity
            })
            .ToListAsync();
        var byMonth = monthlyRows.ToLookup(r => BrazilTime.MonthKey(r.ApprovedAt));
        dto.Monthly = BuildMonths(start, end)
            .Select(m =>
            {
                var month = byMonth[m.Key].ToList();
                return new EngineeringMonthDto
                {
                    Month = m.Key,
                    Label = m.Label,
                    Approved = month.Count,
                    EngineerHours = month.Sum(r => r.EngineerHours),
                    TechnicianHours = month.Sum(r => r.TechnicianHours),
                    EquipmentQuantity = month.Sum(r => r.TotalEquipmentQuantity),
                    SampleQuantity = month.Sum(r => r.TotalSampleQuantity)
                };
            })
            .ToList();

        var openItems = _context.ProposalItems.AsNoTracking()
            .Where(i => openQuery.Select(p => p.Id).Contains(i.ProposalId));
        dto.TopEquipments = await openItems
            .GroupBy(i => i.EquipmentId)
            .Select(g => new EngineeringEquipmentDto
            {
                EquipmentId = g.Key,
                EquipmentName = g.Max(i => i.EquipmentName)!,
                ManufacturerName = g.Max(i => i.ManufacturerName)!,
                Proposals = g.Select(i => i.ProposalId).Distinct().Count(),
                Quantity = g.Sum(i => i.EquipmentQuantity),
                Samples = g.Sum(i => i.SampleQuantity)
            })
            .OrderByDescending(e => e.Quantity)
            .Take(10)
            .ToListAsync();
        dto.Technologies = await openItems
            .GroupBy(i => i.TechnologyName)
            .Select(g => new EngineeringTechnologyDto { TechnologyName = g.Key, Items = g.Count(), Quantity = g.Sum(i => i.EquipmentQuantity) })
            .OrderByDescending(t => t.Items)
            .ToListAsync();

        dto.Catalog = new EngineeringCatalogHealthDto
        {
            ActiveEquipments = await _context.Equipments.CountAsync(e => e.IsActive),
            InactiveEquipments = await _context.Equipments.CountAsync(e => !e.IsActive),
            Services = await _context.Services.CountAsync(),
            ServicesWithoutHours = (await _context.Services
                    .AsNoTracking()
                    .Include(s => s.Technology)
                    .Include(s => s.Equipment)
                    .Where(s => s.EngineerHours == 0m && s.TechnicianHours == 0m)
                    .ToListAsync())
                .Select(s => new CatalogIssueDto { Id = s.Id, Name = ServiceLabel.Describe(s) })
                .OrderBy(s => s.Name)
                .ToList(),
            EquipmentsWithoutServices = await _context.Equipments
                .Where(e => e.IsActive && !e.Services.Any())
                .OrderBy(e => e.Name)
                .Select(e => new CatalogIssueDto { Id = e.Id, Name = e.Name })
                .ToListAsync()
        };

        return dto;
    }

    private static async Task<CommercialKpisDto> CommercialKpisAsync(IQueryable<ProposalModel> query)
    {
        var byStatus = await query
            .GroupBy(p => p.Status)
            .Select(g => new
            {
                Status = g.Key,
                Count = g.Count(),
                Value = g.Sum(p => p.FinalPrice),
                Quantity = g.Sum(p => p.TotalEquipmentQuantity)
            })
            .ToListAsync();
        var averageMinutesToDecision = await query
            .Where(p => p.DecidedAt != null)
            .Select(p => (double?)EF.Functions.DateDiffMinute(p.CreatedAt, p.DecidedAt!.Value))
            .AverageAsync();
        var activeClients = await query.Select(p => p.CompanyId).Distinct().CountAsync();
        var responseDays = (await query
                .Where(p => p.RequestedAt != null)
                .Select(p => new { p.RequestedAt, p.OriginalIssuedAt })
                .ToListAsync())
            .Select(r => ProposalModel.ComputeResponseDays(r.RequestedAt, r.OriginalIssuedAt) ?? 0)
            .ToList();

        var approved = byStatus.FirstOrDefault(s => s.Status == ProposalStatus.Aprovada);
        var rejected = byStatus.FirstOrDefault(s => s.Status == ProposalStatus.Reprovada);
        var issued = byStatus.FirstOrDefault(s => s.Status == ProposalStatus.Emitida);
        var total = byStatus.Sum(s => s.Count);
        var totalValue = byStatus.Sum(s => s.Value);

        return new CommercialKpisDto
        {
            TotalProposals = total,
            Issued = issued?.Count ?? 0,
            Approved = approved?.Count ?? 0,
            Rejected = rejected?.Count ?? 0,
            ConversionRate = Conversion(approved?.Count ?? 0, rejected?.Count ?? 0),
            TotalValue = totalValue,
            ApprovedValue = approved?.Value ?? 0m,
            PipelineValue = issued?.Value ?? 0m,
            RejectedValue = rejected?.Value ?? 0m,
            AverageTicket = total == 0 ? 0m : Math.Round(totalValue / total, 2),
            AverageDaysToDecision = averageMinutesToDecision is { } minutes ? Math.Round((decimal)(minutes / 1440d), 1) : 0m,
            AverageResponseDays = responseDays.Count == 0 ? null : Math.Round((decimal)responseDays.Average(), 1),
            ActiveClients = activeClients,
            TotalEquipmentQuantity = byStatus.Sum(s => s.Quantity)
        };
    }

    private static async Task<List<CommercialClientDto>> TopClientsAsync(IQueryable<ProposalModel> query)
    {
        var top = await query
            .GroupBy(p => p.CompanyId)
            .Select(g => new
            {
                ClientId = g.Key,
                Proposals = g.Count(),
                Approved = g.Count(p => p.Status == ProposalStatus.Aprovada),
                Rejected = g.Count(p => p.Status == ProposalStatus.Reprovada),
                TotalValue = g.Sum(p => p.FinalPrice),
                ApprovedValue = g.Sum(p => p.Status == ProposalStatus.Aprovada ? p.FinalPrice : 0m),
                LastProposalAt = g.Max(p => p.CreatedAt)
            })
            .OrderByDescending(c => c.ApprovedValue)
            .ThenByDescending(c => c.TotalValue)
            .Take(10)
            .ToListAsync();

        var ids = top.Select(c => c.ClientId).ToList();
        var latestNames = (await query
                .Where(p => ids.Contains(p.CompanyId))
                .Select(p => new { p.CompanyId, p.CreatedAt, p.ClientName, p.ClientTradeName })
                .ToListAsync())
            .GroupBy(p => p.CompanyId)
            .ToDictionary(g => g.Key, g =>
            {
                var latest = g.MaxBy(p => p.CreatedAt)!;
                return Display(latest.ClientName, latest.ClientTradeName);
            });

        return top.Select(c => new CommercialClientDto
        {
            ClientId = c.ClientId,
            ClientName = latestNames.GetValueOrDefault(c.ClientId, string.Empty),
            Proposals = c.Proposals,
            Approved = c.Approved,
            ConversionRate = Conversion(c.Approved, c.Rejected),
            TotalValue = c.TotalValue,
            ApprovedValue = c.ApprovedValue,
            LastProposalAt = c.LastProposalAt
        }).ToList();
    }

    private static IQueryable<ProposalModel> InRange(IQueryable<ProposalModel> query, DateTime? startUtc, DateTime? endUtc)
    {
        if (startUtc.HasValue) query = query.Where(p => p.CreatedAt >= startUtc.Value);
        if (endUtc.HasValue) query = query.Where(p => p.CreatedAt < endUtc.Value);
        return query;
    }

    private static decimal Conversion(int approved, int rejected) =>
        approved + rejected == 0 ? 0m : Math.Round(approved * 100m / (approved + rejected), 1);

    private static string Display(string name, string tradeName) =>
        string.IsNullOrWhiteSpace(tradeName) ? name : tradeName;

    private static DateTime MonthsAgoUtc(int months, DateTime? endUtc = null)
    {
        var reference = endUtc.HasValue ? BrazilTime.ToLocal(endUtc.Value).AddDays(-1) : BrazilTime.Today;
        return BrazilTime.StartOfLocalDayUtc(new DateTime(reference.Year, reference.Month, 1).AddMonths(-months));
    }

    private static List<(string Key, string Label)> BuildMonths(DateTime? startUtc, DateTime? endUtc)
    {
        var today = BrazilTime.Today;
        var last = endUtc.HasValue ? BrazilTime.ToLocal(endUtc.Value).AddDays(-1) : today;
        var first = startUtc.HasValue ? BrazilTime.ToLocal(startUtc.Value) : new DateTime(last.Year, last.Month, 1).AddMonths(-11);
        var cursor = new DateTime(first.Year, first.Month, 1);
        var months = new List<(string, string)>();
        while (cursor <= last && months.Count < 60)
        {
            months.Add(($"{cursor.Year:0000}-{cursor.Month:00}", cursor.ToString("MMM/yy", PtBr)));
            cursor = cursor.AddMonths(1);
        }

        return months;
    }

    private static DashboardPeriodDto BuildPeriod(DateTime? startUtc, DateTime? endUtc)
    {
        var from = startUtc.HasValue ? BrazilTime.ToLocal(startUtc.Value).Date : (DateTime?)null;
        var to = endUtc.HasValue ? BrazilTime.ToLocal(endUtc.Value).Date.AddDays(-1) : (DateTime?)null;
        var label = (from, to) switch
        {
            (null, null) => "Todo o período",
            ({ } f, { } t) => $"{f:dd/MM/yyyy} a {t:dd/MM/yyyy}",
            ({ } f, null) => $"Desde {f:dd/MM/yyyy}",
            (null, { } t) => $"Até {t:dd/MM/yyyy}"
        };
        return new DashboardPeriodDto { From = from, To = to, Label = label };
    }
}
