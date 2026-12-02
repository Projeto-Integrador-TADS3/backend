namespace Controllers;

using Data;
using DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Models;
using Utils;

[ApiController]
[Route("api/laboratories")]
[Produces("application/json")]
public class LaboratoriesController : ControllerBase
{
    private readonly AppDbContext _context;

    public LaboratoriesController(AppDbContext context)
    {
        _context = context;
    }

    [HttpGet]
    [ProducesResponseType(statusCode: 200, type: typeof(IEnumerable<LaboratoryDto>))]
    public async Task<ActionResult<IEnumerable<LaboratoryDto>>> GetAll([FromQuery] bool includeInactive = false)
    {
        var query = _context.Laboratories.AsNoTracking();
        if (!includeInactive)
        {
            query = query.Where(l => l.IsActive);
        }

        var items = await query.OrderBy(l => l.Name).ToListAsync();
        return Ok(items.Select(ToDto));
    }

    [HttpGet("{id}")]
    [ProducesResponseType(statusCode: 200, type: typeof(LaboratoryDto))]
    [ProducesResponseType(statusCode: 404, type: typeof(ApiErrorDto))]
    public async Task<ActionResult<LaboratoryDto>> GetById([FromRoute] Guid id)
    {
        var entity = await _context.Laboratories.AsNoTracking().FirstOrDefaultAsync(l => l.Id == id)
            ?? throw new NotFoundException("Laboratório não encontrado");
        return Ok(ToDto(entity));
    }

    [HttpPost]
    [Authorize(Roles = Utils.CatalogRoles.Editors)]
    [ProducesResponseType(statusCode: 201, type: typeof(LaboratoryDto))]
    [ProducesResponseType(statusCode: 400, type: typeof(ApiErrorDto))]
    public async Task<ActionResult<LaboratoryDto>> Create([FromBody] SaveLaboratoryRequest req)
    {
        await EnsureUniqueAsync(req.Name, null);
        var entity = new LaboratoryModel(req.Name, req.IsActive);
        _context.Laboratories.Add(entity);
        await _context.SaveChangesAsync();
        return CreatedAtAction(nameof(GetById), new { id = entity.Id }, ToDto(entity));
    }

    [HttpPut("{id}")]
    [Authorize(Roles = Utils.CatalogRoles.Editors)]
    [ProducesResponseType(statusCode: 200, type: typeof(LaboratoryDto))]
    [ProducesResponseType(statusCode: 400, type: typeof(ApiErrorDto))]
    [ProducesResponseType(statusCode: 404, type: typeof(ApiErrorDto))]
    public async Task<ActionResult<LaboratoryDto>> Update([FromRoute] Guid id, [FromBody] SaveLaboratoryRequest req)
    {
        var entity = await _context.Laboratories.FindAsync(id)
            ?? throw new NotFoundException("Laboratório não encontrado");
        await EnsureUniqueAsync(req.Name, id);
        entity.Update(req.Name, req.IsActive);
        await _context.SaveChangesAsync();
        return Ok(ToDto(entity));
    }

    [HttpDelete("{id}")]
    [Authorize(Roles = Utils.CatalogRoles.Editors)]
    [ProducesResponseType(statusCode: 204)]
    [ProducesResponseType(statusCode: 400, type: typeof(ApiErrorDto))]
    [ProducesResponseType(statusCode: 404, type: typeof(ApiErrorDto))]
    public async Task<IActionResult> Delete([FromRoute] Guid id)
    {
        var entity = await _context.Laboratories.FindAsync(id)
            ?? throw new NotFoundException("Laboratório não encontrado");
        if (await _context.Proposals.AnyAsync(p => p.LaboratoryId == id))
        {
            throw new DomainException("Este laboratório já foi usado em propostas. Inative em vez de excluir.");
        }

        _context.Laboratories.Remove(entity);
        await _context.SaveChangesAsync();
        return NoContent();
    }

    private async Task EnsureUniqueAsync(string? name, Guid? id)
    {
        var normalized = (name ?? string.Empty).Trim();
        if (await _context.Laboratories.AnyAsync(l => l.Name == normalized && l.Id != id))
        {
            throw new DomainException("Já existe um laboratório com este nome.");
        }
    }

    private static LaboratoryDto ToDto(LaboratoryModel l) => new() { Id = l.Id, Name = l.Name, IsActive = l.IsActive };
}
