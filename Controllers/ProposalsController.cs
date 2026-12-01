namespace Controllers;

using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Data;
using DTOs;
using Models.Enums;
using Microsoft.EntityFrameworkCore;
using Utils;
using Services;
using Queries;

[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
public class ProposalsController : ControllerBase
{
    private readonly AppDbContext _context;
    private readonly ProposalService _proposals;
    private readonly ProposalEditLocks _locks;

    public ProposalsController(AppDbContext context, ProposalService proposals, ProposalEditLocks locks)
    {
        _context = context;
        _proposals = proposals;
        _locks = locks;
    }

    [HttpGet]
    [ProducesResponseType(statusCode: 200, type: typeof(IEnumerable<ProposalDto>))]
    public async Task<ActionResult<IEnumerable<ProposalDto>>> GetAll(
        [FromQuery] bool includeSuperseded = false,
        [FromQuery] Guid? clientId = null)
    {
        var query = _context.Proposals.WithDetails().AsNoTracking();
        if (!includeSuperseded)
        {
            query = query.Where(p => p.SupersededByProposalId == null);
        }

        if (clientId.HasValue)
        {
            query = query.Where(p => p.CompanyId == clientId.Value);
        }

        var proposals = await query.OrderByDescending(p => p.CreatedAt).ToListAsync();
        return Ok(proposals.Select(p => ProposalMapper.ToDto(p, User)));
    }

    [HttpGet("list")]
    [Authorize]
    [ProducesResponseType(statusCode: 200, type: typeof(ProposalListResponseDto))]
    [ProducesResponseType(statusCode: 400, type: typeof(ApiErrorDto))]
    public async Task<ActionResult<ProposalListResponseDto>> List([FromQuery] ProposalListQuery query)
    {
        if (query.Validate() is { } error) return BadRequest(new { message = error });

        var page = Math.Max(1, query.Page);
        var pageSize = Math.Clamp(query.PageSize, 1, 200);
        var filtered = _context.Proposals.AsNoTracking().ApplyFilters(query);

        var totalsRows = await filtered
            .Select(p => new
            {
                p.Status,
                p.TotalPrice,
                p.FinalPrice,
                p.TotalEquipmentQuantity,
                p.TotalSampleQuantity,
                EngineerHours = p.Items.Sum(i => (decimal?)i.EngineerHours) ?? 0m,
                TechnicianHours = p.Items.Sum(i => (decimal?)i.TechnicianHours) ?? 0m
            })
            .ToListAsync();

        var rows = await filtered
            .Sort(query.Sort, PriceRedaction.CanSeePrices(User))
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .SelectRows()
            .ToListAsync();

        var locks = await _locks.GetActiveAsync(rows.Where(r => r.IsCurrentRevision).Select(r => r.Code));
        var items = rows.Select(r =>
        {
            var item = ProposalMapper.ToListItem(r, User);
            item.EditingByUserName = r.IsCurrentRevision ? locks.GetValueOrDefault(r.Code)?.UserName : null;
            return item;
        }).ToList();

        var totalCount = totalsRows.Count;
        return Ok(new ProposalListResponseDto
        {
            Items = items,
            Page = page,
            PageSize = pageSize,
            TotalCount = totalCount,
            TotalPages = (int)Math.Ceiling(totalCount / (double)pageSize),
            Totals = new ProposalListTotalsDto
            {
                Count = totalCount,
                Issued = totalsRows.Count(r => r.Status == ProposalStatus.Emitida),
                Approved = totalsRows.Count(r => r.Status == ProposalStatus.Aprovada),
                Rejected = totalsRows.Count(r => r.Status == ProposalStatus.Reprovada),
                TotalEquipmentQuantity = totalsRows.Sum(r => r.TotalEquipmentQuantity),
                TotalSampleQuantity = totalsRows.Sum(r => r.TotalSampleQuantity),
                EngineerHours = totalsRows.Sum(r => r.EngineerHours),
                TechnicianHours = totalsRows.Sum(r => r.TechnicianHours),
                TotalPrice = PriceRedaction.Redact(totalsRows.Sum(r => r.TotalPrice), User),
                FinalPrice = PriceRedaction.Redact(totalsRows.Sum(r => r.FinalPrice), User),
                ApprovedPrice = PriceRedaction.Redact(totalsRows.Where(r => r.Status == ProposalStatus.Aprovada).Sum(r => r.FinalPrice), User)
            }
        });
    }

    [HttpGet("export")]
    [Authorize]
    [Produces("text/csv")]
    public async Task<IActionResult> Export([FromQuery] ProposalListQuery query)
    {
        if (query.Validate() is { } error) return BadRequest(new { message = error });

        var canSeePrices = PriceRedaction.CanSeePrices(User);
        var rows = await _context.Proposals.AsNoTracking()
            .ApplyFilters(query)
            .Sort(query.Sort, canSeePrices)
            .Take(10_000)
            .SelectRows()
            .ToListAsync();

        var bytes = ProposalCsvExporter.Build(rows, includePrices: canSeePrices);
        return File(bytes, "text/csv; charset=utf-8", $"propostas-{BrazilTime.Today:yyyy-MM-dd}.csv");
    }

    [HttpGet("{id}")]
    [ProducesResponseType(statusCode: 200, type: typeof(ProposalDto))]
    [ProducesResponseType(statusCode: 404, type: typeof(ApiErrorDto))]
    public async Task<ActionResult<ProposalDto>> GetById([FromRoute] Guid id) => Ok(await LoadDtoAsync(id));

    [HttpGet("{id}/revisions")]
    [ProducesResponseType(statusCode: 200, type: typeof(IEnumerable<ProposalRevisionSummaryDto>))]
    [ProducesResponseType(statusCode: 404, type: typeof(ApiErrorDto))]
    public async Task<ActionResult<IEnumerable<ProposalRevisionSummaryDto>>> GetRevisions([FromRoute] Guid id)
    {
        var code = await _context.Proposals.Where(p => p.Id == id).Select(p => p.Code).FirstOrDefaultAsync()
            ?? throw new NotFoundException("Proposta não encontrada");

        var revisions = await _context.Proposals
            .Include(p => p.User)
            .AsNoTracking()
            .Where(p => p.Code == code)
            .OrderBy(p => p.Revision)
            .ToListAsync();

        return Ok(revisions.Select(p => ProposalMapper.ToRevisionSummary(p, User)));
    }

    [HttpPost]
    [Authorize(Roles = "Comercial,Admin")]
    [ProducesResponseType(statusCode: 201, type: typeof(ProposalDto))]
    [ProducesResponseType(statusCode: 400, type: typeof(ApiErrorDto))]
    public async Task<ActionResult<ProposalDto>> Create([FromBody] CreateProposalRequest req)
    {
        var created = await _proposals.CreateAsync(req, User);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, await LoadDtoAsync(created.Id));
    }

    [HttpPost("{id}/revisions")]
    [Authorize(Roles = "Comercial,Admin")]
    [ProducesResponseType(statusCode: 201, type: typeof(ProposalDto))]
    [ProducesResponseType(statusCode: 400, type: typeof(ApiErrorDto))]
    [ProducesResponseType(statusCode: 404, type: typeof(ApiErrorDto))]
    [ProducesResponseType(statusCode: 409, type: typeof(ApiErrorDto))]
    public async Task<ActionResult<ProposalDto>> CreateRevision([FromRoute] Guid id, [FromBody] CreateProposalRequest req)
    {
        var revision = await _proposals.ReviseAsync(id, req, User);
        return CreatedAtAction(nameof(GetById), new { id = revision.Id }, await LoadDtoAsync(revision.Id));
    }

    [HttpPost("{id}/lock")]
    [Authorize(Roles = "Comercial,Admin")]
    [ProducesResponseType(statusCode: 200, type: typeof(ProposalEditLockDto))]
    [ProducesResponseType(statusCode: 400, type: typeof(ApiErrorDto))]
    [ProducesResponseType(statusCode: 404, type: typeof(ApiErrorDto))]
    [ProducesResponseType(statusCode: 409, type: typeof(ApiErrorDto))]
    public async Task<ActionResult<ProposalEditLockDto>> AcquireLock([FromRoute] Guid id, [FromBody] AcquireProposalLockRequest? req)
    {
        var proposal = await _context.Proposals.AsNoTracking().FirstOrDefaultAsync(p => p.Id == id)
            ?? throw new NotFoundException("Proposta não encontrada");

        if (!proposal.IsCurrentRevision)
        {
            return BadRequest(new { message = "Apenas a revisão atual pode ser editada." });
        }

        if (proposal.Status == ProposalStatus.Aprovada)
        {
            return BadRequest(new { message = "Proposta aprovada não pode ser revisada." });
        }

        if (User.GetUserId() is not { } userId)
        {
            return Unauthorized();
        }

        try
        {
            var force = req?.Force == true && User.IsInRole("Admin");
            var acquired = await _locks.AcquireAsync(proposal, userId, User.GetUserName(), force);
            return Ok(_locks.ToDto(acquired, userId));
        }
        catch (ProposalLockedException ex)
        {
            return Conflict(new { message = ex.Message, @lock = ex.Holder == null ? null : _locks.ToDto(ex.Holder, userId) });
        }
    }

    [HttpDelete("{id}/lock")]
    [Authorize(Roles = "Comercial,Admin")]
    [ProducesResponseType(statusCode: 204)]
    [ProducesResponseType(statusCode: 404, type: typeof(ApiErrorDto))]
    public async Task<IActionResult> ReleaseLock([FromRoute] Guid id)
    {
        var proposal = await _context.Proposals.AsNoTracking().FirstOrDefaultAsync(p => p.Id == id)
            ?? throw new NotFoundException("Proposta não encontrada");

        if (User.GetUserId() is { } userId)
        {
            await _locks.ReleaseAsync(proposal, userId);
        }

        return NoContent();
    }

    [HttpPost("{id}/share-link")]
    [Authorize(Roles = "Comercial,Admin")]
    [ProducesResponseType(statusCode: 200, type: typeof(ProposalShareLinkDto))]
    [ProducesResponseType(statusCode: 400, type: typeof(ApiErrorDto))]
    [ProducesResponseType(statusCode: 404, type: typeof(ApiErrorDto))]
    public async Task<ActionResult<ProposalShareLinkDto>> CreateShareLink([FromRoute] Guid id, [FromServices] ProposalShareLinks links, [FromServices] ProposalDocumentService documents)
    {
        var proposal = await _context.Proposals.AsNoTracking().FirstOrDefaultAsync(p => p.Id == id)
            ?? throw new NotFoundException("Proposta não encontrada");

        if (!proposal.IsCurrentRevision)
        {
            return BadRequest(new { message = "Gere o link a partir da revisão atual da proposta." });
        }

        // A partir daqui o que o cliente vê no documento fica congelado e o texto só muda com uma revisão nova.
        await documents.PrepareShareAsync(proposal.Id);

        var (token, expiresAt) = links.Create(proposal.Id);
        return Ok(new ProposalShareLinkDto { Token = token, ExpiresAt = expiresAt });
    }

    [HttpPost("{id}/approve")]
    [Authorize(Roles = "Comercial,Admin")]
    [ProducesResponseType(statusCode: 200, type: typeof(ProposalDto))]
    [ProducesResponseType(statusCode: 404, type: typeof(ApiErrorDto))]
    [ProducesResponseType(statusCode: 409, type: typeof(ApiErrorDto))]
    public Task<ActionResult<ProposalDto>> Approve([FromRoute] Guid id, [FromBody] ApproveProposalRequest? req) =>
        ChangeStatusAsync(id, req, ProposalStatus.Aprovada);

    [HttpPost("{id}/reject")]
    [Authorize(Roles = "Comercial,Admin")]
    [ProducesResponseType(statusCode: 200, type: typeof(ProposalDto))]
    [ProducesResponseType(statusCode: 404, type: typeof(ApiErrorDto))]
    [ProducesResponseType(statusCode: 409, type: typeof(ApiErrorDto))]
    public Task<ActionResult<ProposalDto>> Reject([FromRoute] Guid id, [FromBody] ApproveProposalRequest? req) =>
        ChangeStatusAsync(id, req, ProposalStatus.Reprovada);

    [HttpPut("{id}/stage")]
    [Authorize(Roles = "Comercial,Admin,Engenheiro")]
    [ProducesResponseType(statusCode: 200, type: typeof(ProposalDto))]
    [ProducesResponseType(statusCode: 400, type: typeof(ApiErrorDto))]
    [ProducesResponseType(statusCode: 404, type: typeof(ApiErrorDto))]
    [ProducesResponseType(statusCode: 409, type: typeof(ApiErrorDto))]
    public async Task<ActionResult<ProposalDto>> UpdateStage([FromRoute] Guid id, [FromBody] UpdateProposalStageRequest req)
    {
        var proposal = await _proposals.ChangeStageAsync(id, req.Stage, User);
        return Ok(await LoadDtoAsync(proposal.Id));
    }

    [HttpDelete("{id}")]
    [Authorize(Roles = "Comercial,Admin")]
    [ProducesResponseType(statusCode: 204)]
    [ProducesResponseType(statusCode: 404, type: typeof(ApiErrorDto))]
    [ProducesResponseType(statusCode: 409, type: typeof(ApiErrorDto))]
    public async Task<IActionResult> Delete([FromRoute] Guid id)
    {
        await _proposals.DeleteAsync(id, User);
        return NoContent();
    }

    private async Task<ActionResult<ProposalDto>> ChangeStatusAsync(Guid id, ApproveProposalRequest? req, ProposalStatus status)
    {
        var proposal = await _proposals.ChangeStatusAsync(id, req?.ClientId, status, User);
        return Ok(await LoadDtoAsync(proposal.Id));
    }

    private async Task<ProposalDto> LoadDtoAsync(Guid id)
    {
        var proposal = await _context.Proposals.WithDetails().AsNoTracking().FirstOrDefaultAsync(p => p.Id == id)
            ?? throw new NotFoundException("Proposta não encontrada");

        var dto = ProposalMapper.ToDto(proposal, User);
        if (proposal.IsCurrentRevision && await _locks.GetActiveAsync(proposal.Code) is { } editLock)
        {
            dto.EditLock = _locks.ToDto(editLock, User.GetUserId());
        }

        return dto;
    }
}
