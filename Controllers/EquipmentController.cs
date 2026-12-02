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
public class EquipmentController : ControllerBase
{
    private readonly AppDbContext _context;
    private readonly Services.Storage.IS3StorageService _storage;
    private readonly Services.EquipmentCatalog _catalog;

    public EquipmentController(AppDbContext context, Services.Storage.IS3StorageService storage, Services.EquipmentCatalog catalog)
    {
        _context = context;
        _storage = storage;
        _catalog = catalog;
    }

    [HttpGet]
    [ProducesResponseType(statusCode: 200, type: typeof(IEnumerable<EquipmentDto>))]
    public async Task<ActionResult<IEnumerable<EquipmentDto>>> GetAll(
        [FromQuery] string? search,
        [FromQuery] Guid? manufacturerId,
        [FromQuery] bool includeInactive = false)
    {
        var query = WithDetails(_context.Equipments)
            .AsNoTracking();

        if (!includeInactive)
            query = query.Where(e => e.IsActive);

        if (!string.IsNullOrWhiteSpace(search))
        {
            var s = search.ToLower();
            query = query.Where(e => e.Name.ToLower().Contains(s)
                || e.Model.ToLower().Contains(s)
                || (e.Manufacturer != null && e.Manufacturer.Name.ToLower().Contains(s)));
        }

        if (manufacturerId.HasValue)
            query = query.Where(e => e.ManufacturerId == manufacturerId.Value);

        var items = await query.OrderByDescending(e => e.CreatedAt).ToListAsync();

        var dtos = new List<EquipmentDto>(items.Count);
        foreach (var eq in items)
        {
            dtos.Add(await ToDtoAsync(eq));
        }
        return Ok(dtos);
    }

    /// <summary>Catálogo de tecnologias (dropdown de seleção).</summary>
    [HttpGet("technologies")]
    [ProducesResponseType(statusCode: 200, type: typeof(IEnumerable<TechnologyDto>))]
    public async Task<ActionResult<IEnumerable<TechnologyDto>>> GetTechnologies([FromQuery] string? search)
    {
        var query = _context.Technologies.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLower();
            query = query.Where(t => t.Name.ToLower().Contains(term));
        }

        return Ok(await query
            .OrderBy(t => t.Name)
            .Select(t => new TechnologyDto { Id = t.Id, Name = t.Name })
            .ToListAsync());
    }

    /// <summary>Salva uma tecnologia no catálogo (ou devolve a existente com o mesmo nome).</summary>
    [HttpPost("technologies")]
    [Authorize(Roles = Utils.CatalogRoles.Editors)]
    [ProducesResponseType(statusCode: 200, type: typeof(TechnologyDto))]
    [ProducesResponseType(statusCode: 400, type: typeof(ApiErrorDto))]
    public async Task<ActionResult<TechnologyDto>> CreateTechnology([FromBody] CreateTechnologyRequest req)
    {
        try
        {
            var technology = await _catalog.ResolveTechnologyAsync(null, req.Name);
            await _context.SaveChangesAsync();
            return Ok(new TechnologyDto { Id = technology.Id, Name = technology.Name });
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpGet("{id}")]
    [ProducesResponseType(statusCode: 200, type: typeof(EquipmentDto))]
    [ProducesResponseType(statusCode: 404, type: typeof(ApiErrorDto))]
    public async Task<ActionResult<EquipmentDto>> GetById([FromRoute] Guid id)
    {
        var eq = await WithDetails(_context.Equipments)
            .AsNoTracking()
            .FirstOrDefaultAsync(e => e.Id == id);
        if (eq == null) return NotFound(new { message = "Equipamento não encontrado" });

        return Ok(await ToDtoAsync(eq));
    }

    [HttpPost]
    [Authorize(Roles = Utils.CatalogRoles.Editors)]
    [ProducesResponseType(statusCode: 201, type: typeof(EquipmentDto))]
    [ProducesResponseType(statusCode: 400, type: typeof(ApiErrorDto))]
    public async Task<ActionResult<EquipmentDto>> Create([FromBody] CreateEquipmentRequest req)
    {
        try
        {
            var name = (req.Name ?? string.Empty).Trim();
            var model = (req.Model ?? string.Empty).Trim();
            var exists = await _context.Equipments.AnyAsync(e => e.Name == name && e.ManufacturerId == req.ManufacturerId && e.Model == model);
            if (exists) return BadRequest(new { message = "Equipamento já existe" });

            var entity = await _catalog.CreateAsync(req);
            await _context.SaveChangesAsync();

            var dto = await ToDtoAsync(entity);
            return CreatedAtAction(nameof(GetById), new { id = dto.Id }, dto);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPut("{id}")]
    [Authorize(Roles = Utils.CatalogRoles.Editors)]
    [ProducesResponseType(statusCode: 200, type: typeof(EquipmentDto))]
    [ProducesResponseType(statusCode: 400, type: typeof(ApiErrorDto))]
    [ProducesResponseType(statusCode: 404, type: typeof(ApiErrorDto))]
    public async Task<ActionResult<EquipmentDto>> Update([FromRoute] Guid id, [FromBody] UpdateEquipmentRequest req)
    {
        var entity = await WithDetails(_context.Equipments)
            .FirstOrDefaultAsync(e => e.Id == id);
        if (entity == null) return NotFound(new { message = "Equipamento não encontrado" });

        try
        {
            await _catalog.UpdateAsync(entity, req);
            await _context.SaveChangesAsync();
            return Ok(await ToDtoAsync(entity));
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPatch("{id}/toggle")]
    [Authorize(Roles = Utils.CatalogRoles.Editors)]
    [ProducesResponseType(statusCode: 200, type: typeof(EquipmentDto))]
    [ProducesResponseType(statusCode: 404, type: typeof(ApiErrorDto))]
    public async Task<ActionResult<EquipmentDto>> Toggle([FromRoute] Guid id)
    {
        var entity = await WithDetails(_context.Equipments)
            .FirstOrDefaultAsync(e => e.Id == id);
        if (entity == null) return NotFound(new { message = "Equipamento não encontrado" });

        if (entity.IsActive) entity.Deactivate();
        else entity.Activate();

        await _context.SaveChangesAsync();

        var dto = await ToDtoAsync(entity);

        return Ok(dto);
    }

    [HttpDelete("{id}")]
    [Authorize(Roles = Utils.CatalogRoles.Editors)]
    [ProducesResponseType(statusCode: 204)]
    [ProducesResponseType(statusCode: 404, type: typeof(ApiErrorDto))]
    [ProducesResponseType(statusCode: 400, type: typeof(ApiErrorDto))]
    public async Task<IActionResult> Delete([FromRoute] Guid id)
    {
        var entity = await _context.Equipments
            .Include(e => e.Services)
            .FirstOrDefaultAsync(e => e.Id == id);

        if (entity == null) return NotFound(new { message = "Equipamento não encontrado" });

        if (entity.Services.Any())
        {
            return BadRequest(new { message = "Não é possível excluir equipamento com serviços existentes" });
        }

        if (await _context.ProposalItems.AnyAsync(i => i.EquipmentId == id))
        {
            return BadRequest(new { message = "Não é possível excluir equipamento utilizado em propostas. Desative-o." });
        }

        _context.Equipments.Remove(entity);
        await _context.SaveChangesAsync();
        return NoContent();
    }

    private static IQueryable<EquipmentModel> WithDetails(IQueryable<EquipmentModel> query) =>
        Services.EquipmentCatalog.WithDetails(query);

    private async Task<EquipmentDto> ToDtoAsync(Models.EquipmentModel eq)
    {
        var photos = new List<EquipmentPhotoDto>(eq.Photos.Count);
        foreach (var p in eq.Photos.OrderBy(p => p.Order))
        {
            photos.Add(new EquipmentPhotoDto
            {
                Id = p.Id,
                Url = await _storage.GetPresignedUrlAsync(p.S3Key),
                IsPrimary = p.IsPrimary,
                Order = p.Order
            });
        }
        return new EquipmentDto
        {
            Id = eq.Id,
            Name = eq.Name,
            ManufacturerId = eq.ManufacturerId,
            Model = eq.Model,
            ManufacturerModelId = eq.ManufacturerModelId,
            ManufacturerName = eq.Manufacturer?.Name ?? string.Empty,
            Type = eq.Type,
            IsAccredited = eq.IsAccredited,
            SourceEquipmentId = eq.SourceEquipmentId,
            Technologies = eq.Technologies
                .OrderBy(t => t.CreatedAt)
                .ThenBy(t => t.Name)
                .Select(t => new EquipmentTechnologyDto { Id = t.Id, TechnologyId = t.TechnologyId, Name = t.Name, Scope = t.Description })
                .ToList(),
            Version = eq.Version,
            CreatedAt = eq.CreatedAt,
            UpdatedAt = eq.UpdatedAt,
            IsActive = eq.IsActive,
            Photos = photos
        };
    }
}
