namespace Controllers;

using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Data;
using DTOs;
using Models;

[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
public class EquipmentController : ControllerBase
{
    private readonly AppDbContext _context;

    public EquipmentController(AppDbContext context)
    {
        _context = context;
    }

    [HttpGet("{id}")]
    [ProducesResponseType(statusCode: 200, type: typeof(EquipmentDto))]
    [ProducesResponseType(statusCode: 404, type: typeof(ProblemDetails))]
    public async Task<ActionResult<EquipmentDto>> GetById([FromRoute] Guid id)
    {
        var eq = await _context.Equipments.FindAsync(id);
        if (eq == null) return NotFound(new { message = "Equipment not found" });

        var dto = new EquipmentDto
        {
            Id = eq.Id,
            Name = eq.Name,
            ManufacturerId = eq.ManufacturerId,
            Model = eq.Model,
            Requirement = eq.Requirement,
            Scope = eq.Scope,
            IsActive = eq.IsActive
        };

        return Ok(dto);
    }

    [HttpPost]
    [Authorize]
    [ProducesResponseType(statusCode:201, type: typeof(EquipmentDto))]
    [ProducesResponseType(statusCode:400, type: typeof(ProblemDetails))]
    public async Task<ActionResult<EquipmentDto>> Create([FromBody] CreateEquipmentRequest req)
    {
        try
        {
            // validate manufacturer exists
            var manufacturer = await _context.Manufacturers.FindAsync(req.ManufacturerId);
            if (manufacturer == null) return BadRequest(new { message = "Manufacturer not found" });
            // check duplicates (same name, manufacturer, model)
            var exists = _context.Equipments.Any(e => e.Name == req.Name && e.ManufacturerId == req.ManufacturerId && e.Model == req.Model);
            if (exists) return BadRequest(new { message = "Equipment already exists" });

            var entity = new EquipmentModel(req.Name, req.ManufacturerId, req.Model, req.Requirement, req.Scope, req.IsActive);
            _context.Equipments.Add(entity);
            await _context.SaveChangesAsync();

            var dto = new EquipmentDto
            {
                Id = entity.Id,
                Name = entity.Name,
                ManufacturerId = entity.ManufacturerId,
                Model = entity.Model,
                Requirement = entity.Requirement,
                Scope = entity.Scope,
                IsActive = entity.IsActive
            };

            return CreatedAtAction(nameof(GetById), new { id = dto.Id }, dto);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }
}
