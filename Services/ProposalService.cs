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
    private readonly ProposalDocumentService _documents;

    public ProposalService(
        AppDbContext context,
        ProposalCodeGenerator codeGenerator,
        ProposalNotifier notifier,
        ProposalEditLocks locks,
        ProposalDocumentService documents)
    {
        _documents = documents;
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
        var details = await ResolveDetailsAsync(req, company, null);
        var documentPlan = await PlanDocumentAsync(req, details, null, user);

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
            created.ApplyDetails(details);
            created.AddEvent(ProposalEventType.Created, null, created.DisplayCode, user.GetUserId(), user.GetUserName());
            ApplyDocumentPlan(created, documentPlan, user);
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
        var details = await ResolveDetailsAsync(req, company, current);
        var documentPlan = await PlanDocumentAsync(req, details, current, user);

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
                req.RevisionReason,
                current.OriginalIssuedAt);

            AddItems(created, req.Items!, catalog);
            created.ApplyDetails(details);
            created.InheritDocumentFrom(current);
            ApplyDocumentPlan(created, documentPlan, user);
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

    // Ajuste do documento enviado com a proposta: validado antes de gravar qualquer coisa (inválido = 400, nada é criado).
    private async Task<DocumentOverridePlan?> PlanDocumentAsync(CreateProposalRequest req, ProposalDetails details, ProposalModel? previous, ClaimsPrincipal user)
    {
        if (req.DocumentOverride == null)
        {
            return null;
        }

        return await _documents.PlanOverrideAsync(req.DocumentOverride, details.Language, previous, user.GetUserName());
    }

    // Sem plano: criação sem ajuste, revisão herdando. Com plano: substitui o herdado; só um ajuste real vira evento.
    private static void ApplyDocumentPlan(ProposalModel proposal, DocumentOverridePlan? plan, ClaimsPrincipal user)
    {
        if (plan == null)
        {
            return;
        }

        proposal.ApplyDocumentOverride(plan.Override, plan.SnapshotToFreeze);
        if (plan.Override != null)
        {
            proposal.AddEvent(ProposalEventType.DocumentEdited, null, "edited", user.GetUserId(), user.GetUserName());
        }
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

    // Campo ausente herda da revisão atual; sem revisão, usa o padrão da tela.
    private async Task<ProposalDetails> ResolveDetailsAsync(CreateProposalRequest req, CompanyModel company, ProposalModel? current)
    {
        var (laboratoryId, laboratoryName) = await ResolveLaboratoryAsync(req.LaboratoryId, current);
        var language = req.Language ?? current?.Language ?? ProposalLanguage.Portugues;
        var certificationBody = req.CertificationBodySpecified
            ? await ResolveCertificationBodyAsync(req.CertificationBody, current)
            : current?.CertificationBody;
        var paymentMethod = req.PaymentMethod
            ?? current?.PaymentMethod
            ?? (string.IsNullOrWhiteSpace(company.DefaultPaymentTerms) ? PaymentMethod.AVista : PaymentMethod.ConformeCadastro);

        return new ProposalDetails(
            laboratoryId,
            laboratoryName,
            req.RequestedAt ?? (current == null ? DateOnly.FromDateTime(BrazilTime.Today) : current.RequestedAt),
            language,
            req.ResultLanguage ?? ResolveInheritedResultLanguage(language, current),
            certificationBody,
            req.Deliverables ?? current?.Deliverables.ToList() ?? [],
            req.DiscountType ?? current?.DiscountType ?? DiscountType.Percentual,
            req.DiscountValue ?? current?.DiscountValue ?? 0m,
            paymentMethod,
            req.Installments ?? (paymentMethod == PaymentMethod.Parcelado ? current?.Installments : null),
            req.PaymentNotes ?? current?.PaymentNotes,
            company.DefaultPaymentTerms);
    }

    // Resultado "no mesmo idioma da proposta" acompanha a troca de idioma; um idioma escolhido à parte é mantido.
    private static ProposalLanguage ResolveInheritedResultLanguage(ProposalLanguage language, ProposalModel? current) =>
        current == null || current.ResultLanguage == current.Language ? language : current.ResultLanguage;

    private async Task<(Guid? Id, string Name)> ResolveLaboratoryAsync(Guid? requestedId, ProposalModel? current)
    {
        if (requestedId is { } id && id != Guid.Empty)
        {
            var laboratory = await _context.Laboratories.AsNoTracking().FirstOrDefaultAsync(l => l.Id == id)
                ?? throw new ArgumentException("Laboratório não encontrado.");
            if (!laboratory.IsActive && laboratory.Id != current?.LaboratoryId)
            {
                throw new ArgumentException($"O laboratório {laboratory.Name} está inativo.");
            }

            return (laboratory.Id, laboratory.Name);
        }

        if (current?.LaboratoryId is { } inherited)
        {
            return (inherited, current.LaboratoryName);
        }

        var active = await _context.Laboratories.AsNoTracking()
            .Where(l => l.IsActive)
            .OrderBy(l => l.Name)
            .Take(2)
            .ToListAsync();

        return active.Count switch
        {
            0 => (null, string.Empty),
            1 => (active[0].Id, active[0].Name),
            _ => throw new ArgumentException(current == null
                ? "Selecione o laboratório da proposta."
                : "Esta proposta ainda não tem laboratório. Selecione o laboratório para criar a revisão.")
        };
    }

    private async Task<ProposalCertificationBodySnapshot?> ResolveCertificationBodyAsync(
        ProposalCertificationBodyRequest? request,
        ProposalModel? current)
    {
        if (request == null || request.Id == Guid.Empty)
        {
            return null;
        }

        var body = await _context.CertificationBodies.AsNoTracking().FirstOrDefaultAsync(b => b.Id == request.Id)
            ?? throw new ArgumentException("Organismo certificador não encontrado.");
        var sameAsCurrent = current?.CertificationBodyId == body.Id;
        if (!body.IsActive && !sameAsCurrent)
        {
            throw new ArgumentException($"O organismo {body.Name} está inativo.");
        }

        return new ProposalCertificationBodySnapshot(
            body.Id,
            body.Name,
            body.Type,
            request.ContactName ?? (sameAsCurrent ? current!.CertificationBodyContactName : string.Empty),
            request.ContactEmail ?? (sameAsCurrent ? current!.CertificationBodyContactEmail : body.Email),
            request.ContactPhone ?? (sameAsCurrent ? current!.CertificationBodyContactPhone : body.Phone),
            request.Reference ?? (sameAsCurrent ? current!.CertificationBodyReference : string.Empty));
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
            .Include(s => s.Technology)
            .AsNoTracking()
            .Where(s => serviceIds.Contains(s.Id))
            .ToDictionaryAsync(s => s.Id);

        if (services.Count != serviceIds.Count)
        {
            throw new ArgumentException("Um ou mais serviços não foram encontrados.");
        }

        // Serviço Externo nasce sem preço (cadastrado pelo Engenheiro) até o Comercial precificar.
        var unpriced = services.Values
            .Where(s => s.Type == ServiceType.Externo && s.Price <= 0m)
            .Select(s => ServiceLabel.Describe(s, equipments.GetValueOrDefault(s.EquipmentId)))
            .ToList();
        if (unpriced.Count > 0)
        {
            throw new ArgumentException(
                $"O serviço Externo \"{string.Join("\", \"", unpriced)}\" ainda não tem preço. Peça ao Comercial para precificá-lo antes de incluir na proposta.");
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
