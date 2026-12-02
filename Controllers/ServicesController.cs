namespace Controllers;

using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Data;
using DTOs;
using Models;
using Models.Enums;
using Microsoft.EntityFrameworkCore;
using Utils;

[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
public class ServicesController : ControllerBase
{
    private readonly AppDbContext _context;
    private readonly Services.EquipmentCatalog _catalog;

    public ServicesController(AppDbContext context, Services.EquipmentCatalog? catalog = null)
    {
        _context = context;
        _catalog = catalog ?? new Services.EquipmentCatalog(context);
    }

    private IQueryable<ServiceModel> WithDetails(IQueryable<ServiceModel> query) =>
        query
            .Include(s => s.RoleHours)
            .Include(s => s.Technology)
            .Include(s => s.Equipment)
                .ThenInclude(e => e!.Technologies)
            .AsSplitQuery();

    [HttpGet]
    [ProducesResponseType(statusCode: 200, type: typeof(IEnumerable<ServiceDto>))]
    public async Task<ActionResult<IEnumerable<ServiceDto>>> GetAll([FromQuery] Guid? equipmentId, [FromQuery] Guid? technologyId)
    {
        var query = WithDetails(_context.Services).AsNoTracking();

        if (equipmentId.HasValue)
        {
            query = query.Where(s => s.EquipmentId == equipmentId.Value);
        }

        if (technologyId.HasValue)
        {
            query = query.Where(s => s.TechnologyId == technologyId.Value);
        }

        var items = await query.OrderByDescending(s => s.CreatedAt).ToListAsync();
        return Ok(items.Select(ToDto));
    }

    /// <summary>
    /// Pré-visualiza o selo Anatel para uma seleção de serviços antes de salvar a proposta.
    /// O selo vem do equipamento: havendo equipamento acreditado, a proposta recebe o selo.
    /// </summary>
    [HttpGet("natel-preview")]
    [ProducesResponseType(statusCode: 200, type: typeof(NatelSealDto))]
    [ProducesResponseType(statusCode: 400, type: typeof(ApiErrorDto))]
    public async Task<ActionResult<NatelSealDto>> NatelPreview([FromQuery] List<Guid> serviceIds)
    {
        var ids = (serviceIds ?? []).Distinct().ToList();
        var accreditations = await _context.Services
            .AsNoTracking()
            .Where(s => ids.Contains(s.Id))
            .Select(s => new { s.Id, Accredited = s.Equipment != null && s.Equipment.IsAccredited })
            .ToListAsync();

        if (accreditations.Count != ids.Count)
        {
            return BadRequest(new { message = "Um ou mais serviços não foram encontrados." });
        }

        var classifications = accreditations
            .Select(a => a.Accredited ? ServiceClassification.Acreditado : (ServiceClassification?)null);
        return Ok(Services.NatelMapper.ToDto(NatelSeal.Resolve(classifications)));
    }

    [HttpGet("{id}")]
    [ProducesResponseType(statusCode: 200, type: typeof(ServiceDto))]
    [ProducesResponseType(statusCode: 404, type: typeof(ApiErrorDto))]
    public async Task<ActionResult<ServiceDto>> GetById([FromRoute] Guid id)
    {
        var service = await WithDetails(_context.Services)
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.Id == id);

        return service == null
            ? NotFound(new { message = "Serviço não encontrado" })
            : Ok(ToDto(service));
    }

    [HttpPost]
    [Authorize]
    [ProducesResponseType(statusCode: 201, type: typeof(ServiceDto))]
    [ProducesResponseType(statusCode: 400, type: typeof(ApiErrorDto))]
    public async Task<ActionResult<ServiceDto>> Create([FromBody] CreateServiceRequest req)
    {
        var isAdmin = User.IsInRole("Admin");
        var isEngenheiro = User.IsInRole("Engenheiro");

        // O cadastro de serviço é do Engenheiro (e do Admin). O Comercial só visualiza e precifica.
        if (!isAdmin && !isEngenheiro)
        {
            return StatusCode(StatusCodes.Status403Forbidden, new
            {
                message = "O Comercial apenas visualiza serviços e altera a seção de preço."
            });
        }

        // Externo é cadastrado exclusivamente pelo Engenheiro.
        if (req.Type == ServiceType.Externo && !isEngenheiro)
        {
            return StatusCode(StatusCodes.Status403Forbidden, new
            {
                message = "Apenas o Engenheiro pode cadastrar serviço Externo."
            });
        }

        try
        {
            var (equipment, _) = await _catalog.ResolveForServiceAsync(req.EquipmentId, req.Equipment);
            var technology = await ResolveServiceTechnologyAsync(equipment, req.TechnologyId, req.TechnologyName);

            var exists = await _context.Services.AnyAsync(
                s => s.EquipmentId == equipment.Id && s.TechnologyId == technology.Id && s.Type == req.Type);
            if (exists)
            {
                return BadRequest(new { message = "Já existe um serviço deste tipo para esta tecnologia do equipamento." });
            }

            var canManagePricing = isAdmin;
            var legacyPrice = canManagePricing ? req.Price : 0m;
            var entity = new ServiceModel(
                equipment.Id,
                technology,
                legacyPrice,
                req.DeadlineDays,
                req.Type,
                req.EngineerHours,
                req.TechnicianHours);

            if (canManagePricing)
            {
                ApplyPricing(entity, req.FinancialPrice, req.CommercialPrice, req.CommercialWeight, legacyPrice);
                if (req.RoleHours != null)
                {
                    entity.ReplaceRoleHours(req.RoleHours.Select(x => (x.Role, x.Hours, x.HourlyRate)));
                }
            }

            _context.Services.Add(entity);
            await _context.SaveChangesAsync();

            return CreatedAtAction(nameof(GetById), new { id = entity.Id }, await LoadDtoAsync(entity.Id));
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPut("{id}")]
    [Authorize]
    [ProducesResponseType(statusCode: 200, type: typeof(ServiceDto))]
    [ProducesResponseType(statusCode: 400, type: typeof(ApiErrorDto))]
    [ProducesResponseType(statusCode: 404, type: typeof(ApiErrorDto))]
    public async Task<ActionResult<ServiceDto>> Update([FromRoute] Guid id, [FromBody] UpdateServiceRequest req)
    {
        var entity = await _context.Services
            .Include(s => s.RoleHours)
            .Include(s => s.Technology)
            .Include(s => s.Equipment)
            .FirstOrDefaultAsync(s => s.Id == id);
        if (entity == null)
        {
            return NotFound(new { message = "Serviço não encontrado" });
        }

        var isAdmin = User.IsInRole("Admin");
        var isComercial = User.IsInRole("Comercial");
        var isEngenheiro = User.IsInRole("Engenheiro");
        var canEditOperational = isAdmin || isEngenheiro;
        var canManagePricing = isAdmin || isComercial;

        if (!canEditOperational && !canManagePricing)
        {
            return Forbid();
        }

        if (canEditOperational && req.Type == ServiceType.Externo && entity.Type != ServiceType.Externo && !isEngenheiro)
        {
            return StatusCode(StatusCodes.Status403Forbidden, new
            {
                message = "Apenas o Engenheiro pode transformar um serviço em Externo."
            });
        }

        try
        {
            if (canEditOperational)
            {
                var (equipment, _) = await _catalog.ResolveForServiceAsync(entity.EquipmentId, req.Equipment);
                var technology = await ResolveServiceTechnologyAsync(
                    equipment,
                    req.TechnologyId ?? (string.IsNullOrWhiteSpace(req.TechnologyName) ? entity.TechnologyId : null),
                    req.TechnologyName);

                var duplicate = await _context.Services.AnyAsync(s =>
                    s.Id != entity.Id && s.EquipmentId == equipment.Id && s.TechnologyId == technology.Id && s.Type == req.Type);
                if (duplicate)
                {
                    return BadRequest(new { message = "Já existe um serviço deste tipo para esta tecnologia do equipamento." });
                }

                if (equipment.Id != entity.EquipmentId)
                {
                    entity.UpdateEquipment(equipment);
                }

                entity.UpdateOperationalDetails(technology, req.DeadlineDays, req.EngineerHours, req.TechnicianHours);
                entity.UpdateType(req.Type);
            }

            if (canManagePricing)
            {
                var hasPricing = req.Price.HasValue || req.FinancialPrice.HasValue
                    || req.CommercialPrice.HasValue || req.CommercialWeight.HasValue;
                if (hasPricing)
                {
                    var legacyPrice = req.Price ?? entity.Price;
                    entity.UpdateLegacyPrice(legacyPrice);
                    ApplyPricing(entity, req.FinancialPrice, req.CommercialPrice, req.CommercialWeight, legacyPrice);
                }

                if (req.RoleHours != null)
                {
                    entity.ReplaceRoleHours(req.RoleHours.Select(x => (x.Role, x.Hours, x.HourlyRate)));
                }
            }

            await _context.SaveChangesAsync();
            return Ok(await LoadDtoAsync(entity.Id));
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpDelete("{id}")]
    [Authorize(Roles = CatalogRoles.Editors)]
    [ProducesResponseType(statusCode: 204)]
    [ProducesResponseType(statusCode: 404, type: typeof(ApiErrorDto))]
    [ProducesResponseType(statusCode: 400, type: typeof(ApiErrorDto))]
    public async Task<IActionResult> Delete([FromRoute] Guid id)
    {
        var entity = await _context.Services
            .Include(s => s.ProposalServices)
            .FirstOrDefaultAsync(s => s.Id == id);

        if (entity == null)
        {
            return NotFound(new { message = "Serviço não encontrado" });
        }

        if (entity.ProposalServices.Any())
        {
            return BadRequest(new { message = "Não é possível excluir serviço utilizado em propostas" });
        }

        _context.Services.Remove(entity);
        await _context.SaveChangesAsync();
        return NoContent();
    }

    /// <summary>A tecnologia do serviço precisa ser uma das tecnologias do equipamento.</summary>
    private async Task<TechnologyModel> ResolveServiceTechnologyAsync(EquipmentModel equipment, Guid? technologyId, string? technologyName)
    {
        if ((technologyId is null || technologyId == Guid.Empty) && string.IsNullOrWhiteSpace(technologyName))
        {
            // Equipamento com uma tecnologia só: ela é a do serviço.
            if (equipment.Technologies.Count == 1 && equipment.Technologies.First().TechnologyId is { } onlyId)
            {
                technologyId = onlyId;
            }
            else
            {
                throw new ArgumentException("Selecione a tecnologia do serviço.");
            }
        }

        var technology = await _catalog.ResolveTechnologyAsync(technologyId, technologyName);
        if (!equipment.Technologies.Any(t => t.TechnologyId == technology.Id))
        {
            throw new ArgumentException(
                $"A tecnologia {technology.Name} não está cadastrada no equipamento {equipment.Name}. Adicione-a às tecnologias do equipamento.");
        }

        return technology;
    }

    private static void ApplyPricing(
        ServiceModel entity,
        decimal? financialPrice,
        decimal? commercialPrice,
        decimal? commercialWeight,
        decimal legacyPrice)
    {
        entity.UpdatePricing(
            financialPrice ?? legacyPrice,
            commercialPrice ?? legacyPrice,
            commercialWeight ?? 100m);
    }

    private async Task<ServiceDto> LoadDtoAsync(Guid id)
    {
        var service = await WithDetails(_context.Services).AsNoTracking().FirstAsync(s => s.Id == id);
        return ToDto(service);
    }

    private ServiceDto ToDto(ServiceModel service)
    {
        var equipment = service.Equipment;
        var technologyName = service.Technology?.Name
            ?? equipment?.Technologies.FirstOrDefault(t => t.TechnologyId == service.TechnologyId)?.Name
            ?? string.Empty;

        return new ServiceDto
        {
            Id = service.Id,
            EquipmentId = service.EquipmentId,
            EquipmentName = equipment?.Name ?? string.Empty,
            EquipmentType = equipment?.Type,
            IsAccredited = equipment?.IsAccredited ?? false,
            TechnologyId = service.TechnologyId,
            TechnologyName = technologyName,
            Label = ServiceLabel.Describe(service, equipment),
            Price = PriceRedaction.Redact(service.Price, User),
            BasePrice = PriceRedaction.Redact(service.BasePrice, User),
            FinancialPrice = PriceRedaction.Redact(service.FinancialPrice, User),
            CommercialPrice = PriceRedaction.Redact(service.CommercialPrice, User),
            CommercialWeight = PriceRedaction.CanSeePrices(User) ? service.CommercialWeight : null,
            Version = service.Version,
            DeadlineDays = service.DeadlineDays,
            Type = service.Type,
            EngineerHours = service.EngineerHours,
            TechnicianHours = service.TechnicianHours,
            RoleHours = service.RoleHours
                .OrderBy(item => item.Role)
                .Select(item => new ServiceRoleHourDto
                {
                    Id = item.Id,
                    ServiceId = item.ServiceId,
                    Role = item.Role,
                    Hours = item.Hours,
                    HourlyRate = PriceRedaction.Redact(item.HourlyRate, User),
                    BasePrice = PriceRedaction.Redact(item.BasePrice, User)
                })
                .ToList()
        };
    }
}
