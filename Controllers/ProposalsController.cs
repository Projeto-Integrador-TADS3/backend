namespace Controllers;

using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Data;
using DTOs;
using Models;
using Models.Enums;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
public class ProposalsController : ControllerBase
{
    private readonly AppDbContext _context;

    public ProposalsController(AppDbContext context)
    {
        _context = context;
    }

    [HttpGet]
    [ProducesResponseType(statusCode: 200, type: typeof(PaginatedProposalDto))]
    [ProducesResponseType(statusCode: 400, type: typeof(ProblemDetails))]
    public async Task<ActionResult<PaginatedProposalDto>> GetAll(
        [FromQuery] ProposalStatus? status,
        [FromQuery(Name = "client_id")] Guid? clientId,
        [FromQuery(Name = "user_id")] Guid? userId,
        [FromQuery(Name = "start_date")] DateTime? startDate,
        [FromQuery(Name = "end_date")] DateTime? endDate,
        [FromQuery(Name = "order_by")] string orderBy = "created_at",
        [FromQuery(Name = "sort_direction")] string sortDirection = "desc",
        [FromQuery] int page = 1,
        [FromQuery] int limit = 20)
    {
        if (page < 1)
        {
            return BadRequest(new { message = "A página deve ser maior ou igual a 1." });
        }

        if (limit is < 1 or > 100)
        {
            return BadRequest(new { message = "O limite deve estar entre 1 e 100." });
        }

        orderBy = orderBy.Trim().ToLowerInvariant();
        if (orderBy is not ("created_at" or "total_price" or "client"))
        {
            return BadRequest(new { message = "Ordenação inválida. Use created_at, total_price ou client." });
        }

        sortDirection = sortDirection.Trim().ToLowerInvariant();
        if (sortDirection is not ("asc" or "desc"))
        {
            return BadRequest(new { message = "Direção inválida. Use asc ou desc." });
        }

        var normalizedStartDate = startDate.HasValue ? AsUtc(startDate.Value) : (DateTime?)null;
        var normalizedEndDate = endDate.HasValue ? AsUtc(endDate.Value) : (DateTime?)null;
        if (normalizedStartDate > normalizedEndDate)
        {
            return BadRequest(new { message = "A data inicial não pode ser posterior à data final." });
        }

        var query = _context.Proposals
            .Include(p => p.Client)
            .Include(p => p.User)
            .Include(p => p.ProposalServices)
            .AsNoTracking()
            .AsQueryable();

        if (status.HasValue)
        {
            query = query.Where(p => p.Status == status.Value);
        }

        if (clientId.HasValue)
        {
            query = query.Where(p => p.ClientId == clientId.Value);
        }

        if (userId.HasValue)
        {
            query = query.Where(p => p.UserId == userId.Value);
        }

        if (normalizedStartDate.HasValue)
        {
            query = query.Where(p => p.CreatedAt >= normalizedStartDate.Value);
        }

        if (normalizedEndDate.HasValue)
        {
            var endExclusive = normalizedEndDate.Value.TimeOfDay == TimeSpan.Zero
                ? normalizedEndDate.Value.AddDays(1)
                : normalizedEndDate.Value.AddTicks(1);
            query = query.Where(p => p.CreatedAt < endExclusive);
        }

        var totalItems = await query.CountAsync();
        var ascending = sortDirection == "asc";
        var orderedQuery = orderBy switch
        {
            "total_price" => ascending
                ? query.OrderBy(p => p.TotalPrice).ThenBy(p => p.Id)
                : query.OrderByDescending(p => p.TotalPrice).ThenByDescending(p => p.Id),
            "client" => ascending
                ? query.OrderBy(p => p.Client!.Name).ThenBy(p => p.Id)
                : query.OrderByDescending(p => p.Client!.Name).ThenByDescending(p => p.Id),
            _ => ascending
                ? query.OrderBy(p => p.CreatedAt).ThenBy(p => p.Id)
                : query.OrderByDescending(p => p.CreatedAt).ThenByDescending(p => p.Id)
        };

        var proposals = await orderedQuery
            .Skip((page - 1) * limit)
            .Take(limit)
            .ToListAsync();

        return Ok(new PaginatedProposalDto
        {
            Items = proposals.Select(p => new ProposalDto
            {
                Id = p.Id,
                ClientId = p.ClientId,
                ClientName = p.Client?.Name ?? string.Empty,
                UserId = p.UserId,
                UserName = p.User?.Name ?? string.Empty,
                Status = p.Status,
                TotalPrice = p.TotalPrice,
                CreatedAt = p.CreatedAt,
                UpdatedAt = p.UpdatedAt,
                ItemsCount = p.ProposalServices.Count,
                Items = p.ProposalServices.Select(ps => new ProposalServiceDto
                {
                    ServiceId = ps.ServiceId,
                    PriceAtTime = ps.PriceAtTime
                }).ToList()
            }),
            Page = page,
            Limit = limit,
            TotalItems = totalItems,
            TotalPages = (int)Math.Ceiling(totalItems / (double)limit)
        });
    }

    private static DateTime AsUtc(DateTime value)
    {
        return value.Kind switch
        {
            DateTimeKind.Utc => value,
            DateTimeKind.Local => value.ToUniversalTime(),
            _ => DateTime.SpecifyKind(value, DateTimeKind.Utc)
        };
    }

    [HttpGet("{id}")]
    [ProducesResponseType(statusCode:200, type: typeof(ProposalDto))]
    [ProducesResponseType(statusCode:404, type: typeof(ProblemDetails))]
    public async Task<ActionResult<ProposalDto>> GetById([FromRoute] Guid id)
    {
        var p = await _context.Proposals.Include(x => x.ProposalServices).FirstOrDefaultAsync(x => x.Id == id);
        if (p == null) return NotFound(new { message = "Proposal not found" });

        var dto = new ProposalDto
        {
            Id = p.Id,
            ClientId = p.ClientId,
            UserId = p.UserId,
            Status = p.Status,
            TotalPrice = p.TotalPrice,
            CreatedAt = p.CreatedAt,
            UpdatedAt = p.UpdatedAt,
            Items = p.ProposalServices.Select(ps => new ProposalServiceDto { ServiceId = ps.ServiceId, PriceAtTime = ps.PriceAtTime }).ToList()
        };

        return Ok(dto);
    }

    [HttpPost]
    [Authorize(Roles = "Comercial,Admin")]
    [ProducesResponseType(statusCode:201, type: typeof(ProposalDto))]
    [ProducesResponseType(statusCode:400, type: typeof(ProblemDetails))]
    public async Task<ActionResult<ProposalDto>> Create([FromBody] CreateProposalRequest req)
    {
        // validate client
        var clientExists = await _context.Clients.AnyAsync(c => c.Id == req.ClientId);
        if (!clientExists) return BadRequest(new { message = "Client not found" });

        if (req.ServiceIds == null || !req.ServiceIds.Any())
        {
            return BadRequest(new { message = "At least one service is required" });
        }

        // load services
        var services = await _context.Services.Where(s => req.ServiceIds.Contains(s.Id)).ToListAsync();
        if (services.Count != req.ServiceIds.Distinct().Count())
        {
            return BadRequest(new { message = "One or more services not found" });
        }

        // determine user id: prefer request value, else try claim
        Guid userId = Guid.Empty;
        if (req.UserId.HasValue && req.UserId.Value != Guid.Empty)
        {
            userId = req.UserId.Value;
        }
        else
        {
            var sub = User?.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (!string.IsNullOrEmpty(sub) && Guid.TryParse(sub, out var parsed))
            {
                userId = parsed;
            }
        }

        if (userId == Guid.Empty)
        {
            return BadRequest(new { message = "User id not provided or not parsable from token" });
        }

        var proposal = new ProposalModel(req.ClientId, userId);

        // add items copying price
        foreach (var svc in services)
        {
            proposal.AddItem(svc);
        }

        _context.Proposals.Add(proposal);
        await _context.SaveChangesAsync();

        var dto = new ProposalDto
        {
            Id = proposal.Id,
            ClientId = proposal.ClientId,
            UserId = proposal.UserId,
            Status = proposal.Status,
            TotalPrice = proposal.TotalPrice,
            CreatedAt = proposal.CreatedAt,
            UpdatedAt = proposal.UpdatedAt,
            Items = proposal.ProposalServices.Select(ps => new ProposalServiceDto { ServiceId = ps.ServiceId, PriceAtTime = ps.PriceAtTime }).ToList()
        };

        return CreatedAtAction(nameof(GetById), new { id = dto.Id }, dto);
    }

    [HttpPost("{id}/approve")]
    [AllowAnonymous]
    [ProducesResponseType(statusCode:200, type: typeof(ProposalDto))]
    [ProducesResponseType(statusCode:404, type: typeof(ProblemDetails))]
    public async Task<ActionResult<ProposalDto>> Approve([FromRoute] Guid id, [FromBody] DTOs.ApproveProposalRequest req)
    {
        var p = await _context.Proposals.Include(x => x.ProposalServices).FirstOrDefaultAsync(x => x.Id == id);
        if (p == null) return NotFound(new { message = "Proposal not found" });
        if (req == null || req.ClientId == Guid.Empty) return BadRequest(new { message = "ClientId is required" });
        if (req.ClientId != p.ClientId) return Forbid();

        p.MarkAsApproved();
        await _context.SaveChangesAsync();

        var dto = new ProposalDto
        {
            Id = p.Id,
            ClientId = p.ClientId,
            UserId = p.UserId,
            Status = p.Status,
            TotalPrice = p.TotalPrice,
            CreatedAt = p.CreatedAt,
            UpdatedAt = p.UpdatedAt,
            Items = p.ProposalServices.Select(ps => new ProposalServiceDto { ServiceId = ps.ServiceId, PriceAtTime = ps.PriceAtTime }).ToList()
        };

        return Ok(dto);
    }

    [HttpPost("{id}/reject")]
    [AllowAnonymous]
    [ProducesResponseType(statusCode:200, type: typeof(ProposalDto))]
    [ProducesResponseType(statusCode:404, type: typeof(ProblemDetails))]
    public async Task<ActionResult<ProposalDto>> Reject([FromRoute] Guid id, [FromBody] DTOs.ApproveProposalRequest req)
    {
        var p = await _context.Proposals.Include(x => x.ProposalServices).FirstOrDefaultAsync(x => x.Id == id);
        if (p == null) return NotFound(new { message = "Proposal not found" });

        if (req == null || req.ClientId == Guid.Empty) return BadRequest(new { message = "ClientId is required" });
        if (req.ClientId != p.ClientId) return Forbid();

        p.MarkAsRejected();
        await _context.SaveChangesAsync();

        var dto = new ProposalDto
        {
            Id = p.Id,
            ClientId = p.ClientId,
            UserId = p.UserId,
            Status = p.Status,
            TotalPrice = p.TotalPrice,
            CreatedAt = p.CreatedAt,
            UpdatedAt = p.UpdatedAt,
            Items = p.ProposalServices.Select(ps => new ProposalServiceDto { ServiceId = ps.ServiceId, PriceAtTime = ps.PriceAtTime }).ToList()
        };

        return Ok(dto);
    }

    [HttpDelete("{id}")]
    [Authorize(Roles = "Comercial,Admin")]
    [ProducesResponseType(statusCode: 204)]
    [ProducesResponseType(statusCode: 404, type: typeof(ProblemDetails))]
    public async Task<IActionResult> Delete([FromRoute] Guid id)
    {
        var proposal = await _context.Proposals
            .Include(p => p.ProposalServices)
            .FirstOrDefaultAsync(p => p.Id == id);

        if (proposal == null) return NotFound(new { message = "Proposal not found" });

        _context.Proposals.Remove(proposal);
        await _context.SaveChangesAsync();
        return NoContent();
    }
}
