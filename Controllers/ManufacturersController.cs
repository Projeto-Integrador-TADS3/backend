namespace Controllers;

using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Data;
using DTOs;
using Models;
using Microsoft.EntityFrameworkCore;

[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
public class ManufacturersController : ControllerBase
{
    private readonly AppDbContext _context;

    public ManufacturersController(AppDbContext context)
    {
        _context = context;
    }

    [HttpGet]
    [ProducesResponseType(statusCode: 200, type: typeof(IEnumerable<ManufacturerDto>))]
    public async Task<ActionResult<IEnumerable<ManufacturerDto>>> GetAll()
    {
        var items = await _context.Manufacturers
            .AsNoTracking()
            .OrderBy(m => m.Name)
            .ToListAsync();

        var dtos = items.Select(m => new ManufacturerDto
        {
            Id = m.Id,
            Name = m.Name,
            Version = m.Version
        });

        return Ok(dtos);
    }

    [HttpGet("{id}")]
    [ProducesResponseType(statusCode: 200, type: typeof(ManufacturerDto))]
    [ProducesResponseType(statusCode: 404, type: typeof(ApiErrorDto))]
    public async Task<ActionResult<ManufacturerDto>> GetById([FromRoute] Guid id)
    {
        var entity = await _context.Manufacturers.FindAsync(id);
        if (entity == null) return NotFound(new { message = "Fabricante não encontrado" });

        return Ok(new ManufacturerDto
        {
            Id = entity.Id,
            Name = entity.Name,
            Version = entity.Version
        });
    }

    /// <summary>
    /// Modelos já cadastrados do fabricante, para sugerir enquanto o usuário digita.
    /// Não há tela de modelos: um modelo novo é criado ao salvar o equipamento.
    /// </summary>
    [HttpGet("{id}/models")]
    [ProducesResponseType(statusCode: 200, type: typeof(IEnumerable<ManufacturerModelEntryDto>))]
    public async Task<ActionResult<IEnumerable<ManufacturerModelEntryDto>>> GetModels([FromRoute] Guid id, [FromQuery] string? search)
    {
        var query = _context.ManufacturerModels.AsNoTracking().Where(m => m.ManufacturerId == id);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLower();
            query = query.Where(m => m.Name.ToLower().Contains(term));
        }

        var items = await query
            .OrderBy(m => m.Name)
            .Take(50)
            .Select(m => new ManufacturerModelEntryDto { Id = m.Id, ManufacturerId = m.ManufacturerId, Name = m.Name })
            .ToListAsync();
        return Ok(items);
    }

    [HttpPost]
    [Authorize(Roles = Utils.CatalogRoles.Editors)]
    [ProducesResponseType(statusCode: 201, type: typeof(ManufacturerDto))]
    [ProducesResponseType(statusCode: 400, type: typeof(ApiErrorDto))]
    public async Task<ActionResult<ManufacturerDto>> Create([FromBody] CreateManufacturerRequest req)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(req.Name))
            {
                return BadRequest(new { message = "Nome é obrigatório" });
            }

            var exists = await _context.Manufacturers.AnyAsync(m => m.Name == req.Name.Trim());
            if (exists) return BadRequest(new { message = "Fabricante já existe" });

            var entity = new ManufacturerModel(req.Name);
            _context.Manufacturers.Add(entity);
            await _context.SaveChangesAsync();

            var dto = new ManufacturerDto
            {
                Id = entity.Id,
                Name = entity.Name,
            Version = entity.Version
            };

            return CreatedAtAction(nameof(GetById), new { id = dto.Id }, dto);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPut("{id}")]
    [Authorize(Roles = Utils.CatalogRoles.Editors)]
    [ProducesResponseType(statusCode: 200, type: typeof(ManufacturerDto))]
    [ProducesResponseType(statusCode: 400, type: typeof(ApiErrorDto))]
    [ProducesResponseType(statusCode: 404, type: typeof(ApiErrorDto))]
    public async Task<ActionResult<ManufacturerDto>> Update([FromRoute] Guid id, [FromBody] UpdateManufacturerRequest req)
    {
        var entity = await _context.Manufacturers.FindAsync(id);
        if (entity == null) return NotFound(new { message = "Fabricante não encontrado" });

        if (string.IsNullOrWhiteSpace(req.Name))
        {
            return BadRequest(new { message = "Nome é obrigatório" });
        }

        var normalizedName = req.Name.Trim();
        var exists = await _context.Manufacturers.AnyAsync(m => m.Id != id && m.Name == normalizedName);
        if (exists) return BadRequest(new { message = "Fabricante já existe" });

        try
        {
            entity.UpdateName(req.Name);
            await _context.SaveChangesAsync();

            return Ok(new ManufacturerDto
            {
                Id = entity.Id,
                Name = entity.Name,
            Version = entity.Version
            });
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpDelete("{id}")]
    [Authorize(Roles = Utils.CatalogRoles.Editors)]
    [ProducesResponseType(statusCode: 204)]
    [ProducesResponseType(statusCode: 404, type: typeof(ApiErrorDto))]
    [ProducesResponseType(statusCode: 400, type: typeof(ApiErrorDto))]
    public async Task<IActionResult> Delete([FromRoute] Guid id)
    {
        var entity = await _context.Manufacturers
            .Include(m => m.Equipments)
            .FirstOrDefaultAsync(m => m.Id == id);

        if (entity == null) return NotFound(new { message = "Fabricante não encontrado" });

        if (entity.Equipments.Any())
        {
            return BadRequest(new { message = "Não é possível excluir fabricante com equipamentos existentes" });
        }

        _context.Manufacturers.Remove(entity);
        await _context.SaveChangesAsync();
        return NoContent();
    }
}
