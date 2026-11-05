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

    public EquipmentController(AppDbContext context, Services.Storage.IS3StorageService storage)
    {
        _context = context;
        _storage = storage;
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
            query = query.Where(e => e.Name.ToLower().Contains(s) || e.Model.ToLower().Contains(s));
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

    [HttpGet("{id}")]
    [ProducesResponseType(statusCode: 200, type: typeof(EquipmentDto))]
    [ProducesResponseType(statusCode: 404, type: typeof(ProblemDetails))]
    public async Task<ActionResult<EquipmentDto>> GetById([FromRoute] Guid id)
    {
        var eq = await WithDetails(_context.Equipments)
            .AsNoTracking()
            .FirstOrDefaultAsync(e => e.Id == id);
        if (eq == null) return NotFound(new { message = "Equipamento não encontrado" });

        return Ok(await ToDtoAsync(eq));
    }

    [HttpPost]
    [Authorize]
    [ProducesResponseType(statusCode: 201, type: typeof(EquipmentDto))]
    [ProducesResponseType(statusCode: 400, type: typeof(ProblemDetails))]
    public async Task<ActionResult<EquipmentDto>> Create([FromBody] CreateEquipmentRequest req)
    {
        try
        {
            // validate manufacturer exists
            var manufacturer = await _context.Manufacturers.FindAsync(req.ManufacturerId);
            if (manufacturer == null) return BadRequest(new { message = "Fabricante não encontrado" });
            // validate critical analysis exists
            var criticalAnalysis = await _context.CriticalAnalyses.FindAsync(req.CriticalAnalysisId);
            if (criticalAnalysis == null) return BadRequest(new { message = "Análise crítica não encontrada" });
            // check duplicates (same name, manufacturer, model)
            var exists = _context.Equipments.Any(e => e.Name == req.Name && e.ManufacturerId == req.ManufacturerId && e.Model == req.Model);
            if (exists) return BadRequest(new { message = "Equipamento já existe" });

            var entity = new EquipmentModel(req.Name, req.ManufacturerId, req.Model, req.Requirement, req.Scope, req.CriticalAnalysisId, req.IsActive);
            entity.SyncTechnologies(ToTechnologyTuples(req.Technologies));
            _context.Equipments.Add(entity);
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
    [Authorize]
    [ProducesResponseType(statusCode: 200, type: typeof(EquipmentDto))]
    [ProducesResponseType(statusCode: 400, type: typeof(ProblemDetails))]
    [ProducesResponseType(statusCode: 404, type: typeof(ProblemDetails))]
    public async Task<ActionResult<EquipmentDto>> Update([FromRoute] Guid id, [FromBody] UpdateEquipmentRequest req)
    {
        var entity = await WithDetails(_context.Equipments)
            .FirstOrDefaultAsync(e => e.Id == id);
        if (entity == null) return NotFound(new { message = "Equipamento não encontrado" });

        var manufacturer = await _context.Manufacturers.FindAsync(req.ManufacturerId);
        if (manufacturer == null) return BadRequest(new { message = "Fabricante não encontrado" });

        var criticalAnalysis = await _context.CriticalAnalyses.FindAsync(req.CriticalAnalysisId);
        if (criticalAnalysis == null) return BadRequest(new { message = "Análise crítica não encontrada" });

        try
        {
            entity.UpdateDetails(req.Name, req.ManufacturerId, req.Model, req.Requirement, req.Scope, req.CriticalAnalysisId);
            var removed = entity.SyncTechnologies(ToTechnologyTuples(req.Technologies));
            _context.EquipmentTechnologies.RemoveRange(removed);
            if (req.IsActive != entity.IsActive)
            {
                if (req.IsActive) entity.Activate();
                else entity.Deactivate();
            }
            await _context.SaveChangesAsync();

            var dto = await ToDtoAsync(entity);

            return Ok(dto);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPatch("{id}/toggle")]
    [Authorize]
    [ProducesResponseType(statusCode: 200, type: typeof(EquipmentDto))]
    [ProducesResponseType(statusCode: 404, type: typeof(ProblemDetails))]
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
    [Authorize]
    [ProducesResponseType(statusCode: 204)]
    [ProducesResponseType(statusCode: 404, type: typeof(ProblemDetails))]
    [ProducesResponseType(statusCode: 400, type: typeof(ProblemDetails))]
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

    /// <summary>Equipamento com fotos, tecnologias e fabricante (o que o DTO precisa).</summary>
    private static IQueryable<EquipmentModel> WithDetails(IQueryable<EquipmentModel> query) =>
        query
            .Include(e => e.Photos)
            .Include(e => e.Technologies)
            .Include(e => e.Manufacturer)
            .AsSplitQuery();

    private static IEnumerable<(Guid? Id, string Name, string? Description)> ToTechnologyTuples(
        IEnumerable<EquipmentTechnologyRequest>? technologies) =>
        (technologies ?? []).Select(t => (t.Id, t.Name, t.Description));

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
            ManufacturerName = eq.Manufacturer?.Name ?? string.Empty,
            Technologies = eq.Technologies
                .OrderBy(t => t.CreatedAt)
                .ThenBy(t => t.Name)
                .Select(t => new EquipmentTechnologyDto { Id = t.Id, Name = t.Name, Description = t.Description })
                .ToList(),
            Version = eq.Version,
            CreatedAt = eq.CreatedAt,
            UpdatedAt = eq.UpdatedAt,
            Requirement = eq.Requirement,
            Scope = eq.Scope ?? string.Empty,
            CriticalAnalysisId = eq.CriticalAnalysisId,
            IsActive = eq.IsActive,
            Photos = photos
        };
    }
}
