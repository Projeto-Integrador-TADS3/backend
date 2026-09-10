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
using Services;

[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
public class ProposalsController : ControllerBase
{
    private readonly AppDbContext _context;
    private readonly ProposalCodeGenerator _codeGenerator;

    public ProposalsController(AppDbContext context, ProposalCodeGenerator codeGenerator)
    {
        _context = context;
        _codeGenerator = codeGenerator;
    }

    [HttpGet]
    [ProducesResponseType(statusCode: 200, type: typeof(IEnumerable<ProposalDto>))]
    public async Task<ActionResult<IEnumerable<ProposalDto>>> GetAll()
    {
        var proposals = await _context.Proposals
            .Include(p => p.ProposalServices)
            .AsNoTracking()
            .OrderByDescending(p => p.CreatedAt)
            .ToListAsync();

        return Ok(proposals.Select(ToDto));
    }

    [HttpGet("{id}")]
    [ProducesResponseType(statusCode: 200, type: typeof(ProposalDto))]
    [ProducesResponseType(statusCode: 404, type: typeof(ProblemDetails))]
    public async Task<ActionResult<ProposalDto>> GetById([FromRoute] Guid id)
    {
        var proposal = await _context.Proposals
            .Include(x => x.ProposalServices)
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == id);
        if (proposal == null)
        {
            return NotFound(new { message = "Proposta não encontrada" });
        }

        return Ok(ToDto(proposal));
    }

    [HttpPost]
    [Authorize(Roles = "Comercial,Admin")]
    [ProducesResponseType(statusCode: 201, type: typeof(ProposalDto))]
    [ProducesResponseType(statusCode: 400, type: typeof(ProblemDetails))]
    public async Task<ActionResult<ProposalDto>> Create([FromBody] CreateProposalRequest req)
    {
        var companyExists = await _context.Companies.AnyAsync(c => c.Id == req.ClientId);
        if (!companyExists)
        {
            return BadRequest(new { message = "Cliente não encontrado" });
        }

        if (req.ServiceIds == null || !req.ServiceIds.Any())
        {
            return BadRequest(new { message = "Pelo menos um serviço é obrigatório" });
        }

        var distinctServiceIds = req.ServiceIds.Distinct().ToList();
        var services = await _context.Services.Where(s => distinctServiceIds.Contains(s.Id)).ToListAsync();
        if (services.Count != distinctServiceIds.Count)
        {
            return BadRequest(new { message = "Um ou mais serviços não foram encontrados" });
        }

        var userId = ResolveUserId(req.UserId);
        if (userId == Guid.Empty)
        {
            return BadRequest(new { message = "ID do usuário não informado ou inválido no token" });
        }

        await using var transaction = await _context.Database.BeginTransactionAsync();
        var code = await _codeGenerator.GenerateAsync(DateTime.UtcNow.Year);
        var proposal = new ProposalModel(req.ClientId, userId, code);

        foreach (var service in services)
        {
            proposal.AddItem(service);
        }

        _context.Proposals.Add(proposal);
        await _context.SaveChangesAsync();
        await transaction.CommitAsync();

        return CreatedAtAction(nameof(GetById), new { id = proposal.Id }, ToDto(proposal));
    }

    [HttpPost("{id}/approve")]
    [AllowAnonymous]
    [ProducesResponseType(statusCode: 200, type: typeof(ProposalDto))]
    [ProducesResponseType(statusCode: 404, type: typeof(ProblemDetails))]
    public async Task<ActionResult<ProposalDto>> Approve([FromRoute] Guid id, [FromBody] ApproveProposalRequest req)
    {
        var proposal = await _context.Proposals
            .Include(x => x.ProposalServices)
            .FirstOrDefaultAsync(x => x.Id == id);
        if (proposal == null)
        {
            return NotFound(new { message = "Proposta não encontrada" });
        }

        if (req == null || req.ClientId == Guid.Empty)
        {
            return BadRequest(new { message = "Cliente é obrigatório" });
        }

        if (req.ClientId != proposal.CompanyId)
        {
            return Forbid();
        }

        proposal.MarkAsApproved();
        await _context.SaveChangesAsync();
        return Ok(ToDto(proposal));
    }

    [HttpPost("{id}/reject")]
    [AllowAnonymous]
    [ProducesResponseType(statusCode: 200, type: typeof(ProposalDto))]
    [ProducesResponseType(statusCode: 404, type: typeof(ProblemDetails))]
    public async Task<ActionResult<ProposalDto>> Reject([FromRoute] Guid id, [FromBody] ApproveProposalRequest req)
    {
        var proposal = await _context.Proposals
            .Include(x => x.ProposalServices)
            .FirstOrDefaultAsync(x => x.Id == id);
        if (proposal == null)
        {
            return NotFound(new { message = "Proposta não encontrada" });
        }

        if (req == null || req.ClientId == Guid.Empty)
        {
            return BadRequest(new { message = "Cliente é obrigatório" });
        }

        if (req.ClientId != proposal.CompanyId)
        {
            return Forbid();
        }

        proposal.MarkAsRejected();
        await _context.SaveChangesAsync();
        return Ok(ToDto(proposal));
    }

    [HttpPut("{id}/stage")]
    [Authorize(Roles = "Comercial,Admin,Engenheiro")]
    [ProducesResponseType(statusCode: 200, type: typeof(ProposalDto))]
    [ProducesResponseType(statusCode: 400, type: typeof(ProblemDetails))]
    [ProducesResponseType(statusCode: 404, type: typeof(ProblemDetails))]
    public async Task<ActionResult<ProposalDto>> UpdateStage([FromRoute] Guid id, [FromBody] UpdateProposalStageRequest req)
    {
        var proposal = await _context.Proposals
            .Include(x => x.ProposalServices)
            .FirstOrDefaultAsync(x => x.Id == id);
        if (proposal == null)
        {
            return NotFound(new { message = "Proposta não encontrada" });
        }

        try
        {
            proposal.UpdateStage(req.Stage);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }

        await _context.SaveChangesAsync();
        return Ok(ToDto(proposal));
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

        if (proposal == null)
        {
            return NotFound(new { message = "Proposta não encontrada" });
        }

        _context.Proposals.Remove(proposal);
        await _context.SaveChangesAsync();
        return NoContent();
    }

    private Guid ResolveUserId(Guid? requestedUserId)
    {
        if (requestedUserId.HasValue && requestedUserId.Value != Guid.Empty)
        {
            return requestedUserId.Value;
        }

        var sub = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        return Guid.TryParse(sub, out var userId) ? userId : Guid.Empty;
    }

    private ProposalDto ToDto(ProposalModel proposal)
    {
        return new ProposalDto
        {
            Id = proposal.Id,
            ClientId = proposal.CompanyId,
            Code = proposal.Code,
            UserId = proposal.UserId,
            Status = proposal.Status,
            Stage = proposal.Stage,
            TotalPrice = PriceRedaction.Redact(proposal.TotalPrice, User),
            CreatedAt = proposal.CreatedAt,
            UpdatedAt = proposal.UpdatedAt,
            ApprovedAt = proposal.ApprovedAt,
            Items = proposal.ProposalServices.Select(item => new ProposalServiceDto
            {
                ServiceId = item.ServiceId,
                PriceAtTime = PriceRedaction.Redact(item.PriceAtTime, User),
                BasePriceAtTime = PriceRedaction.Redact(item.BasePriceAtTime, User),
                FinancialPriceAtTime = PriceRedaction.Redact(item.FinancialPriceAtTime, User),
                CommercialPriceAtTime = PriceRedaction.Redact(item.CommercialPriceAtTime, User),
                CommercialWeightAtTime = item.CommercialWeightAtTime
            }).ToList()
        };
    }
}
