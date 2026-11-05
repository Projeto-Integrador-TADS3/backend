namespace Controllers;

using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Data;
using DTOs;
using Models;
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
    private readonly ProposalCodeGenerator _codeGenerator;
    private readonly ProposalNotifier _notifier;
    private readonly ProposalEditLocks _locks;

    public ProposalsController(AppDbContext context, ProposalCodeGenerator codeGenerator, ProposalNotifier notifier, ProposalEditLocks locks)
    {
        _context = context;
        _codeGenerator = codeGenerator;
        _notifier = notifier;
        _locks = locks;
    }

    [HttpGet]
    [ProducesResponseType(statusCode: 200, type: typeof(IEnumerable<ProposalDto>))]
    public async Task<ActionResult<IEnumerable<ProposalDto>>> GetAll(
        [FromQuery] bool includeSuperseded = false,
        [FromQuery] Guid? clientId = null)
    {
        var query = WithDetails(_context.Proposals).AsNoTracking();
        if (!includeSuperseded)
        {
            query = query.Where(p => p.SupersededByProposalId == null);
        }

        if (clientId.HasValue)
        {
            query = query.Where(p => p.CompanyId == clientId.Value);
        }

        var proposals = await query.OrderByDescending(p => p.CreatedAt).ToListAsync();
        return Ok(proposals.Select(ToDto));
    }

    [HttpGet("list")]
    [Authorize]
    [ProducesResponseType(statusCode: 200, type: typeof(ProposalListResponseDto))]
    [ProducesResponseType(statusCode: 400, type: typeof(ProblemDetails))]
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
                p.TotalEquipmentQuantity,
                p.TotalSampleQuantity,
                EngineerHours = p.Items.Sum(i => (decimal?)i.EngineerHours) ?? 0m,
                TechnicianHours = p.Items.Sum(i => (decimal?)i.TechnicianHours) ?? 0m
            })
            .ToListAsync();

        var rows = await Sort(filtered, query.Sort)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .SelectRows()
            .ToListAsync();

        var locks = await _locks.GetActiveAsync(rows.Where(r => r.IsCurrentRevision).Select(r => r.Code));
        var items = rows.Select(r =>
        {
            var item = ToListItem(r);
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
                ApprovedPrice = PriceRedaction.Redact(totalsRows.Where(r => r.Status == ProposalStatus.Aprovada).Sum(r => r.TotalPrice), User)
            }
        });
    }

    [HttpGet("export")]
    [Authorize]
    [Produces("text/csv")]
    public async Task<IActionResult> Export([FromQuery] ProposalListQuery query)
    {
        if (query.Validate() is { } error) return BadRequest(new { message = error });

        var rows = await Sort(_context.Proposals.AsNoTracking().ApplyFilters(query), query.Sort)
            .Take(10_000)
            .SelectRows()
            .ToListAsync();

        var bytes = ProposalCsvExporter.Build(rows, includePrices: PriceRedaction.CanSeePrices(User));
        return File(bytes, "text/csv; charset=utf-8", $"propostas-{BrazilTime.Today:yyyy-MM-dd}.csv");
    }

    [HttpGet("{id}")]
    [ProducesResponseType(statusCode: 200, type: typeof(ProposalDto))]
    [ProducesResponseType(statusCode: 404, type: typeof(ProblemDetails))]
    public async Task<ActionResult<ProposalDto>> GetById([FromRoute] Guid id)
    {
        var proposal = await WithDetails(_context.Proposals)
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == id);
        if (proposal == null)
        {
            return NotFound(new { message = "Proposta não encontrada" });
        }

        return Ok(await WithLockAsync(ToDto(proposal), proposal));
    }

    [HttpGet("{id}/revisions")]
    [ProducesResponseType(statusCode: 200, type: typeof(IEnumerable<ProposalRevisionSummaryDto>))]
    [ProducesResponseType(statusCode: 404, type: typeof(ProblemDetails))]
    public async Task<ActionResult<IEnumerable<ProposalRevisionSummaryDto>>> GetRevisions([FromRoute] Guid id)
    {
        var code = await _context.Proposals.Where(p => p.Id == id).Select(p => p.Code).FirstOrDefaultAsync();
        if (code == null)
        {
            return NotFound(new { message = "Proposta não encontrada" });
        }

        var revisions = await _context.Proposals
            .Include(p => p.User)
            .AsNoTracking()
            .Where(p => p.Code == code)
            .OrderBy(p => p.Revision)
            .ToListAsync();

        return Ok(revisions.Select(p => new ProposalRevisionSummaryDto
        {
            Id = p.Id,
            Revision = p.Revision,
            DisplayCode = p.DisplayCode,
            Status = p.Status,
            Stage = p.Stage,
            IsCurrentRevision = p.IsCurrentRevision,
            RevisionReason = p.RevisionReason,
            CreatedAt = p.CreatedAt,
            UserName = p.User?.Name ?? string.Empty,
            SupersededAt = p.SupersededAt,
            TotalPrice = PriceRedaction.Redact(p.TotalPrice, User)
        }));
    }

    [HttpPost]
    [Authorize(Roles = "Comercial,Admin")]
    [ProducesResponseType(statusCode: 201, type: typeof(ProposalDto))]
    [ProducesResponseType(statusCode: 400, type: typeof(ProblemDetails))]
    public async Task<ActionResult<ProposalDto>> Create([FromBody] CreateProposalRequest req)
    {
        if (req.ClientId is not { } clientId || clientId == Guid.Empty)
        {
            return BadRequest(new { message = "Cliente é obrigatório" });
        }

        var userId = ResolveUserId(req.UserId);
        if (userId == Guid.Empty)
        {
            return BadRequest(new { message = "ID do usuário não informado ou inválido no token" });
        }

        var company = await LoadCompanyAsync(clientId);
        var contact = ResolveContact(company, req.ContactId);
        var catalog = await LoadCatalogAsync(req.Items);

        return await SaveNewProposalAsync(ProposalChangeAction.Created, async () =>
        {
            var code = await _codeGenerator.GenerateAsync(DateTime.UtcNow.Year);
            var created = new ProposalModel(
                company.Id,
                userId,
                code,
                ProposalClientSnapshot.FromCompany(company, contact),
                req.Notes);

            AddItems(created, req.Items, catalog);
            created.AddEvent(ProposalEventType.Created, null, created.DisplayCode, User.GetUserId(), User.GetUserName());
            return created;
        });
    }

    [HttpPost("{id}/revisions")]
    [Authorize(Roles = "Comercial,Admin")]
    [ProducesResponseType(statusCode: 201, type: typeof(ProposalDto))]
    [ProducesResponseType(statusCode: 400, type: typeof(ProblemDetails))]
    [ProducesResponseType(statusCode: 404, type: typeof(ProblemDetails))]
    public async Task<ActionResult<ProposalDto>> CreateRevision([FromRoute] Guid id, [FromBody] CreateProposalRequest req)
    {
        var current = await _context.Proposals.FirstOrDefaultAsync(p => p.Id == id);
        if (current == null)
        {
            return NotFound(new { message = "Proposta não encontrada" });
        }

        if (!current.IsCurrentRevision)
        {
            return BadRequest(new { message = "Apenas a revisão atual pode ser revisada." });
        }

        if (current.Status == ProposalStatus.Aprovada)
        {
            return BadRequest(new { message = "Proposta aprovada não pode ser revisada." });
        }

        var userId = ResolveUserId(req.UserId);
        if (userId == Guid.Empty)
        {
            return BadRequest(new { message = "ID do usuário não informado ou inválido no token" });
        }

        await _locks.EnsureHeldByAsync(current.Code, User.GetUserId());

        var company = await LoadCompanyAsync(req.ClientId is { } cid && cid != Guid.Empty ? cid : current.CompanyId);
        var contact = ResolveContact(company, req.ContactId ?? current.ContactId);
        var catalog = await LoadCatalogAsync(req.Items);

        // Revisões simultâneas colidem no índice único (Code, Revision) e viram 409.
        var result = await SaveNewProposalAsync(ProposalChangeAction.Revised, async () =>
        {
            var created = new ProposalModel(
                company.Id,
                userId,
                current.Code,
                ProposalClientSnapshot.FromCompany(company, contact),
                req.Notes ?? current.Notes,
                current.Revision + 1,
                current.Id,
                req.RevisionReason);

            AddItems(created, req.Items, catalog);
            created.AddEvent(
                ProposalEventType.Revised,
                ProposalModel.FormatRevision(current.Revision),
                ProposalModel.FormatRevision(created.Revision),
                User.GetUserId(),
                User.GetUserName());

            current.MarkSuperseded(created.Id);
            await _locks.RemoveAsync(current.Code);
            return created;
        });

        await _notifier.NotifyLockAsync(current.Code, current.Id, null);
        return result;
    }

    [HttpPost("{id}/lock")]
    [Authorize(Roles = "Comercial,Admin")]
    [ProducesResponseType(statusCode: 200, type: typeof(ProposalEditLockDto))]
    [ProducesResponseType(statusCode: 400, type: typeof(ProblemDetails))]
    [ProducesResponseType(statusCode: 404, type: typeof(ProblemDetails))]
    [ProducesResponseType(statusCode: 409, type: typeof(ProblemDetails))]
    public async Task<ActionResult<ProposalEditLockDto>> AcquireLock([FromRoute] Guid id, [FromBody] AcquireProposalLockRequest? req)
    {
        var proposal = await _context.Proposals.AsNoTracking().FirstOrDefaultAsync(p => p.Id == id);
        if (proposal == null)
        {
            return NotFound(new { message = "Proposta não encontrada" });
        }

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
    [ProducesResponseType(statusCode: 404, type: typeof(ProblemDetails))]
    public async Task<IActionResult> ReleaseLock([FromRoute] Guid id)
    {
        var proposal = await _context.Proposals.AsNoTracking().FirstOrDefaultAsync(p => p.Id == id);
        if (proposal == null)
        {
            return NotFound(new { message = "Proposta não encontrada" });
        }

        if (User.GetUserId() is { } userId)
        {
            await _locks.ReleaseAsync(proposal, userId);
        }

        return NoContent();
    }

    [HttpPost("{id}/share-link")]
    [Authorize(Roles = "Comercial,Admin")]
    [ProducesResponseType(statusCode: 200, type: typeof(ProposalShareLinkDto))]
    [ProducesResponseType(statusCode: 400, type: typeof(ProblemDetails))]
    [ProducesResponseType(statusCode: 404, type: typeof(ProblemDetails))]
    public async Task<ActionResult<ProposalShareLinkDto>> CreateShareLink([FromRoute] Guid id, [FromServices] ProposalShareLinks links)
    {
        var proposal = await _context.Proposals.AsNoTracking().FirstOrDefaultAsync(p => p.Id == id);
        if (proposal == null)
        {
            return NotFound(new { message = "Proposta não encontrada" });
        }

        if (!proposal.IsCurrentRevision)
        {
            return BadRequest(new { message = "Gere o link a partir da revisão atual da proposta." });
        }

        var (token, expiresAt) = links.Create(proposal.Id);
        return Ok(new ProposalShareLinkDto { Token = token, ExpiresAt = expiresAt });
    }

    [HttpPost("{id}/approve")]
    [Authorize(Roles = "Comercial,Admin")]
    [ProducesResponseType(statusCode: 200, type: typeof(ProposalDto))]
    [ProducesResponseType(statusCode: 404, type: typeof(ProblemDetails))]
    public Task<ActionResult<ProposalDto>> Approve([FromRoute] Guid id, [FromBody] ApproveProposalRequest? req) =>
        ChangeStatusAsync(id, req, ProposalStatus.Aprovada);

    [HttpPost("{id}/reject")]
    [Authorize(Roles = "Comercial,Admin")]
    [ProducesResponseType(statusCode: 200, type: typeof(ProposalDto))]
    [ProducesResponseType(statusCode: 404, type: typeof(ProblemDetails))]
    public Task<ActionResult<ProposalDto>> Reject([FromRoute] Guid id, [FromBody] ApproveProposalRequest? req) =>
        ChangeStatusAsync(id, req, ProposalStatus.Reprovada);

    [HttpPut("{id}/stage")]
    [Authorize(Roles = "Comercial,Admin,Engenheiro")]
    [ProducesResponseType(statusCode: 200, type: typeof(ProposalDto))]
    [ProducesResponseType(statusCode: 400, type: typeof(ProblemDetails))]
    [ProducesResponseType(statusCode: 404, type: typeof(ProblemDetails))]
    public async Task<ActionResult<ProposalDto>> UpdateStage([FromRoute] Guid id, [FromBody] UpdateProposalStageRequest req)
    {
        var proposal = await _context.Proposals.FirstOrDefaultAsync(x => x.Id == id);
        if (proposal == null)
        {
            return NotFound(new { message = "Proposta não encontrada" });
        }

        await _locks.EnsureNotLockedByOtherAsync(proposal.Code, User.GetUserId());
        proposal.UpdateStage(req.Stage, User.GetUserId(), User.GetUserName());

        await _context.SaveChangesAsync();
        await _notifier.NotifyAsync(proposal, ProposalChangeAction.Stage);
        return Ok(await LoadDtoAsync(proposal.Id));
    }

    [HttpDelete("{id}")]
    [Authorize(Roles = "Comercial,Admin")]
    [ProducesResponseType(statusCode: 204)]
    [ProducesResponseType(statusCode: 404, type: typeof(ProblemDetails))]
    public async Task<IActionResult> Delete([FromRoute] Guid id)
    {
        var proposal = await _context.Proposals.FirstOrDefaultAsync(p => p.Id == id);
        if (proposal == null)
        {
            return NotFound(new { message = "Proposta não encontrada" });
        }

        await _locks.EnsureNotLockedByOtherAsync(proposal.Code, User.GetUserId());

        var revisions = await _context.Proposals
            .Include(p => p.Items).ThenInclude(i => i.Services)
            .Include(p => p.ProposalServices)
            .Include(p => p.Events)
            .AsSplitQuery()
            .Where(p => p.Code == proposal.Code)
            .ToListAsync();

        _context.Proposals.RemoveRange(revisions);
        await _context.SaveChangesAsync();
        await _locks.RemoveAsync(proposal.Code);
        await _notifier.NotifyAsync(proposal, ProposalChangeAction.Deleted);
        return NoContent();
    }

    private async Task<ActionResult<ProposalDto>> ChangeStatusAsync(Guid id, ApproveProposalRequest? req, ProposalStatus status)
    {
        var proposal = await _context.Proposals.FirstOrDefaultAsync(x => x.Id == id);
        if (proposal == null)
        {
            return NotFound(new { message = "Proposta não encontrada" });
        }

        if (req != null && req.ClientId != Guid.Empty && req.ClientId != proposal.CompanyId)
        {
            return BadRequest(new { message = "A proposta não pertence a este cliente." });
        }

        await _locks.EnsureNotLockedByOtherAsync(proposal.Code, User.GetUserId());
        proposal.UpdateStatus(status, User.GetUserId(), User.GetUserName());

        await _context.SaveChangesAsync();
        await _notifier.NotifyAsync(proposal, ProposalChangeAction.Status);
        return Ok(await LoadDtoAsync(proposal.Id));
    }

    private IQueryable<ProposalModel> Sort(IQueryable<ProposalModel> query, string? sort)
    {
        var canSeePrices = PriceRedaction.CanSeePrices(User);
        return (sort ?? "-createdAt") switch
        {
            "createdAt" => query.OrderBy(p => p.CreatedAt),
            "client" => query.OrderBy(p => p.ClientName).ThenByDescending(p => p.CreatedAt),
            "-client" => query.OrderByDescending(p => p.ClientName).ThenByDescending(p => p.CreatedAt),
            "value" when canSeePrices => query.OrderBy(p => p.TotalPrice),
            "-value" when canSeePrices => query.OrderByDescending(p => p.TotalPrice),
            "status" => query.OrderBy(p => p.Status).ThenByDescending(p => p.CreatedAt),
            "code" => query.OrderBy(p => p.Code).ThenBy(p => p.Revision),
            "-code" => query.OrderByDescending(p => p.Code).ThenByDescending(p => p.Revision),
            "delivery" => query.OrderBy(p => p.ExpectedDeliveryAt == null).ThenBy(p => p.ExpectedDeliveryAt),
            "-delivery" => query.OrderBy(p => p.ExpectedDeliveryAt == null).ThenByDescending(p => p.ExpectedDeliveryAt),
            "quantity" => query.OrderBy(p => p.TotalEquipmentQuantity),
            "-quantity" => query.OrderByDescending(p => p.TotalEquipmentQuantity),
            _ => query.OrderByDescending(p => p.CreatedAt)
        };
    }

    private ProposalListItemDto ToListItem(ProposalRow r)
    {
        var today = BrazilTime.Today;
        var created = BrazilTime.ToLocal(r.CreatedAt).Date;
        var closedAt = r.DecidedAt;
        return new ProposalListItemDto
        {
            Id = r.Id,
            Code = r.Code,
            Revision = r.Revision,
            DisplayCode = r.DisplayCode,
            IsCurrentRevision = r.IsCurrentRevision,
            ClientId = r.ClientId,
            ClientName = r.ClientName,
            ClientTradeName = r.ClientTradeName,
            ClientCnpj = r.ClientCnpj,
            ClientCity = r.ClientCity,
            ClientState = r.ClientState,
            ContactName = r.ContactName,
            UserId = r.UserId,
            UserName = r.UserName,
            Status = r.Status,
            Stage = r.Stage,
            CreatedAt = r.CreatedAt,
            UpdatedAt = r.UpdatedAt,
            ApprovedAt = r.ApprovedAt,
            DecidedAt = r.DecidedAt,
            ItemsCount = r.ItemsCount,
            TotalEquipmentQuantity = r.TotalEquipmentQuantity,
            TotalSampleQuantity = r.TotalSampleQuantity,
            EngineerHours = r.EngineerHours,
            TechnicianHours = r.TechnicianHours,
            MaxDeadlineDays = r.MaxDeadlineDays,
            ExpectedDeliveryAt = r.ExpectedDeliveryAt,
            AgeDays = Math.Max(0, ((closedAt.HasValue ? BrazilTime.ToLocal(closedAt.Value).Date : today) - created).Days),
            TotalPrice = PriceRedaction.Redact(r.TotalPrice, User)
        };
    }

    private async Task<ActionResult<ProposalDto>> SaveNewProposalAsync(
        ProposalChangeAction action,
        Func<Task<ProposalModel>> build)
    {
        var strategy = _context.Database.CreateExecutionStrategy();
        var proposal = await strategy.ExecuteAsync(async () =>
        {
            await using var transaction = await _context.Database.BeginTransactionAsync();
            var created = await build();
            _context.Proposals.Add(created);
            await _context.SaveChangesAsync();
            await transaction.CommitAsync();
            return created;
        });

        await _notifier.NotifyAsync(proposal, action);
        return CreatedAtAction(nameof(GetById), new { id = proposal.Id }, await LoadDtoAsync(proposal.Id));
    }

    private static IQueryable<ProposalModel> WithDetails(IQueryable<ProposalModel> query) =>
        query
            .Include(p => p.User)
            .Include(p => p.Items).ThenInclude(i => i.Services)
            .Include(p => p.Events)
            .AsSplitQuery();

    private async Task<ProposalDto> LoadDtoAsync(Guid id)
    {
        var proposal = await WithDetails(_context.Proposals).AsNoTracking().FirstAsync(p => p.Id == id);
        return await WithLockAsync(ToDto(proposal), proposal);
    }

    private async Task<ProposalDto> WithLockAsync(ProposalDto dto, ProposalModel proposal)
    {
        if (proposal.IsCurrentRevision && await _locks.GetActiveAsync(proposal.Code) is { } editLock)
        {
            dto.EditLock = _locks.ToDto(editLock, User.GetUserId());
        }

        return dto;
    }

    private async Task<CompanyModel> LoadCompanyAsync(Guid clientId)
    {
        return await _context.Companies
            .Include(c => c.Contacts)
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == clientId)
            ?? throw new ArgumentException("Cliente não encontrado");
    }

    private static ContactModel? ResolveContact(CompanyModel company, Guid? contactId)
    {
        if (!contactId.HasValue || contactId.Value == Guid.Empty)
        {
            return company.PrimaryContact;
        }

        return company.Contacts.FirstOrDefault(c => c.Id == contactId.Value)
            ?? throw new ArgumentException("Contato não pertence ao cliente selecionado.");
    }

    private sealed record Catalog(
        Dictionary<Guid, EquipmentModel> Equipments,
        Dictionary<Guid, ServiceModel> Services);

    private async Task<Catalog> LoadCatalogAsync(List<ProposalItemRequest>? items)
    {
        if (items == null || items.Count == 0)
        {
            throw new ArgumentException("Adicione pelo menos um equipamento à proposta.");
        }

        var equipmentIds = items.Select(i => i.EquipmentId).Distinct().ToList();
        var serviceIds = items.SelectMany(i => i.ServiceIds ?? []).Distinct().ToList();

        var equipments = await _context.Equipments
            .Include(e => e.Manufacturer)
            .Include(e => e.CriticalAnalysis)
            .Include(e => e.Technologies)
            .AsSplitQuery()
            .AsNoTracking()
            .Where(e => equipmentIds.Contains(e.Id))
            .ToDictionaryAsync(e => e.Id);

        var missingEquipment = equipmentIds.FirstOrDefault(id => !equipments.ContainsKey(id));
        if (missingEquipment != Guid.Empty)
        {
            throw new ArgumentException("Um ou mais equipamentos não foram encontrados.");
        }

        var inactive = equipments.Values.FirstOrDefault(e => !e.IsActive);
        if (inactive != null)
        {
            throw new ArgumentException($"O equipamento {inactive.Name} está inativo.");
        }

        var services = await _context.Services
            .Include(s => s.RoleHours)
            .AsNoTracking()
            .Where(s => serviceIds.Contains(s.Id))
            .ToDictionaryAsync(s => s.Id);

        if (services.Count != serviceIds.Count)
        {
            throw new ArgumentException("Um ou mais serviços não foram encontrados.");
        }

        return new Catalog(equipments, services);
    }

    private static void AddItems(ProposalModel proposal, List<ProposalItemRequest> items, Catalog catalog)
    {
        var order = 0;
        foreach (var request in items)
        {
            var equipment = catalog.Equipments[request.EquipmentId];
            var technology = equipment.Technologies.FirstOrDefault(t => t.Id == request.TechnologyId)
                ?? throw new ArgumentException($"Selecione uma tecnologia válida para o equipamento {equipment.Name}.");

            var serviceIds = (request.ServiceIds ?? []).Distinct().ToList();
            var services = serviceIds.Select(id => catalog.Services[id]).ToList();

            proposal.AddItem(ProposalItemModel.FromCatalog(
                proposal.Id,
                order++,
                equipment,
                technology,
                request.EquipmentQuantity,
                request.SampleQuantity,
                services));
        }
    }

    // Só um Admin pode emitir em nome de outro responsável.
    private Guid ResolveUserId(Guid? requestedUserId)
    {
        if (User.IsInRole("Admin") && requestedUserId.HasValue && requestedUserId.Value != Guid.Empty)
        {
            return requestedUserId.Value;
        }

        return User.GetUserId() ?? Guid.Empty;
    }

    private ProposalDto ToDto(ProposalModel proposal)
    {
        decimal? Money(decimal value) => PriceRedaction.Redact(value, User);
        var canSeePrices = PriceRedaction.CanSeePrices(User);

        return new ProposalDto
        {
            Id = proposal.Id,
            Code = proposal.Code,
            Revision = proposal.Revision,
            DisplayCode = proposal.DisplayCode,
            IsCurrentRevision = proposal.IsCurrentRevision,
            PreviousRevisionId = proposal.PreviousRevisionId,
            SupersededByProposalId = proposal.SupersededByProposalId,
            SupersededAt = proposal.SupersededAt,
            RevisionReason = proposal.RevisionReason,
            ClientId = proposal.CompanyId,
            UserId = proposal.UserId,
            UserName = proposal.User?.Name ?? string.Empty,
            Status = proposal.Status,
            Stage = proposal.Stage,
            CreatedAt = proposal.CreatedAt,
            UpdatedAt = proposal.UpdatedAt,
            ApprovedAt = proposal.ApprovedAt,
            DecidedAt = proposal.DecidedAt,
            MaxDeadlineDays = proposal.MaxDeadlineDays,
            ExpectedDeliveryAt = proposal.ExpectedDeliveryAt,
            Notes = proposal.Notes,
            Client = new ProposalClientSnapshotDto
            {
                Name = proposal.ClientName,
                TradeName = proposal.ClientTradeName,
                Cnpj = proposal.ClientCnpj,
                StateRegistration = proposal.ClientStateRegistration,
                MunicipalRegistration = proposal.ClientMunicipalRegistration,
                Email = proposal.ClientEmail,
                Phone = proposal.ClientPhone,
                FullAddress = proposal.ClientFullAddress,
                City = proposal.ClientCity,
                State = proposal.ClientState,
                ClientVersion = proposal.ClientVersion,
                Contact = string.IsNullOrWhiteSpace(proposal.ContactName)
                    ? null
                    : new ProposalContactSnapshotDto
                    {
                        Id = proposal.ContactId,
                        Name = proposal.ContactName,
                        Email = proposal.ContactEmail,
                        Phone = proposal.ContactPhone,
                        Role = proposal.ContactRole
                    }
            },
            TotalPrice = Money(proposal.TotalPrice),
            TotalEquipmentQuantity = proposal.TotalEquipmentQuantity,
            TotalSampleQuantity = proposal.TotalSampleQuantity,
            Items = proposal.Items
                .OrderBy(i => i.Order)
                .Select(item => new ProposalItemDto
                {
                    Id = item.Id,
                    Order = item.Order,
                    EquipmentId = item.EquipmentId,
                    EquipmentVersion = item.EquipmentVersion,
                    EquipmentName = item.EquipmentName,
                    EquipmentModel = item.EquipmentModelName,
                    ManufacturerName = item.ManufacturerName,
                    Requirement = item.Requirement,
                    Scope = item.Scope,
                    TechnologyId = item.TechnologyId,
                    TechnologyName = item.TechnologyName,
                    TechnologyDescription = item.TechnologyDescription,
                    CriticalAnalysisId = item.CriticalAnalysisId,
                    CriticalAnalysisVersion = item.CriticalAnalysisVersion,
                    CriticalAnalysisTitle = item.CriticalAnalysisTitle,
                    CriticalAnalysisContent = item.CriticalAnalysisContent,
                    EngineerHours = item.EngineerHours,
                    TechnicianHours = item.TechnicianHours,
                    EquipmentQuantity = item.EquipmentQuantity,
                    SampleQuantity = item.SampleQuantity,
                    Subtotal = Money(item.Subtotal),
                    Services = item.Services
                        .OrderBy(s => s.Description)
                        .Select(s => new ProposalItemServiceDto
                        {
                            Id = s.Id,
                            ServiceId = s.ServiceId,
                            ServiceVersion = s.ServiceVersion,
                            Description = s.Description,
                            Type = s.Type,
                            DeadlineDays = s.DeadlineDays,
                            UnitPrice = Money(s.PriceAtTime),
                            LineTotal = Money(s.LineTotal),
                            BasePriceAtTime = Money(s.BasePriceAtTime),
                            FinancialPriceAtTime = Money(s.FinancialPriceAtTime),
                            CommercialPriceAtTime = Money(s.CommercialPriceAtTime),
                            CommercialWeightAtTime = canSeePrices ? s.CommercialWeightAtTime : null,
                            RoleHours = s.GetRoleHours()
                                .Select(r => new ProposalRoleHourDto
                                {
                                    Role = r.Role,
                                    Hours = r.Hours,
                                    HourlyRate = Money(r.HourlyRate),
                                    BasePrice = Money(r.BasePrice)
                                })
                                .ToList()
                        })
                        .ToList()
                })
                .ToList(),
            Events = proposal.Events
                .OrderBy(e => e.CreatedAt)
                .Select(e => new ProposalEventDto
                {
                    Id = e.Id,
                    Type = e.Type.ToString(),
                    FromValue = e.FromValue,
                    ToValue = e.ToValue,
                    UserName = e.UserName,
                    CreatedAt = e.CreatedAt
                })
                .ToList()
        };
    }
}
