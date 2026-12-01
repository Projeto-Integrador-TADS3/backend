namespace Controllers;

using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Data;
using DTOs;
using Models;
using Microsoft.EntityFrameworkCore;
using Models.Enums;
using Utils;

[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
public class ClientsController : ControllerBase
{
    private readonly AppDbContext _context;

    public ClientsController(AppDbContext context)
    {
        _context = context;
    }

    [HttpGet]
    [ProducesResponseType(statusCode: 200, type: typeof(IEnumerable<ClientDto>))]
    public async Task<ActionResult<IEnumerable<ClientDto>>> GetAll()
    {
        var items = await _context.Companies
            .Include(c => c.Contacts)
            .AsNoTracking()
            .OrderBy(c => c.Name)
            .ToListAsync();

        return Ok(items.Select(ToDto));
    }

    [HttpGet("{id}")]
    [ProducesResponseType(statusCode: 200, type: typeof(ClientDto))]
    [ProducesResponseType(statusCode: 404, type: typeof(ApiErrorDto))]
    public async Task<ActionResult<ClientDto>> GetById([FromRoute] Guid id)
    {
        var company = await _context.Companies
            .Include(c => c.Contacts)
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == id);

        return company == null
            ? NotFound(new { message = "Cliente não encontrado" })
            : Ok(ToDto(company));
    }

    [HttpGet("{id}/overview")]
    [Authorize]
    [ProducesResponseType(statusCode: 200, type: typeof(ClientOverviewDto))]
    [ProducesResponseType(statusCode: 404, type: typeof(ApiErrorDto))]
    public async Task<ActionResult<ClientOverviewDto>> GetOverview([FromRoute] Guid id)
    {
        var company = await _context.Companies
            .Include(c => c.Contacts)
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == id);
        if (company == null)
        {
            return NotFound(new { message = "Cliente não encontrado" });
        }

        var proposals = await _context.Proposals
            .Where(p => p.CompanyId == id && p.SupersededByProposalId == null)
            .OrderByDescending(p => p.CreatedAt)
            .Select(p => new
            {
                p.Id,
                p.Code,
                p.Revision,
                p.Status,
                p.Stage,
                p.CreatedAt,
                p.UpdatedAt,
                p.ApprovedAt,
                ItemsCount = p.Items.Count,
                p.TotalEquipmentQuantity,
                p.TotalSampleQuantity,
                p.TotalPrice,
                p.FinalPrice
            })
            .ToListAsync();

        var approved = proposals.Where(p => p.Status == ProposalStatus.Aprovada).ToList();
        return Ok(new ClientOverviewDto
        {
            Client = ToDto(company),
            Stats = new ClientOverviewStatsDto
            {
                TotalProposals = proposals.Count,
                Issued = proposals.Count(p => p.Status == ProposalStatus.Emitida),
                Approved = approved.Count,
                Rejected = proposals.Count(p => p.Status == ProposalStatus.Reprovada),
                InAnalysis = proposals.Count(p => p.Stage == ProposalStage.EmAnalise),
                AwaitingClient = proposals.Count(p => p.Stage == ProposalStage.AguardandoCliente),
                InExecution = proposals.Count(p => p.Stage == ProposalStage.EmExecucao),
                Completed = proposals.Count(p => p.Stage == ProposalStage.Concluida),
                ApprovedValue = PriceRedaction.Redact(approved.Sum(p => p.FinalPrice), User),
                LastProposalAt = proposals.Count == 0 ? null : proposals.Max(p => p.CreatedAt)
            },
            Proposals = proposals.Select(p => new ClientProposalSummaryDto
            {
                Id = p.Id,
                Code = p.Code,
                Revision = p.Revision,
                DisplayCode = ProposalModel.FormatDisplayCode(p.Code, p.Revision),
                Status = p.Status,
                Stage = p.Stage,
                CreatedAt = p.CreatedAt,
                UpdatedAt = p.UpdatedAt,
                ApprovedAt = p.ApprovedAt,
                ItemsCount = p.ItemsCount,
                TotalEquipmentQuantity = p.TotalEquipmentQuantity,
                TotalSampleQuantity = p.TotalSampleQuantity,
                TotalPrice = PriceRedaction.Redact(p.TotalPrice, User),
                FinalPrice = PriceRedaction.Redact(p.FinalPrice, User)
            }).ToList()
        });
    }

    [HttpPost]
    [Authorize(Roles = "Comercial,Admin")]
    [ProducesResponseType(statusCode: 201, type: typeof(ClientDto))]
    [ProducesResponseType(statusCode: 400, type: typeof(ApiErrorDto))]
    public async Task<ActionResult<ClientDto>> Create([FromBody] CreateClientRequest req)
    {
        try
        {
            var cnpj = CnpjRules.Normalize(req.Cnpj);
            if (await CnpjInUseAsync(cnpj, null))
            {
                return BadRequest(new { message = "Já existe uma empresa com este CNPJ" });
            }

            var company = new CompanyModel(req.ToDetails() with { Cnpj = cnpj });
            var contacts = req.Contacts ?? LegacyContact(req);
            if (contacts.Count == 0)
            {
                return BadRequest(new { message = "Cadastre pelo menos um contato para a empresa" });
            }

            foreach (var contact in contacts)
            {
                company.AddContact(contact.Name, contact.Email, contact.Phone, contact.Role);
            }

            _context.Companies.Add(company);
            await _context.SaveChangesAsync();

            return CreatedAtAction(nameof(GetById), new { id = company.Id }, ToDto(company));
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPut("{id}")]
    [Authorize(Roles = "Comercial,Admin")]
    [ProducesResponseType(statusCode: 200, type: typeof(ClientDto))]
    [ProducesResponseType(statusCode: 400, type: typeof(ApiErrorDto))]
    [ProducesResponseType(statusCode: 404, type: typeof(ApiErrorDto))]
    public async Task<ActionResult<ClientDto>> Update([FromRoute] Guid id, [FromBody] UpdateClientRequest req)
    {
        var company = await _context.Companies
            .Include(c => c.Contacts)
            .FirstOrDefaultAsync(c => c.Id == id);
        if (company == null)
        {
            return NotFound(new { message = "Cliente não encontrado" });
        }

        try
        {
            var cnpj = CnpjRules.Normalize(req.Cnpj);
            if (await CnpjInUseAsync(cnpj, id))
            {
                return BadRequest(new { message = "Já existe outra empresa com este CNPJ" });
            }

            company.UpdateDetails(req.ToDetails() with { Cnpj = cnpj });
            if (req.Contacts != null)
            {
                SyncContacts(company, req.Contacts, _context);
            }
            else if (!string.IsNullOrWhiteSpace(req.Email) || !string.IsNullOrWhiteSpace(req.Phone))
            {
                SyncLegacyContact(company, req.Name, req.Email ?? string.Empty, req.Phone ?? string.Empty);
            }

            await _context.SaveChangesAsync();
            return Ok(ToDto(company));
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    /// <summary>
    /// Procura o CNPJ formatado e só com dígitos, que é como cadastros antigos podem estar gravados.
    /// </summary>
    private Task<bool> CnpjInUseAsync(string formattedCnpj, Guid? exceptId)
    {
        var digits = CnpjRules.Digits(formattedCnpj);
        return _context.Companies.AnyAsync(x =>
            (x.Cnpj == formattedCnpj || x.Cnpj == digits) && (exceptId == null || x.Id != exceptId));
    }

    [HttpDelete("{id}")]
    [Authorize(Roles = "Comercial,Admin")]
    [ProducesResponseType(statusCode: 204)]
    [ProducesResponseType(statusCode: 404, type: typeof(ApiErrorDto))]
    [ProducesResponseType(statusCode: 400, type: typeof(ApiErrorDto))]
    public async Task<IActionResult> Delete([FromRoute] Guid id)
    {
        var company = await _context.Companies
            .Include(c => c.Proposals)
            .FirstOrDefaultAsync(c => c.Id == id);
        if (company == null)
        {
            return NotFound(new { message = "Cliente não encontrado" });
        }

        if (company.Proposals.Any())
        {
            return BadRequest(new { message = "Não é possível excluir cliente com propostas existentes" });
        }

        _context.Companies.Remove(company);
        await _context.SaveChangesAsync();
        return NoContent();
    }

    internal static void SyncContacts(CompanyModel company, IEnumerable<ContactRequest> requests, AppDbContext? context = null)
    {
        var items = requests.ToList();
        var requestedIds = items.Where(x => x.Id.HasValue).Select(x => x.Id!.Value).ToHashSet();
        if (items.Count == 0)
        {
            throw new ArgumentException("A empresa deve ter pelo menos um contato.");
        }

        var existingIds = company.Contacts.Select(x => x.Id).ToHashSet();
        if (requestedIds.Any(id => !existingIds.Contains(id)))
        {
            throw new ArgumentException("Um ou mais contatos não pertencem a este cliente.");
        }

        var toRemove = company.Contacts.Where(x => !requestedIds.Contains(x.Id)).ToList();
        foreach (var contact in toRemove)
        {
            context?.Contacts.Remove(contact);
            company.Contacts.Remove(contact);
        }

        foreach (var request in items)
        {
            var contact = request.Id.HasValue
                ? company.Contacts.FirstOrDefault(x => x.Id == request.Id.Value)
                : null;

            if (contact == null)
            {
                company.AddContact(request.Name, request.Email, request.Phone, request.Role);
            }
            else
            {
                contact.UpdateDetails(request.Name, request.Email, request.Phone, request.Role);
            }
        }

        company.Touch();
    }

    private static List<ContactRequest> LegacyContact(CreateClientRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Email) || string.IsNullOrWhiteSpace(request.Phone))
        {
            return [];
        }

        return [new ContactRequest
        {
            Name = request.Name,
            Email = request.Email,
            Phone = request.Phone,
            Role = "Principal"
        }];
    }

    private static void SyncLegacyContact(CompanyModel company, string name, string email, string phone)
    {
        var contact = company.Contacts.OrderBy(x => x.CreatedAt).FirstOrDefault();
        if (contact == null)
        {
            company.AddContact(name, email, phone, "Principal");
        }
        else
        {
            contact.UpdateDetails(name, email, phone, contact.Role);
        }
    }

    internal static ClientDto ToDto(CompanyModel company)
    {
        var contacts = company.Contacts
            .OrderBy(x => x.CreatedAt)
            .Select(ToDto)
            .ToList();

        return new ClientDto
        {
            Id = company.Id,
            Name = company.Name,
            TradeName = company.TradeName,
            Cnpj = company.Cnpj,
            StateRegistration = company.StateRegistration,
            MunicipalRegistration = company.MunicipalRegistration,
            Email = company.EffectiveEmail,
            Phone = company.EffectivePhone,
            Website = company.Website,
            Segment = company.Segment,
            ZipCode = company.ZipCode,
            Street = company.Street,
            Number = company.Number,
            Complement = company.Complement,
            District = company.District,
            City = company.City,
            State = company.State,
            Address = company.Address,
            FullAddress = company.FullAddress,
            Notes = company.Notes,
            DefaultPaymentTerms = company.DefaultPaymentTerms,
            Contacts = contacts,
            Version = company.Version,
            CreatedAt = company.CreatedAt,
            UpdatedAt = company.UpdatedAt
        };
    }

    internal static ContactDto ToDto(ContactModel contact)
    {
        return new ContactDto
        {
            Id = contact.Id,
            CompanyId = contact.CompanyId,
            Name = contact.Name,
            Email = contact.Email,
            Phone = contact.Phone,
            Role = contact.Role
        };
    }
}
