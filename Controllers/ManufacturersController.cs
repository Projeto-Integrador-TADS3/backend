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
            Name = m.Name
        });

        return Ok(dtos);
    }

    [HttpPost]
    [Authorize]
    [ProducesResponseType(statusCode: 201, type: typeof(ManufacturerDto))]
    [ProducesResponseType(statusCode: 400, type: typeof(ProblemDetails))]
    public async Task<ActionResult<ManufacturerDto>> Create([FromBody] CreateManufacturerRequest req)
    {
        try
        {
            var exists = await _context.Manufacturers.AnyAsync(m => m.Name == req.Name.Trim());
            if (exists) return BadRequest(new { message = "Manufacturer already exists" });

            var entity = new ManufacturerModel(req.Name);
            _context.Manufacturers.Add(entity);
            await _context.SaveChangesAsync();

            var dto = new ManufacturerDto
            {
                Id = entity.Id,
                Name = entity.Name
            };

            return CreatedAtAction(nameof(GetAll), dto);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }
}
