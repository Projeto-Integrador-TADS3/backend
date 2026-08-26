namespace Controllers;

using Data;
using DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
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
    public async Task<ActionResult<DashboardSummaryDto>> GetSummary()
    {
        var proposals = await _context.Proposals
            .Include(p => p.Client)
            .Include(p => p.User)
            .Include(p => p.ProposalServices)
            .AsNoTracking()
            .ToListAsync();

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

        var totalServices = await _context.Services.CountAsync();
        var internalServices = await _context.Services.CountAsync(s => s.Type == ServiceType.Interno);
        var externalServices = await _context.Services.CountAsync(s => s.Type == ServiceType.Externo);
        var totalEquipments = equipmentsByManufacturer.Sum(item => item.TotalEquipments);
        var activeEquipments = equipmentsByManufacturer.Sum(item => item.ActiveEquipments);
        var approvedProposals = proposals.Where(p => p.Status == ProposalStatus.Aprovada).ToList();

        var summary = new DashboardSummaryDto
        {
            TotalProposals = proposals.Count,
            IssuedProposals = proposals.Count(p => p.Status == ProposalStatus.Emitida),
            ApprovedProposals = approvedProposals.Count,
            RejectedProposals = proposals.Count(p => p.Status == ProposalStatus.Reprovada),
            TotalRevenue = PriceRedaction.Redact(proposals.Sum(p => p.TotalPrice), User),
            ApprovedRevenue = PriceRedaction.Redact(approvedProposals.Sum(p => p.TotalPrice), User),
            AverageTicket = PriceRedaction.Redact(proposals.Count == 0 ? 0m : proposals.Average(p => p.TotalPrice), User),
            TotalClients = await _context.Clients.CountAsync(),
            TotalEquipments = totalEquipments,
            ActiveEquipments = activeEquipments,
            TotalServices = totalServices,
            InternalServices = internalServices,
            ExternalServices = externalServices,
            StatusBreakdown = proposals
                .GroupBy(p => p.Status)
                .OrderBy(group => group.Key)
                .Select(group => new DashboardStatusItemDto
                {
                    Status = (int)group.Key,
                    Label = group.Key.ToString(),
                    Count = group.Count(),
                    Revenue = PriceRedaction.Redact(group.Sum(p => p.TotalPrice), User)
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
                    Revenue = PriceRedaction.Redact(group.Sum(p => p.TotalPrice), User)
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
                    ClientId = p.ClientId,
                    ClientName = p.Client?.Name ?? string.Empty,
                    UserId = p.UserId,
                    UserName = p.User?.Name ?? string.Empty,
                    Status = (int)p.Status,
                    TotalPrice = PriceRedaction.Redact(p.TotalPrice, User),
                    CreatedAt = p.CreatedAt,
                    ItemsCount = p.ProposalServices.Count
                })
                .ToList()
        };

        return Ok(summary);
    }
}
