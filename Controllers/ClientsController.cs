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
public class ClientsController : ControllerBase
{
    private readonly AppDbContext _context;

    public ClientsController(AppDbContext context)
    {
        _context = context;
    }

    [HttpGet]
    [ProducesResponseType(statusCode:200, type: typeof(IEnumerable<ClientDto>))]
    public async Task<ActionResult<IEnumerable<ClientDto>>> GetAll()
    {
        var items = await _context.Clients.AsNoTracking().ToListAsync();
        var dtos = items.Select(c => new ClientDto
        {
            Id = c.Id,
            Name = c.Name,
            Cnpj = c.Cnpj,
            Email = c.Email,
            Phone = c.Phone,
            Address = c.Address
        });

        return Ok(dtos);
    }

    [HttpGet("{id}")]
    [ProducesResponseType(statusCode:200, type: typeof(ClientDto))]
    [ProducesResponseType(statusCode:404, type: typeof(ProblemDetails))]
    public async Task<ActionResult<ClientDto>> GetById([FromRoute] Guid id)
    {
        var c = await _context.Clients.FindAsync(id);
        if (c == null) return NotFound(new { message = "Cliente não encontrado" });

        var dto = new ClientDto
        {
            Id = c.Id,
            Name = c.Name,
            Cnpj = c.Cnpj,
            Email = c.Email,
            Phone = c.Phone,
            Address = c.Address
        };

        return Ok(dto);
    }

    [HttpPost]
    [Authorize]
    [ProducesResponseType(statusCode:201, type: typeof(ClientDto))]
    [ProducesResponseType(statusCode:400, type: typeof(ProblemDetails))]
    public async Task<ActionResult<ClientDto>> Create([FromBody] CreateClientRequest req)
    {
        try
        {
            // duplicate CNPJ check
            var exists = await _context.Clients.AnyAsync(x => x.Cnpj == req.Cnpj);
            if (exists) return BadRequest(new { message = "Já existe um cliente com este CNPJ" });

            var entity = new ClientModel(req.Name, req.Cnpj, req.Email, req.Phone, req.Address);
            _context.Clients.Add(entity);
            await _context.SaveChangesAsync();

            var dto = new ClientDto
            {
                Id = entity.Id,
                Name = entity.Name,
                Cnpj = entity.Cnpj,
                Email = entity.Email,
                Phone = entity.Phone,
                Address = entity.Address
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
    [ProducesResponseType(statusCode:200, type: typeof(ClientDto))]
    [ProducesResponseType(statusCode:400, type: typeof(ProblemDetails))]
    [ProducesResponseType(statusCode:404, type: typeof(ProblemDetails))]
    public async Task<ActionResult<ClientDto>> Update([FromRoute] Guid id, [FromBody] UpdateClientRequest req)
    {
        var entity = await _context.Clients.FindAsync(id);
        if (entity == null) return NotFound(new { message = "Cliente não encontrado" });

        // if cnpj changed, check duplicates
        if (!string.Equals(entity.Cnpj, req.Cnpj, StringComparison.OrdinalIgnoreCase))
        {
            var dup = await _context.Clients.AnyAsync(x => x.Cnpj == req.Cnpj && x.Id != id);
            if (dup) return BadRequest(new { message = "Já existe outro cliente com este CNPJ" });
        }

        try
        {
            entity.UpdateContactInfo(req.Name, req.Cnpj, req.Email, req.Phone, req.Address);
            await _context.SaveChangesAsync();

            var dto = new ClientDto
            {
                Id = entity.Id,
                Name = entity.Name,
                Cnpj = entity.Cnpj,
                Email = entity.Email,
                Phone = entity.Phone,
                Address = entity.Address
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
    [ProducesResponseType(statusCode:204)]
    [ProducesResponseType(statusCode:404, type: typeof(ProblemDetails))]
    [ProducesResponseType(statusCode:400, type: typeof(ProblemDetails))]
    public async Task<IActionResult> Delete([FromRoute] Guid id)
    {
        var entity = await _context.Clients.Include(c => c.Proposals).FirstOrDefaultAsync(c => c.Id == id);
        if (entity == null) return NotFound(new { message = "Cliente não encontrado" });

        if (entity.Proposals.Any())
        {
            return BadRequest(new { message = "Não é possível excluir cliente com propostas existentes" });
        }

        _context.Clients.Remove(entity);
        await _context.SaveChangesAsync();
        return NoContent();
    }
}
