namespace Services;

using System.Security.Claims;
using Data;
using DTOs;
using Microsoft.EntityFrameworkCore;
using Models;
using Models.Enums;
using Utils;

public class ProposalService
{
    private readonly AppDbContext _context;
    private readonly ProposalCodeGenerator _codeGenerator;
    private readonly ProposalNotifier _notifier;
    private readonly ProposalEditLocks _locks;

    public ProposalService(AppDbContext context, ProposalCodeGenerator codeGenerator, ProposalNotifier notifier, ProposalEditLocks locks)
    {
        _context = context;
        _codeGenerator = codeGenerator;
        _notifier = notifier;
        _locks = locks;
    }

    public async Task<ProposalModel> CreateAsync(CreateProposalRequest req, ClaimsPrincipal user)
    {
        if (req.ClientId is not { } clientId || clientId == Guid.Empty)
        {
            throw new DomainException("Cliente é obrigatório");
        }

        var userId = ResolveUserId(req.UserId, user);
        var company = await LoadCompanyAsync(clientId);
        var contact = ResolveContact(company, req.ContactId);
        var catalog = await LoadCatalogAsync(req.Items);

        return await SaveNewAsync(ProposalChangeAction.Created, async () =>
        {
            var code = await _codeGenerator.GenerateAsync(DateTime.UtcNow.Year);
            var created = new ProposalModel(
                company.Id,
                userId,
                code,
                ProposalClientSnapshot.FromCompany(company, contact),
                req.Notes);

            AddItems(created, req.Items!, catalog);
            created.AddEvent(ProposalEventType.Created, null, created.DisplayCode, user.GetUserId(), user.GetUserName());
            return created;
        });
    }

    public async Task<ProposalModel> ReviseAsync(Guid id, CreateProposalRequest req, ClaimsPrincipal user)
    {
        var current = await FindAsync(id);
        if (!current.IsCurrentRevision)
        {
            throw new DomainException("Apenas a revisão atual pode ser revisada.");
        }

        if (current.Status == ProposalStatus.Aprovada)
        {
            throw new DomainException("Proposta aprovada não pode ser revisada.");
        }

        var userId = ResolveUserId(req.UserId, user);
        await _locks.EnsureHeldByAsync(current.Code, user.GetUserId());

        var company = await LoadCompanyAsync(req.ClientId is { } cid && cid != Guid.Empty ? cid : current.CompanyId);
        var contact = ResolveContact(company, req.ContactId ?? current.ContactId);
        var catalog = await LoadCatalogAsync(req.Items);

        // Revisões simultâneas colidem no índice único (Code, Revision) e viram 409.
        var revision = await SaveNewAsync(ProposalChangeAction.Revised, async () =>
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

            AddItems(created, req.Items!, catalog);
            created.AddEvent(
                ProposalEventType.Revised,
                ProposalModel.FormatRevision(current.Revision),
                ProposalModel.FormatRevision(created.Revision),
                user.GetUserId(),
                user.GetUserName());

            current.MarkSuperseded(created.Id);
            await _locks.RemoveAsync(current.Code);
            return created;
        });

        await _notifier.NotifyLockAsync(current.Code, current.Id, null);
        return revision;
    }

    public async Task<ProposalModel> ChangeStatusAsync(Guid id, Guid? clientId, ProposalStatus status, ClaimsPrincipal user)
    {
        var proposal = await FindAsync(id);
        if (clientId is { } expected && expected != Guid.Empty && expected != proposal.CompanyId)
        {
            throw new DomainException("A proposta não pertence a este cliente.");
        }

        await _locks.EnsureNotLockedByOtherAsync(proposal.Code, user.GetUserId());
        proposal.UpdateStatus(status, user.GetUserId(), user.GetUserName());

        await _context.SaveChangesAsync();
        await _notifier.NotifyAsync(proposal, ProposalChangeAction.Status);
        return proposal;
    }

    public async Task<ProposalModel> ChangeStageAsync(Guid id, ProposalStage stage, ClaimsPrincipal user)
    {
        var proposal = await FindAsync(id);
        await _locks.EnsureNotLockedByOtherAsync(proposal.Code, user.GetUserId());
        proposal.UpdateStage(stage, user.GetUserId(), user.GetUserName());

        await _context.SaveChangesAsync();
        await _notifier.NotifyAsync(proposal, ProposalChangeAction.Stage);
        return proposal;
    }

    public async Task DeleteAsync(Guid id, ClaimsPrincipal user)
    {
        var proposal = await FindAsync(id);
        await _locks.EnsureNotLockedByOtherAsync(proposal.Code, user.GetUserId());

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
    }

    private async Task<ProposalModel> FindAsync(Guid id) =>
        await _context.Proposals.FirstOrDefaultAsync(p => p.Id == id)
        ?? throw new NotFoundException("Proposta não encontrada");

    private async Task<ProposalModel> SaveNewAsync(ProposalChangeAction action, Func<Task<ProposalModel>> build)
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
        return proposal;
    }

    // Só um Admin pode emitir em nome de outro responsável.
    private static Guid ResolveUserId(Guid? requestedUserId, ClaimsPrincipal user)
    {
        var userId = user.IsInRole("Admin") && requestedUserId is { } requested && requested != Guid.Empty
            ? requested
            : user.GetUserId() ?? Guid.Empty;

        return userId == Guid.Empty
            ? throw new DomainException("ID do usuário não informado ou inválido no token")
            : userId;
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
}
