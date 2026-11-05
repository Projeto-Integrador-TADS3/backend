namespace Controllers;

using System.Globalization;
using Data;
using DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Models.Enums;
using Queries;
using Utils;

/// <summary>
/// Painéis dedicados por perfil. Cada endpoint só existe para os perfis que podem vê-lo:
/// o painel de engenharia não calcula nem devolve nenhum valor monetário.
/// </summary>
[ApiController]
[Route("api/dashboard")]
[Produces("application/json")]
[Authorize]
public class RoleDashboardsController : ControllerBase
{
    private static readonly CultureInfo PtBr = new("pt-BR");
    private readonly AppDbContext _context;

    public RoleDashboardsController(AppDbContext context)
    {
        _context = context;
    }

    /// <summary>Painel comercial: funil, conversão, valores, clientes e follow-ups. Datas = emissão.</summary>
    [HttpGet("commercial")]
    [Authorize(Roles = "Comercial,Admin")]
    [ProducesResponseType(statusCode: 200, type: typeof(CommercialDashboardDto))]
    [ProducesResponseType(statusCode: 400, type: typeof(ProblemDetails))]
    public async Task<ActionResult<CommercialDashboardDto>> Commercial([FromQuery] ProposalFilterQuery filter)
    {
        if (filter.Validate() is { } error) return BadRequest(new { message = error });
        filter.IncludeSuperseded = false;

        var (start, end) = filter.ResolveRangeUtc();
        var undated = _context.Proposals.AsNoTracking().ApplyFilters(filter, applyDates: false);
        var inPeriod = InRange(undated, start, end);

        var rows = await inPeriod.SelectRows().ToListAsync();
        var dto = new CommercialDashboardDto
        {
            Period = BuildPeriod(start, end),
            Kpis = BuildCommercialKpis(rows)
        };

        if (start.HasValue && end.HasValue)
        {
            var length = end.Value - start.Value;
            var previousRows = await InRange(undated, start.Value - length, start.Value).SelectRows().ToListAsync();
            dto.PreviousKpis = BuildCommercialKpis(previousRows);
        }

        var monthlyRows = start.HasValue
            ? rows
            : await InRange(undated, MonthsAgoUtc(11, end), end).SelectRows().ToListAsync();
        dto.Monthly = BuildMonths(start, end, monthlyRows.Select(r => r.CreatedAt))
            .Select(m =>
            {
                var month = monthlyRows.Where(r => BrazilTime.MonthKey(r.CreatedAt) == m.Key).ToList();
                return new CommercialMonthDto
                {
                    Month = m.Key,
                    Label = m.Label,
                    Issued = month.Count,
                    Approved = month.Count(r => r.Status == ProposalStatus.Aprovada),
                    Rejected = month.Count(r => r.Status == ProposalStatus.Reprovada),
                    IssuedValue = month.Sum(r => r.TotalPrice),
                    ApprovedValue = month.Where(r => r.Status == ProposalStatus.Aprovada).Sum(r => r.TotalPrice)
                };
            })
            .ToList();

        dto.ByStatus = Enum.GetValues<ProposalStatus>()
            .Select(s => new CountItemDto { Key = (int)s, Label = ProposalLabels.Status(s), Count = rows.Count(r => r.Status == s) })
            .ToList();
        dto.ByStage = Enum.GetValues<ProposalStage>()
            .Select(s => new CountItemDto { Key = (int)s, Label = ProposalLabels.Stage(s), Count = rows.Count(r => r.Stage == s) })
            .ToList();

        dto.TopClients = rows
            .GroupBy(r => r.ClientId)
            .Select(g => new CommercialClientDto
            {
                ClientId = g.Key,
                ClientName = Display(g.OrderByDescending(r => r.CreatedAt).First()),
                Proposals = g.Count(),
                Approved = g.Count(r => r.Status == ProposalStatus.Aprovada),
                ConversionRate = Conversion(g.Count(r => r.Status == ProposalStatus.Aprovada), g.Count(r => r.Status == ProposalStatus.Reprovada)),
                TotalValue = g.Sum(r => r.TotalPrice),
                ApprovedValue = g.Where(r => r.Status == ProposalStatus.Aprovada).Sum(r => r.TotalPrice),
                LastProposalAt = g.Max(r => r.CreatedAt)
            })
            .OrderByDescending(c => c.ApprovedValue)
            .ThenByDescending(c => c.TotalValue)
            .Take(10)
            .ToList();

        var proposalIds = inPeriod.Select(p => p.Id);
        var items = await _context.ProposalItems.AsNoTracking()
            .Where(i => proposalIds.Contains(i.ProposalId))
            .Select(i => new { i.ProposalId, i.EquipmentId, i.EquipmentName, i.ManufacturerName, i.EquipmentQuantity, i.Subtotal })
            .ToListAsync();
        dto.TopEquipments = items
            .GroupBy(i => i.EquipmentId)
            .Select(g => new CommercialEquipmentDto
            {
                EquipmentId = g.Key,
                EquipmentName = g.First().EquipmentName,
                ManufacturerName = g.First().ManufacturerName,
                Proposals = g.Select(i => i.ProposalId).Distinct().Count(),
                Quantity = g.Sum(i => i.EquipmentQuantity),
                TotalValue = g.Sum(i => i.Subtotal)
            })
            .OrderByDescending(e => e.TotalValue)
            .Take(10)
            .ToList();

        // Follow-up olha todas as emitidas em aberto (o período não esconde pendências).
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
            ClientName = Display(r),
            ContactName = r.ContactName,
            UserName = r.UserName,
            Stage = r.Stage,
            CreatedAt = r.CreatedAt,
            DaysOpen = (today - BrazilTime.ToLocal(r.CreatedAt).Date).Days,
            TotalPrice = r.TotalPrice
        }).ToList();

        if (User.IsInRole("Admin"))
        {
            dto.ByUser = rows
                .GroupBy(r => new { r.UserId, r.UserName })
                .Select(g => new CommercialUserDto
                {
                    UserId = g.Key.UserId,
                    UserName = g.Key.UserName,
                    Proposals = g.Count(),
                    Approved = g.Count(r => r.Status == ProposalStatus.Aprovada),
                    Rejected = g.Count(r => r.Status == ProposalStatus.Reprovada),
                    ConversionRate = Conversion(g.Count(r => r.Status == ProposalStatus.Aprovada), g.Count(r => r.Status == ProposalStatus.Reprovada)),
                    TotalValue = g.Sum(r => r.TotalPrice),
                    ApprovedValue = g.Where(r => r.Status == ProposalStatus.Aprovada).Sum(r => r.TotalPrice)
                })
                .OrderByDescending(u => u.ApprovedValue)
                .ToList();
        }

        return Ok(dto);
    }

    /// <summary>
    /// Painel de engenharia: fila de execução, prazos, horas e demanda técnica. Sem valores.
    /// Datas = aprovação. A fila e os indicadores "em aberto" ignoram o período.
    /// </summary>
    [HttpGet("engineering")]
    [Authorize(Roles = "Engenheiro,Admin")]
    [ProducesResponseType(statusCode: 200, type: typeof(EngineeringDashboardDto))]
    [ProducesResponseType(statusCode: 400, type: typeof(ProblemDetails))]
    public async Task<ActionResult<EngineeringDashboardDto>> Engineering([FromQuery] ProposalFilterQuery filter)
    {
        if (filter.Validate() is { } error) return BadRequest(new { message = error });
        filter.IncludeSuperseded = false;
        filter.Status = null; // o painel define seus próprios recortes de status

        var (start, end) = filter.ResolveRangeUtc();
        var undated = _context.Proposals.AsNoTracking().ApplyFilters(filter, applyDates: false);
        var today = BrazilTime.Today;

        var openQuery = undated.Where(p => p.Status == ProposalStatus.Aprovada && p.Stage != ProposalStage.Concluida);
        var openRows = await openQuery.SelectRows().ToListAsync();

        var approvedQuery = undated.Where(p => p.Status == ProposalStatus.Aprovada && p.ApprovedAt != null);
        if (start.HasValue) approvedQuery = approvedQuery.Where(p => p.ApprovedAt >= start.Value);
        if (end.HasValue) approvedQuery = approvedQuery.Where(p => p.ApprovedAt < end.Value);
        var approvedRows = await approvedQuery.SelectRows().ToListAsync();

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
                ApprovedInPeriod = approvedRows.Count,
                CompletedInPeriod = approvedRows.Count(r => r.Stage == ProposalStage.Concluida),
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
                    Count = s == ProposalStage.Concluida
                        ? approvedRows.Count(r => r.Stage == s)
                        : openRows.Count(r => r.Stage == s)
                })
                .ToList(),
            Queue = openRows
                .Select(r => new ExecutionQueueItemDto
                {
                    Id = r.Id,
                    DisplayCode = r.DisplayCode,
                    ClientId = r.ClientId,
                    ClientName = Display(r),
                    Stage = r.Stage,
                    ApprovedAt = r.ApprovedAt,
                    ExpectedDeliveryAt = r.ExpectedDeliveryAt,
                    DaysRemaining = DaysRemaining(r),
                    ItemsCount = r.ItemsCount,
                    EquipmentQuantity = r.TotalEquipmentQuantity,
                    SampleQuantity = r.TotalSampleQuantity,
                    EngineerHours = r.EngineerHours,
                    TechnicianHours = r.TechnicianHours
                })
                .OrderBy(q => q.DaysRemaining ?? int.MaxValue)
                .ToList()
        };

        var monthlyRows = start.HasValue
            ? approvedRows
            : approvedRows.Where(r => r.ApprovedAt >= MonthsAgoUtc(11, end)).ToList();
        dto.Monthly = BuildMonths(start, end, monthlyRows.Select(r => r.ApprovedAt!.Value))
            .Select(m =>
            {
                var month = monthlyRows.Where(r => BrazilTime.MonthKey(r.ApprovedAt!.Value) == m.Key).ToList();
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

        // Demanda técnica atual: itens das propostas em execução.
        var openIds = openQuery.Select(p => p.Id);
        var items = await _context.ProposalItems.AsNoTracking()
            .Where(i => openIds.Contains(i.ProposalId))
            .Select(i => new { i.ProposalId, i.EquipmentId, i.EquipmentName, i.ManufacturerName, i.TechnologyName, i.EquipmentQuantity, i.SampleQuantity })
            .ToListAsync();
        dto.TopEquipments = items
            .GroupBy(i => i.EquipmentId)
            .Select(g => new EngineeringEquipmentDto
            {
                EquipmentId = g.Key,
                EquipmentName = g.First().EquipmentName,
                ManufacturerName = g.First().ManufacturerName,
                Proposals = g.Select(i => i.ProposalId).Distinct().Count(),
                Quantity = g.Sum(i => i.EquipmentQuantity),
                Samples = g.Sum(i => i.SampleQuantity)
            })
            .OrderByDescending(e => e.Quantity)
            .Take(10)
            .ToList();
        dto.Technologies = items
            .GroupBy(i => i.TechnologyName)
            .Select(g => new EngineeringTechnologyDto { TechnologyName = g.Key, Items = g.Count(), Quantity = g.Sum(i => i.EquipmentQuantity) })
            .OrderByDescending(t => t.Items)
            .ToList();

        dto.Catalog = new EngineeringCatalogHealthDto
        {
            ActiveEquipments = await _context.Equipments.CountAsync(e => e.IsActive),
            InactiveEquipments = await _context.Equipments.CountAsync(e => !e.IsActive),
            CriticalAnalyses = await _context.CriticalAnalyses.CountAsync(),
            AnalysesWithoutHours = await _context.CriticalAnalyses
                .Where(a => a.EngineerHours == 0m && a.TechnicianHours == 0m)
                .OrderBy(a => a.Title)
                .Select(a => new CatalogIssueDto { Id = a.Id, Name = a.Title })
                .ToListAsync(),
            EquipmentsWithoutServices = await _context.Equipments
                .Where(e => e.IsActive && !e.Services.Any())
                .OrderBy(e => e.Name)
                .Select(e => new CatalogIssueDto { Id = e.Id, Name = e.Name })
                .ToListAsync()
        };

        return Ok(dto);
    }

    private static IQueryable<Models.ProposalModel> InRange(IQueryable<Models.ProposalModel> query, DateTime? startUtc, DateTime? endUtc)
    {
        if (startUtc.HasValue) query = query.Where(p => p.CreatedAt >= startUtc.Value);
        if (endUtc.HasValue) query = query.Where(p => p.CreatedAt < endUtc.Value);
        return query;
    }

    private static CommercialKpisDto BuildCommercialKpis(List<ProposalRow> rows)
    {
        var approved = rows.Where(r => r.Status == ProposalStatus.Aprovada).ToList();
        var rejected = rows.Where(r => r.Status == ProposalStatus.Reprovada).ToList();
        var issued = rows.Where(r => r.Status == ProposalStatus.Emitida).ToList();
        // Aprovadas e reprovadas: da emissão até a decisão.
        var decisionDays = rows
            .Where(r => r.DecidedAt.HasValue)
            .Select(r => (decimal)(r.DecidedAt!.Value - r.CreatedAt).TotalDays)
            .ToList();

        return new CommercialKpisDto
        {
            TotalProposals = rows.Count,
            Issued = issued.Count,
            Approved = approved.Count,
            Rejected = rejected.Count,
            ConversionRate = Conversion(approved.Count, rejected.Count),
            TotalValue = rows.Sum(r => r.TotalPrice),
            ApprovedValue = approved.Sum(r => r.TotalPrice),
            PipelineValue = issued.Sum(r => r.TotalPrice),
            RejectedValue = rejected.Sum(r => r.TotalPrice),
            AverageTicket = rows.Count == 0 ? 0m : Math.Round(rows.Average(r => r.TotalPrice), 2),
            AverageDaysToDecision = decisionDays.Count == 0 ? 0m : Math.Round(decisionDays.Average(), 1),
            ActiveClients = rows.Select(r => r.ClientId).Distinct().Count(),
            TotalEquipmentQuantity = rows.Sum(r => r.TotalEquipmentQuantity)
        };
    }

    private static decimal Conversion(int approved, int rejected) =>
        approved + rejected == 0 ? 0m : Math.Round(approved * 100m / (approved + rejected), 1);

    private static string Display(ProposalRow r) =>
        string.IsNullOrWhiteSpace(r.ClientTradeName) ? r.ClientName : r.ClientTradeName;

    /// <summary>Início do mês N meses antes do mês de referência (fim do período, ou hoje).</summary>
    private static DateTime MonthsAgoUtc(int months, DateTime? endUtc = null)
    {
        var reference = endUtc.HasValue ? BrazilTime.ToLocal(endUtc.Value).AddDays(-1) : BrazilTime.Today;
        return BrazilTime.StartOfLocalDayUtc(new DateTime(reference.Year, reference.Month, 1).AddMonths(-months));
    }

    /// <summary>Meses do período (ou os 12 últimos), sem buracos.</summary>
    private static List<(string Key, string Label)> BuildMonths(DateTime? startUtc, DateTime? endUtc, IEnumerable<DateTime> dates)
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
