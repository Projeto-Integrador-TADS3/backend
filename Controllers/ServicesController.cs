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
    public async Task<ActionResult<IEnumerable<ServiceDto>>> GetAll(
        [FromQuery] Guid? equipmentId)
    {
        var query = _context.Services.AsNoTracking();

        if (equipmentId.HasValue)
            query = query.Where(s => s.EquipmentId == equipmentId.Value);

        var items = await query.OrderByDescending(s => s.CreatedAt).ToListAsync();

        var dtos = items.Select(svc => new ServiceDto
        {
            Id = svc.Id,
            EquipmentId = svc.EquipmentId,
            Description = svc.Description,
            Price = PriceRedaction.Redact(svc.Price, User),
            DeadlineDays = svc.DeadlineDays,
            Type = svc.Type
        });

        return Ok(dtos);
    }

    [HttpGet("{id}")]
    [ProducesResponseType(statusCode: 200, type: typeof(ServiceDto))]
    [ProducesResponseType(statusCode: 404, type: typeof(ProblemDetails))]
    public async Task<ActionResult<ServiceDto>> GetById([FromRoute] Guid id)
    {
        var svc = await _context.Services.FindAsync(id);
        if (svc == null) return NotFound(new { message = "Serviço não encontrado" });

        var dto = new ServiceDto
        {
            Id = svc.Id,
            EquipmentId = svc.EquipmentId,
            Description = svc.Description,
            Price = PriceRedaction.Redact(svc.Price, User),
            DeadlineDays = svc.DeadlineDays,
            Type = svc.Type
        };

        return Ok(dto);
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
            return Forbid();

        if (req.Type == ServiceType.Externo && !isEngenheiro && !isComercial && !isAdmin)
            return Forbid();

        var price = isEngenheiro && !isComercial && !isAdmin ? 0m : req.Price;

        try
        {
            // check equipment
            var equipment = await _context.Equipments.FindAsync(req.EquipmentId);
            if (equipment == null) return BadRequest(new { message = "Equipamento não encontrado" });
            // check duplicate: same equipment and description
            var exists = _context.Services.Any(s => s.EquipmentId == req.EquipmentId && s.Description == req.Description);
            if (exists) return BadRequest(new { message = "Serviço já existe para este equipamento" });

            var entity = new ServiceModel(req.EquipmentId, req.Description, price, req.DeadlineDays, req.Type);
            _context.Services.Add(entity);
            await _context.SaveChangesAsync();

            var dto = new ServiceDto
            {
                Id = entity.Id,
                EquipmentId = entity.EquipmentId,
                Description = entity.Description,
                Price = PriceRedaction.Redact(entity.Price, User),
                DeadlineDays = entity.DeadlineDays,
                Type = entity.Type
            };

            return CreatedAtAction(nameof(GetById), new { id = dto.Id }, dto);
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
        var entity = await _context.Services.FindAsync(id);
        if (entity == null) return NotFound(new { message = "Serviço não encontrado" });

        var isAdmin = User.IsInRole("Admin");
        var isComercial = User.IsInRole("Comercial");
        var isEngenheiro = User.IsInRole("Engenheiro");
        var isEngenheiroOnly = isEngenheiro && !isComercial && !isAdmin;

        if (isEngenheiroOnly && entity.Type != ServiceType.Externo)
            return Forbid();

        try
        {
            if (isEngenheiroOnly)
            {
                entity.UpdateDetails(req.Description, entity.Price, req.DeadlineDays, entity.Type);
            }
            else
            {
                // Prazo de serviços Externo é definido pelo Engenheiro; Comercial/Admin não o sobrescrevem.
                var deadlineDays = entity.Type == ServiceType.Externo ? entity.DeadlineDays : req.DeadlineDays;
                entity.UpdateDetails(req.Description, req.Price, deadlineDays, req.Type);
            }

            await _context.SaveChangesAsync();

            var dto = new ServiceDto
            {
                Id = entity.Id,
                EquipmentId = entity.EquipmentId,
                Description = entity.Description,
                Price = PriceRedaction.Redact(entity.Price, User),
                DeadlineDays = entity.DeadlineDays,
                Type = entity.Type
            };

            return Ok(dto);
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

        if (entity == null) return NotFound(new { message = "Serviço não encontrado" });

        if (entity.ProposalServices.Any())
        {
            return BadRequest(new { message = "Não é possível excluir serviço utilizado em propostas" });
        }

        _context.Services.Remove(entity);
        await _context.SaveChangesAsync();
        return NoContent();
    }
}
