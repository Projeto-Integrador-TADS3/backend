namespace Controllers;

using Data;
using DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Models;
using Models.Enums;
using Utils;

[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
[Authorize]
public class DashboardController : ControllerBase
{
    private readonly AppDbContext _context;

    public DashboardController(AppDbContext context)
    {
        _context = context;
    }

    [HttpGet("summary")]
    [ProducesResponseType(statusCode: 200, type: typeof(DashboardSummaryDto))]
    [ProducesResponseType(statusCode: 400, type: typeof(ApiErrorDto))]
    public async Task<ActionResult<DashboardSummaryDto>> GetSummary(
        [FromQuery] int? month,
        [FromQuery] int? year)
    {
        if (month is < 1 or > 12)
        {
            return BadRequest(new { message = "Mês deve estar entre 1 e 12." });
        }

        if (year is < 2000 or > 9999)
        {
            return BadRequest(new { message = "Ano inválido." });
        }

        if (month.HasValue && !year.HasValue)
        {
            return BadRequest(new { message = "Informe o ano ao filtrar por mês." });
        }

        IQueryable<ProposalModel> proposalsQuery = _context.Proposals
            .Include(p => p.Company)
            .Include(p => p.User)
            .Include(p => p.Items)
            .Where(p => p.SupersededByProposalId == null)
            .AsSplitQuery()
            .AsNoTracking();

        if (year.HasValue)
        {
            var start = month.HasValue
                ? new DateTime(year.Value, month.Value, 1, 0, 0, 0, DateTimeKind.Utc)
                : new DateTime(year.Value, 1, 1, 0, 0, 0, DateTimeKind.Utc);
            var end = month.HasValue ? start.AddMonths(1) : start.AddYears(1);
            proposalsQuery = proposalsQuery.Where(p => p.CreatedAt >= start && p.CreatedAt < end);
        }

        var proposals = await proposalsQuery.ToListAsync();
        var equipmentsByManufacturer = await _context.Manufacturers
            .Include(m => m.Equipments)
            .AsNoTracking()
            .OrderBy(m => m.Name)
            .Select(m => new DashboardManufacturerItemDto
            {
                ManufacturerId = m.Id,
                ManufacturerName = m.Name,
                TotalEquipments = m.Equipments.Count,
                ActiveEquipments = m.Equipments.Count(e => e.IsActive)
            })
            .ToListAsync();

        var approvedProposals = proposals.Where(p => p.Status == ProposalStatus.Aprovada).ToList();
        var summary = new DashboardSummaryDto
        {
            TotalProposals = proposals.Count,
            IssuedProposals = proposals.Count(p => p.Status == ProposalStatus.Emitida),
            ApprovedProposals = approvedProposals.Count,
            RejectedProposals = proposals.Count(p => p.Status == ProposalStatus.Reprovada),
            TotalRevenue = PriceRedaction.Redact(proposals.Sum(p => p.FinalPrice), User),
            ApprovedRevenue = PriceRedaction.Redact(approvedProposals.Sum(p => p.FinalPrice), User),
            AverageTicket = PriceRedaction.Redact(proposals.Count == 0 ? 0m : proposals.Average(p => p.FinalPrice), User),
            TotalClients = await _context.Companies.CountAsync(),
            TotalServices = await _context.Services.CountAsync(),
            InternalServices = await _context.Services.CountAsync(s => s.Type == ServiceType.Interno),
            ExternalServices = await _context.Services.CountAsync(s => s.Type == ServiceType.Externo),
            TotalEquipments = equipmentsByManufacturer.Sum(item => item.TotalEquipments),
            ActiveEquipments = equipmentsByManufacturer.Sum(item => item.ActiveEquipments),
            StatusBreakdown = proposals
                .GroupBy(p => p.Status)
                .OrderBy(group => group.Key)
                .Select(group => new DashboardStatusItemDto
                {
                    Status = (int)group.Key,
                    Label = group.Key.ToString(),
                    Count = group.Count(),
                    Revenue = PriceRedaction.Redact(group.Sum(p => p.FinalPrice), User)
                })
                .ToList(),
            MonthlyRevenue = proposals
                .GroupBy(p => new { p.CreatedAt.Year, p.CreatedAt.Month })
                .OrderBy(group => group.Key.Year)
                .ThenBy(group => group.Key.Month)
                .TakeLast(6)
                .Select(group => new DashboardMonthItemDto
                {
                    Month = $"{group.Key.Month:00}/{group.Key.Year}",
                    Count = group.Count(),
                    Revenue = PriceRedaction.Redact(group.Sum(p => p.FinalPrice), User)
                })
                .ToList(),
            EquipmentsByManufacturer = equipmentsByManufacturer
                .OrderByDescending(item => item.TotalEquipments)
                .Take(5)
                .ToList(),
            RecentProposals = proposals
                .OrderByDescending(p => p.CreatedAt)
                .Take(8)
                .Select(p => new DashboardRecentProposalDto
                {
                    Id = p.Id,
                    ClientId = p.CompanyId,
                    ClientName = p.Company?.Name ?? string.Empty,
                    UserId = p.UserId,
                    UserName = p.User?.Name ?? string.Empty,
                    Status = (int)p.Status,
                    TotalPrice = PriceRedaction.Redact(p.TotalPrice, User),
                    FinalPrice = PriceRedaction.Redact(p.FinalPrice, User),
                    CreatedAt = p.CreatedAt,
                    ItemsCount = p.Items.Count,
                    Code = p.Code
                })
                .ToList()
        };

        return Ok(summary);
    }
}
