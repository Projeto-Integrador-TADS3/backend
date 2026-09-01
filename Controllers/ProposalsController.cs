namespace Controllers;

using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Data;
using DTOs;
using Models;
using Models.Enums;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using Utils;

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
    [ProducesResponseType(statusCode:200, type: typeof(IEnumerable<ProposalDto>))]
    public async Task<ActionResult<IEnumerable<ProposalDto>>> GetAll()
    {
        var proposals = await _context.Proposals
            .Include(p => p.ProposalServices)
            .AsNoTracking()
            .ToListAsync();

        var dtos = proposals.Select(p => new ProposalDto
        {
            Id = p.Id,
            ClientId = p.ClientId,
            UserId = p.UserId,
            Status = p.Status,
            Stage = p.Stage,
            TotalPrice = PriceRedaction.Redact(p.TotalPrice, User),
            CreatedAt = p.CreatedAt,
            UpdatedAt = p.UpdatedAt,
            Items = p.ProposalServices.Select(ps => new ProposalServiceDto { ServiceId = ps.ServiceId, PriceAtTime = PriceRedaction.Redact(ps.PriceAtTime, User) }).ToList()
        });

        return Ok(dtos);
    }

    [HttpGet("{id}")]
    [ProducesResponseType(statusCode:200, type: typeof(ProposalDto))]
    [ProducesResponseType(statusCode:404, type: typeof(ProblemDetails))]
    public async Task<ActionResult<ProposalDto>> GetById([FromRoute] Guid id)
    {
        var p = await _context.Proposals.Include(x => x.ProposalServices).FirstOrDefaultAsync(x => x.Id == id);
        if (p == null) return NotFound(new { message = "Proposta não encontrada" });

        var dto = new ProposalDto
        {
            Id = p.Id,
            ClientId = p.ClientId,
            UserId = p.UserId,
            Status = p.Status,
            Stage = p.Stage,
            TotalPrice = PriceRedaction.Redact(p.TotalPrice, User),
            CreatedAt = p.CreatedAt,
            UpdatedAt = p.UpdatedAt,
            Items = p.ProposalServices.Select(ps => new ProposalServiceDto { ServiceId = ps.ServiceId, PriceAtTime = PriceRedaction.Redact(ps.PriceAtTime, User) }).ToList()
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
        if (!clientExists) return BadRequest(new { message = "Cliente não encontrado" });

        if (req.ServiceIds == null || !req.ServiceIds.Any())
        {
            return BadRequest(new { message = "Pelo menos um serviço é obrigatório" });
        }

        // load services
        var services = await _context.Services.Where(s => req.ServiceIds.Contains(s.Id)).ToListAsync();
        if (services.Count != req.ServiceIds.Distinct().Count())
        {
            return BadRequest(new { message = "Um ou mais serviços não foram encontrados" });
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
            return BadRequest(new { message = "ID do usuário não informado ou inválido no token" });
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
            Stage = proposal.Stage,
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
        if (p == null) return NotFound(new { message = "Proposta não encontrada" });
        if (req == null || req.ClientId == Guid.Empty) return BadRequest(new { message = "Cliente é obrigatório" });
        if (req.ClientId != p.ClientId) return Forbid();

        p.MarkAsApproved();
        await _context.SaveChangesAsync();

        var dto = new ProposalDto
        {
            Id = p.Id,
            ClientId = p.ClientId,
            UserId = p.UserId,
            Status = p.Status,
            Stage = p.Stage,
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
        if (p == null) return NotFound(new { message = "Proposta não encontrada" });

        if (req == null || req.ClientId == Guid.Empty) return BadRequest(new { message = "Cliente é obrigatório" });
        if (req.ClientId != p.ClientId) return Forbid();

        p.MarkAsRejected();
        await _context.SaveChangesAsync();

        var dto = new ProposalDto
        {
            Id = p.Id,
            ClientId = p.ClientId,
            UserId = p.UserId,
            Status = p.Status,
            Stage = p.Stage,
            TotalPrice = p.TotalPrice,
            CreatedAt = p.CreatedAt,
            UpdatedAt = p.UpdatedAt,
            Items = p.ProposalServices.Select(ps => new ProposalServiceDto { ServiceId = ps.ServiceId, PriceAtTime = ps.PriceAtTime }).ToList()
        };

        return Ok(dto);
    }

    [HttpPut("{id}/stage")]
    [Authorize(Roles = "Comercial,Admin,Engenheiro")]
    [ProducesResponseType(statusCode: 200, type: typeof(ProposalDto))]
    [ProducesResponseType(statusCode: 400, type: typeof(ProblemDetails))]
    [ProducesResponseType(statusCode: 404, type: typeof(ProblemDetails))]
    public async Task<ActionResult<ProposalDto>> UpdateStage([FromRoute] Guid id, [FromBody] UpdateProposalStageRequest req)
    {
        var p = await _context.Proposals.Include(x => x.ProposalServices).FirstOrDefaultAsync(x => x.Id == id);
        if (p == null) return NotFound(new { message = "Proposta não encontrada" });

        try
        {
            p.UpdateStage(req.Stage);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }

        await _context.SaveChangesAsync();

        var dto = new ProposalDto
        {
            Id = p.Id,
            ClientId = p.ClientId,
            UserId = p.UserId,
            Status = p.Status,
            Stage = p.Stage,
            TotalPrice = PriceRedaction.Redact(p.TotalPrice, User),
            CreatedAt = p.CreatedAt,
            UpdatedAt = p.UpdatedAt,
            Items = p.ProposalServices.Select(ps => new ProposalServiceDto { ServiceId = ps.ServiceId, PriceAtTime = PriceRedaction.Redact(ps.PriceAtTime, User) }).ToList()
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

        if (proposal == null) return NotFound(new { message = "Proposta não encontrada" });

        _context.Proposals.Remove(proposal);
        await _context.SaveChangesAsync();
        return NoContent();
    }
}
