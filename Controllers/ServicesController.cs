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

    public ServicesController(AppDbContext context)
    {
        _context = context;
    }

    [HttpGet]
    [ProducesResponseType(statusCode: 200, type: typeof(IEnumerable<ServiceDto>))]
    public async Task<ActionResult<IEnumerable<ServiceDto>>> GetAll([FromQuery] Guid? equipmentId)
    {
        var query = _context.Services
            .Include(s => s.RoleHours)
            .AsNoTracking();

        if (equipmentId.HasValue)
        {
            query = query.Where(s => s.EquipmentId == equipmentId.Value);
        }

        var items = await query.OrderByDescending(s => s.CreatedAt).ToListAsync();
        return Ok(items.Select(ToDto));
    }

    [HttpGet("{id}")]
    [ProducesResponseType(statusCode: 200, type: typeof(ServiceDto))]
    [ProducesResponseType(statusCode: 404, type: typeof(ProblemDetails))]
    public async Task<ActionResult<ServiceDto>> GetById([FromRoute] Guid id)
    {
        var service = await _context.Services
            .Include(s => s.RoleHours)
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.Id == id);

        return service == null
            ? NotFound(new { message = "Serviço não encontrado" })
            : Ok(ToDto(service));
    }

    [HttpPost]
    [Authorize]
    [ProducesResponseType(statusCode: 201, type: typeof(ServiceDto))]
    [ProducesResponseType(statusCode: 400, type: typeof(ProblemDetails))]
    public async Task<ActionResult<ServiceDto>> Create([FromBody] CreateServiceRequest req)
    {
        var isAdmin = User.IsInRole("Admin");
        var isComercial = User.IsInRole("Comercial");
        var isEngenheiro = User.IsInRole("Engenheiro");

        if (req.Type == ServiceType.Interno && !isComercial && !isAdmin)
        {
            return Forbid();
        }

        if (req.Type == ServiceType.Externo && !isEngenheiro && !isComercial && !isAdmin)
        {
            return Forbid();
        }

        try
        {
            var equipment = await _context.Equipments.FindAsync(req.EquipmentId);
            if (equipment == null)
            {
                return BadRequest(new { message = "Equipamento não encontrado" });
            }

            var exists = await _context.Services.AnyAsync(
                s => s.EquipmentId == req.EquipmentId && s.Description == req.Description);
            if (exists)
            {
                return BadRequest(new { message = "Serviço já existe para este equipamento" });
            }

            var legacyPrice = isEngenheiro && !isComercial && !isAdmin ? 0m : req.Price;
            var entity = new ServiceModel(
                req.EquipmentId,
                req.Description,
                legacyPrice,
                req.DeadlineDays,
                req.Type);

            var canManagePricing = isComercial || isAdmin;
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

            return CreatedAtAction(nameof(GetById), new { id = entity.Id }, ToDto(entity));
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPut("{id}")]
    [Authorize]
    [ProducesResponseType(statusCode: 200, type: typeof(ServiceDto))]
    [ProducesResponseType(statusCode: 400, type: typeof(ProblemDetails))]
    [ProducesResponseType(statusCode: 404, type: typeof(ProblemDetails))]
    public async Task<ActionResult<ServiceDto>> Update([FromRoute] Guid id, [FromBody] UpdateServiceRequest req)
    {
        var entity = await _context.Services
            .Include(s => s.RoleHours)
            .FirstOrDefaultAsync(s => s.Id == id);
        if (entity == null)
        {
            return NotFound(new { message = "Serviço não encontrado" });
        }

        var isAdmin = User.IsInRole("Admin");
        var isComercial = User.IsInRole("Comercial");
        var isEngenheiroOnly = User.IsInRole("Engenheiro") && !isComercial && !isAdmin;

        if (isEngenheiroOnly && entity.Type != ServiceType.Externo)
        {
            return Forbid();
        }

        try
        {
            if (isEngenheiroOnly)
            {
                entity.UpdateOperationalDetails(req.Description, req.DeadlineDays);
            }
            else
            {
                var deadlineDays = entity.Type == ServiceType.Externo ? entity.DeadlineDays : req.DeadlineDays;
                var hasPricing = req.Price.HasValue || req.FinancialPrice.HasValue
                    || req.CommercialPrice.HasValue || req.CommercialWeight.HasValue;
                if (hasPricing)
                {
                    var legacyPrice = req.Price ?? entity.Price;
                    entity.UpdateDetails(req.Description, legacyPrice, deadlineDays, req.Type);
                    ApplyPricing(entity, req.FinancialPrice, req.CommercialPrice, req.CommercialWeight, legacyPrice);
                }
                else
                {
                    // Sem campos de preço no corpo: mantém os valores atuais.
                    entity.UpdateOperationalDetails(req.Description, deadlineDays);
                    entity.UpdateType(req.Type);
                }

                if (req.RoleHours != null)
                {
                    entity.ReplaceRoleHours(req.RoleHours.Select(x => (x.Role, x.Hours, x.HourlyRate)));
                }
            }

            await _context.SaveChangesAsync();
            return Ok(ToDto(entity));
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpDelete("{id}")]
    [Authorize]
    [ProducesResponseType(statusCode: 204)]
    [ProducesResponseType(statusCode: 404, type: typeof(ProblemDetails))]
    [ProducesResponseType(statusCode: 400, type: typeof(ProblemDetails))]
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

    private ServiceDto ToDto(ServiceModel service)
    {
        return new ServiceDto
        {
            Id = service.Id,
            EquipmentId = service.EquipmentId,
            Description = service.Description,
            Price = PriceRedaction.Redact(service.Price, User),
            BasePrice = PriceRedaction.Redact(service.BasePrice, User),
            FinancialPrice = PriceRedaction.Redact(service.FinancialPrice, User),
            CommercialPrice = PriceRedaction.Redact(service.CommercialPrice, User),
            CommercialWeight = PriceRedaction.CanSeePrices(User) ? service.CommercialWeight : null,
            Version = service.Version,
            DeadlineDays = service.DeadlineDays,
            Type = service.Type,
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
