namespace Controllers;

using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Data;
using DTOs;
using Models;
using Models.Enums;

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

    [HttpGet("{id}")]
    [ProducesResponseType(statusCode:200, type: typeof(ServiceDto))]
    [ProducesResponseType(statusCode:404, type: typeof(ProblemDetails))]
    public async Task<ActionResult<ServiceDto>> GetById([FromRoute] Guid id)
    {
        var svc = await _context.Services.FindAsync(id);
        if (svc == null) return NotFound(new { message = "Service not found" });

        var dto = new ServiceDto
        {
            Id = svc.Id,
            EquipmentId = svc.EquipmentId,
            Description = svc.Description,
            Price = svc.Price,
            DeadlineDays = svc.DeadlineDays,
            Type = svc.Type
        };

        return Ok(dto);
    }

    [HttpPost]
    [Authorize]
    [ProducesResponseType(statusCode:201, type: typeof(ServiceDto))]
    [ProducesResponseType(statusCode:400, type: typeof(ProblemDetails))]
    public async Task<ActionResult<ServiceDto>> Create([FromBody] CreateServiceRequest req)
    {
        try
        {
            // check equipment
            var equipment = await _context.Equipments.FindAsync(req.EquipmentId);
            if (equipment == null) return BadRequest(new { message = "Equipment not found" });
            // check duplicate: same equipment and description
            var exists = _context.Services.Any(s => s.EquipmentId == req.EquipmentId && s.Description == req.Description);
            if (exists) return BadRequest(new { message = "Service already exists for this equipment" });

            var entity = new ServiceModel(req.EquipmentId, req.Description, req.Price, req.DeadlineDays, req.Type);
            _context.Services.Add(entity);
            await _context.SaveChangesAsync();

            var dto = new ServiceDto
            {
                Id = entity.Id,
                EquipmentId = entity.EquipmentId,
                Description = entity.Description,
                Price = entity.Price,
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
}
