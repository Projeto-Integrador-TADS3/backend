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

    public PublicProposalsController(AppDbContext context, ProposalShareLinks links, ProposalNotifier notifier, ProposalEditLocks locks)
    {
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

    private PublicProposalDto ToDto(ProposalModel p, string token)
    {
        return new PublicProposalDto
        {
            DisplayCode = p.DisplayCode,
            IsCurrentRevision = p.IsCurrentRevision,
            Status = p.Status,
            Stage = p.Stage,
            CreatedAt = p.CreatedAt,
            ApprovedAt = p.ApprovedAt,
            LinkExpiresAt = _links.GetExpiration(token) ?? DateTime.UtcNow,
            CanDecide = p.IsCurrentRevision && p.Status == ProposalStatus.Emitida,
            IssuedBy = p.User?.Name ?? string.Empty,
            Notes = p.Notes,
            Client = new ProposalClientSnapshotDto
            {
                Name = p.ClientName,
                TradeName = p.ClientTradeName,
                Cnpj = p.ClientCnpj,
                StateRegistration = p.ClientStateRegistration,
                MunicipalRegistration = p.ClientMunicipalRegistration,
                Email = p.ClientEmail,
                Phone = p.ClientPhone,
                FullAddress = p.ClientFullAddress,
                City = p.ClientCity,
                State = p.ClientState,
                ClientVersion = p.ClientVersion,
                Contact = string.IsNullOrWhiteSpace(p.ContactName)
                    ? null
                    : new ProposalContactSnapshotDto { Name = p.ContactName, Email = p.ContactEmail, Phone = p.ContactPhone, Role = p.ContactRole }
            },
            TotalPrice = p.TotalPrice,
            DiscountAmount = p.DiscountAmount,
            FinalPrice = p.FinalPrice,
            PaymentTermsText = p.PaymentTermsText,
            LaboratoryName = p.LaboratoryName,
            RequestedAt = p.RequestedAt,
            Language = p.Language,
            ResultLanguage = p.ResultLanguage,
            Deliverables = p.Deliverables.ToList(),
            CertificationBodyName = p.CertificationBodyName,
            CertificationBodyReference = p.CertificationBodyReference,
            TotalEquipmentQuantity = p.TotalEquipmentQuantity,
            TotalSampleQuantity = p.TotalSampleQuantity,
            Items = p.Items.OrderBy(i => i.Order).Select(i => new PublicProposalItemDto
            {
                EquipmentName = i.EquipmentName,
                EquipmentModel = i.EquipmentModelName,
                ManufacturerName = i.ManufacturerName,
                Requirement = i.Requirement,
                Scope = i.Scope,
                TechnologyName = i.TechnologyName,
                TechnologyDescription = i.TechnologyDescription,
                EquipmentQuantity = i.EquipmentQuantity,
                SampleQuantity = i.SampleQuantity,
                Subtotal = i.Subtotal,
                Services = i.Services.OrderBy(s => s.Description).Select(s => new PublicProposalServiceDto
                {
                    Description = s.Description,
                    DeadlineDays = s.DeadlineDays,
                    UnitPrice = s.PriceAtTime,
                    LineTotal = s.LineTotal
                }).ToList()
            }).ToList()
        };
    }
}
