namespace Controllers;

using Data;
using DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Models.Enums;
using Utils;

[ApiController]
[Route("api/reports/clients")]
[Produces("application/json")]
[Authorize]
public class ClientReportsController : ControllerBase
{
    private readonly AppDbContext _context;

    public ClientReportsController(AppDbContext context)
    {
        _context = context;
    }

    [HttpGet]
    [ProducesResponseType(statusCode: 200, type: typeof(IEnumerable<ClientReportDto>))]
    [ProducesResponseType(statusCode: 400, type: typeof(ProblemDetails))]
    public async Task<ActionResult<IEnumerable<ClientReportDto>>> Get(
        [FromQuery] Guid? clientId,
        [FromQuery(Name = "from")] DateTime? fromDate,
        [FromQuery(Name = "to")] DateTime? toDate)
    {
        if (fromDate.HasValue && toDate.HasValue && fromDate > toDate)
        {
            return BadRequest(new { message = "A data inicial não pode ser posterior à data final." });
        }

        var query = _context.Proposals
            .Include(p => p.Company)
            .Where(p => p.SupersededByProposalId == null)
            .AsNoTracking();

        if (clientId.HasValue)
        {
            query = query.Where(p => p.CompanyId == clientId.Value);
        }

        if (fromDate.HasValue)
        {
            query = query.Where(p => p.CreatedAt >= BrazilTime.StartOfLocalDayUtc(fromDate.Value));
        }

        if (toDate.HasValue)
        {
            var exclusiveEnd = BrazilTime.StartOfLocalDayUtc(toDate.Value.Date.AddDays(1));
            query = query.Where(p => p.CreatedAt < exclusiveEnd);
        }

        var proposals = await query.ToListAsync();
        var reports = proposals
            .GroupBy(p => new
            {
                p.CompanyId,
                Name = p.Company?.Name ?? string.Empty,
                Cnpj = p.Company?.Cnpj ?? string.Empty
            })
            .OrderBy(group => group.Key.Name)
            .Select(group =>
            {
                var approved = group.Where(p => p.Status == ProposalStatus.Aprovada).ToList();
                var sent = group.Count();
                var averageTime = approved
                    .Where(p => p.ApprovedAt.HasValue)
                    .Select(p => (p.ApprovedAt!.Value - p.CreatedAt).TotalDays)
                    .DefaultIfEmpty(0d)
                    .Average();

                return new ClientReportDto
                {
                    ClientId = group.Key.CompanyId,
                    ClientName = group.Key.Name,
                    Cnpj = group.Key.Cnpj,
                    TotalSpent = PriceRedaction.Redact(approved.Sum(p => p.TotalPrice), User),
                    AverageTimeDays = Math.Round((decimal)averageTime, 2),
                    TotalProposals = sent,
                    SentProposals = sent,
                    ApprovedProposals = approved.Count,
                    RejectedProposals = group.Count(p => p.Status == ProposalStatus.Reprovada),
                    ApprovalRate = sent == 0 ? 0m : Math.Round(approved.Count * 100m / sent, 2),
                    LastProposalAt = group.Max(p => (DateTime?)p.CreatedAt)
                };
            })
            .ToList();

        if (clientId.HasValue && reports.Count == 0)
        {
            var clientExists = await _context.Companies.AnyAsync(c => c.Id == clientId.Value);
            if (!clientExists)
            {
                return NotFound(new { message = "Cliente não encontrado" });
            }
        }

        return Ok(reports);
    }
}
