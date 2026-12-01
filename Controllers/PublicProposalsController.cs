namespace Controllers;

using Data;
using DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Models;
using Models.Enums;
using Services;

[ApiController]
[Route("api/public/proposals")]
[Produces("application/json")]
[AllowAnonymous]
public class PublicProposalsController : ControllerBase
{
    private readonly AppDbContext _context;
    private readonly ProposalShareLinks _links;
    private readonly ProposalNotifier _notifier;
    private readonly ProposalEditLocks _locks;
    private readonly ProposalDocumentService _documents;

    public PublicProposalsController(AppDbContext context, ProposalShareLinks links, ProposalNotifier notifier, ProposalEditLocks locks, ProposalDocumentService documents)
    {
        _documents = documents;
        _context = context;
        _links = links;
        _notifier = notifier;
        _locks = locks;
    }

    [HttpGet("{token}")]
    [ProducesResponseType(statusCode: 200, type: typeof(PublicProposalDto))]
    [ProducesResponseType(statusCode: 404, type: typeof(ApiErrorDto))]
    public async Task<ActionResult<PublicProposalDto>> Get([FromRoute] string token)
    {
        var proposal = await LoadAsync(token, tracking: false);
        return proposal == null ? LinkNotFound() : Ok(ToDto(proposal, token));
    }

    [HttpGet("{token}/document")]
    [ProducesResponseType(statusCode: 200, type: typeof(ProposalDocumentDto))]
    [ProducesResponseType(statusCode: 404, type: typeof(ApiErrorDto))]
    [ProducesResponseType(statusCode: 409, type: typeof(ApiErrorDto))]
    public async Task<ActionResult<ProposalDocumentDto>> GetDocument([FromRoute] string token)
    {
        var id = _links.Validate(token);
        if (id == null)
        {
            return LinkNotFound();
        }

        var proposal = await _documents.LoadProposalAsync(id.Value, tracking: false);
        var document = await _documents.BuildAsync(proposal, _links.GetExpiration(token) ?? DateTime.UtcNow);

        // O cliente só vê um documento congelado: com o modelo ainda vivo, mudar o texto depois mudaria o que ele já viu.
        if (!document.IsFrozen)
        {
            return Conflict(new { message = "O documento desta proposta ainda não está disponível. Peça ao seu contato comercial." });
        }

        return Ok(ProposalDocumentService.ToClientView(document));
    }

    /// <summary>O cliente baixou o PDF: fica registrado na linha do tempo para o comercial acompanhar.</summary>
    [HttpPost("{token}/document/downloaded")]
    [ProducesResponseType(statusCode: 204)]
    [ProducesResponseType(statusCode: 404, type: typeof(ApiErrorDto))]
    public async Task<IActionResult> DocumentDownloaded([FromRoute] string token, [FromBody] PublicDecisionRequest? req)
    {
        var id = _links.Validate(token);
        if (id == null)
        {
            return LinkNotFound();
        }

        var proposal = await _context.Proposals.AsNoTracking().FirstOrDefaultAsync(p => p.Id == id.Value);
        if (proposal == null)
        {
            return LinkNotFound();
        }

        var who = string.IsNullOrWhiteSpace(req?.DecidedBy)
            ? (string.IsNullOrWhiteSpace(proposal.ContactName) ? proposal.ClientName : proposal.ContactName)
            : req!.DecidedBy!.Trim();
        await _documents.RegisterClientDownloadAsync(id.Value, Truncate(who, 100));
        return NoContent();
    }

    [HttpPost("{token}/approve")]
    [ProducesResponseType(statusCode: 200, type: typeof(PublicProposalDto))]
    [ProducesResponseType(statusCode: 400, type: typeof(ApiErrorDto))]
    [ProducesResponseType(statusCode: 404, type: typeof(ApiErrorDto))]
    [ProducesResponseType(statusCode: 409, type: typeof(ApiErrorDto))]
    public Task<ActionResult<PublicProposalDto>> Approve([FromRoute] string token, [FromBody] PublicDecisionRequest? req) =>
        DecideAsync(token, req, ProposalStatus.Aprovada);

    [HttpPost("{token}/reject")]
    [ProducesResponseType(statusCode: 200, type: typeof(PublicProposalDto))]
    [ProducesResponseType(statusCode: 400, type: typeof(ApiErrorDto))]
    [ProducesResponseType(statusCode: 404, type: typeof(ApiErrorDto))]
    [ProducesResponseType(statusCode: 409, type: typeof(ApiErrorDto))]
    public Task<ActionResult<PublicProposalDto>> Reject([FromRoute] string token, [FromBody] PublicDecisionRequest? req) =>
        DecideAsync(token, req, ProposalStatus.Reprovada);

    private async Task<ActionResult<PublicProposalDto>> DecideAsync(string token, PublicDecisionRequest? req, ProposalStatus status)
    {
        var proposal = await LoadAsync(token, tracking: true);
        if (proposal == null)
        {
            return LinkNotFound();
        }

        if (!proposal.IsCurrentRevision)
        {
            return BadRequest(new { message = "Esta revisão foi substituída por uma mais recente. Peça o novo link ao seu contato comercial." });
        }

        if (proposal.Status != ProposalStatus.Emitida)
        {
            return BadRequest(new { message = "Esta proposta já foi respondida." });
        }

        if (await _locks.GetActiveAsync(proposal.Code) != null)
        {
            return Conflict(new { message = "Nossa equipe está atualizando esta proposta neste momento. Tente novamente em alguns minutos." });
        }

        var who = string.IsNullOrWhiteSpace(req?.DecidedBy)
            ? (string.IsNullOrWhiteSpace(proposal.ContactName) ? proposal.ClientName : proposal.ContactName)
            : req!.DecidedBy!.Trim();
        proposal.UpdateStatus(status, null, $"Cliente ({Truncate(who, 100)})");
        await _context.SaveChangesAsync();
        await _notifier.NotifyAsync(proposal, ProposalChangeAction.Status);
        return Ok(ToDto(proposal, token));
    }

    private async Task<ProposalModel?> LoadAsync(string token, bool tracking)
    {
        var id = _links.Validate(token);
        if (id == null)
        {
            return null;
        }

        IQueryable<ProposalModel> query = _context.Proposals
            .Include(p => p.User)
            .Include(p => p.Items).ThenInclude(i => i.Services)
            .AsSplitQuery();
        if (!tracking)
        {
            query = query.AsNoTracking();
        }

        return await query.FirstOrDefaultAsync(p => p.Id == id.Value);
    }

    private NotFoundObjectResult LinkNotFound() =>
        NotFound(new { message = "Link inválido ou expirado. Peça um novo link ao seu contato comercial." });

    private static string Truncate(string value, int max) => value.Length <= max ? value : value[..max];

    private PublicProposalDto ToDto(ProposalModel p, string token) =>
        ProposalMapper.ToPublicDto(p, _links.GetExpiration(token) ?? DateTime.UtcNow);
}
