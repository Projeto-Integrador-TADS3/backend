namespace Controllers;

using Data;
using DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Models;
using Utils;

[ApiController]
[Route("api/certification-bodies")]
[Produces("application/json")]
public class CertificationBodiesController : ControllerBase
{
    private readonly AppDbContext _context;

    public CertificationBodiesController(AppDbContext context)
    {
        _context = context;
    }

    [HttpGet]
    [ProducesResponseType(statusCode: 200, type: typeof(IEnumerable<CertificationBodyDto>))]
    public async Task<ActionResult<IEnumerable<CertificationBodyDto>>> GetAll([FromQuery] bool includeInactive = false)
    {
        var query = _context.CertificationBodies.AsNoTracking();
        if (!includeInactive)
        {
            query = query.Where(b => b.IsActive);
        }

        var items = await query.OrderBy(b => b.Name).ToListAsync();
        return Ok(items.Select(ToDto));
    }

    [HttpGet("{id}")]
    [ProducesResponseType(statusCode: 200, type: typeof(CertificationBodyDto))]
    [ProducesResponseType(statusCode: 404, type: typeof(ApiErrorDto))]
    public async Task<ActionResult<CertificationBodyDto>> GetById([FromRoute] Guid id)
    {
        var entity = await _context.CertificationBodies.AsNoTracking().FirstOrDefaultAsync(b => b.Id == id)
            ?? throw new NotFoundException("Organismo não encontrado");
        return Ok(ToDto(entity));
    }

    [HttpPost]
    [Authorize(Roles = Utils.CatalogRoles.Editors)]
    [ProducesResponseType(statusCode: 201, type: typeof(CertificationBodyDto))]
    [ProducesResponseType(statusCode: 400, type: typeof(ApiErrorDto))]
    public async Task<ActionResult<CertificationBodyDto>> Create([FromBody] SaveCertificationBodyRequest req)
    {
        await EnsureUniqueAsync(req.Name, null);
        var entity = new CertificationBodyModel(req.Name, req.Type, req.Email, req.Phone, req.IsActive);
        _context.CertificationBodies.Add(entity);
        await _context.SaveChangesAsync();
        return CreatedAtAction(nameof(GetById), new { id = entity.Id }, ToDto(entity));
    }

    [HttpPut("{id}")]
    [Authorize(Roles = Utils.CatalogRoles.Editors)]
    [ProducesResponseType(statusCode: 200, type: typeof(CertificationBodyDto))]
    [ProducesResponseType(statusCode: 400, type: typeof(ApiErrorDto))]
    [ProducesResponseType(statusCode: 404, type: typeof(ApiErrorDto))]
    public async Task<ActionResult<CertificationBodyDto>> Update([FromRoute] Guid id, [FromBody] SaveCertificationBodyRequest req)
    {
        var entity = await _context.CertificationBodies.FindAsync(id)
            ?? throw new NotFoundException("Organismo não encontrado");
        await EnsureUniqueAsync(req.Name, id);
        entity.Update(req.Name, req.Type, req.Email, req.Phone, req.IsActive);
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
        var entity = await _context.CertificationBodies.FindAsync(id)
            ?? throw new NotFoundException("Organismo não encontrado");
        if (await _context.Proposals.AnyAsync(p => p.CertificationBodyId == id))
        {
            throw new DomainException("Este organismo já foi usado em propostas. Inative em vez de excluir.");
        }

        _context.CertificationBodies.Remove(entity);
        await _context.SaveChangesAsync();
        return NoContent();
    }

    private async Task EnsureUniqueAsync(string? name, Guid? id)
    {
        var normalized = (name ?? string.Empty).Trim();
        if (await _context.CertificationBodies.AnyAsync(b => b.Name == normalized && b.Id != id))
        {
            throw new DomainException("Já existe um organismo com este nome.");
        }
    }

    private static CertificationBodyDto ToDto(CertificationBodyModel b) => new()
    {
        Id = b.Id,
        Name = b.Name,
        Type = b.Type,
        Email = b.Email,
        Phone = b.Phone,
        IsActive = b.IsActive,
        Version = b.Version,
        CreatedAt = b.CreatedAt,
        UpdatedAt = b.UpdatedAt
    };
}
