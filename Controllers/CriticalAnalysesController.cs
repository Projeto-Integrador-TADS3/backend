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
public class CriticalAnalysesController : ControllerBase
{
    private readonly AppDbContext _context;

    public CriticalAnalysesController(AppDbContext context)
    {
        _context = context;
    }

    [HttpGet]
    [ProducesResponseType(statusCode: 200, type: typeof(IEnumerable<CriticalAnalysisDto>))]
    public async Task<ActionResult<IEnumerable<CriticalAnalysisDto>>> GetAll()
    {
        var items = await _context.CriticalAnalyses
            .AsNoTracking()
            .OrderBy(x => x.Title)
            .ToListAsync();

        var dtos = items.Select(x => new CriticalAnalysisDto
        {
            Id = x.Id,
            Title = x.Title,
            Content = x.Content
        });

        return Ok(dtos);
    }

    [HttpGet("{id}")]
    [ProducesResponseType(statusCode: 200, type: typeof(CriticalAnalysisDto))]
    [ProducesResponseType(statusCode: 404, type: typeof(ProblemDetails))]
    public async Task<ActionResult<CriticalAnalysisDto>> GetById([FromRoute] Guid id)
    {
        var entity = await _context.CriticalAnalyses.FindAsync(id);
        if (entity == null) return NotFound(new { message = "Análise crítica não encontrada" });

        return Ok(new CriticalAnalysisDto
        {
            Id = entity.Id,
            Title = entity.Title,
            Content = entity.Content
        });
    }

    [HttpPost]
    [Authorize(Roles = "Engenheiro,Comercial,Admin")]
    [ProducesResponseType(statusCode: 201, type: typeof(CriticalAnalysisDto))]
    [ProducesResponseType(statusCode: 400, type: typeof(ProblemDetails))]
    public async Task<ActionResult<CriticalAnalysisDto>> Create([FromBody] CreateCriticalAnalysisRequest req)
    {
        if (string.IsNullOrWhiteSpace(req.Title))
        {
            return BadRequest(new { message = "Título é obrigatório" });
        }

        var exists = await _context.CriticalAnalyses.AnyAsync(x => x.Title == req.Title.Trim());
        if (exists) return BadRequest(new { message = "Já existe uma análise crítica com este título" });

        try
        {
            var entity = new CriticalAnalysisModel(req.Title, req.Content);
            _context.CriticalAnalyses.Add(entity);
            await _context.SaveChangesAsync();

            var dto = new CriticalAnalysisDto
            {
                Id = entity.Id,
                Title = entity.Title,
                Content = entity.Content
            };

            return CreatedAtAction(nameof(GetById), new { id = dto.Id }, dto);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPut("{id}")]
    [Authorize(Roles = "Engenheiro,Comercial,Admin")]
    [ProducesResponseType(statusCode: 200, type: typeof(CriticalAnalysisDto))]
    [ProducesResponseType(statusCode: 400, type: typeof(ProblemDetails))]
    [ProducesResponseType(statusCode: 404, type: typeof(ProblemDetails))]
    public async Task<ActionResult<CriticalAnalysisDto>> Update([FromRoute] Guid id, [FromBody] UpdateCriticalAnalysisRequest req)
    {
        var entity = await _context.CriticalAnalyses.FindAsync(id);
        if (entity == null) return NotFound(new { message = "Análise crítica não encontrada" });

        if (string.IsNullOrWhiteSpace(req.Title))
        {
            return BadRequest(new { message = "Título é obrigatório" });
        }

        var normalizedTitle = req.Title.Trim();
        var exists = await _context.CriticalAnalyses.AnyAsync(x => x.Id != id && x.Title == normalizedTitle);
        if (exists) return BadRequest(new { message = "Já existe uma análise crítica com este título" });

        try
        {
            entity.UpdateDetails(req.Title, req.Content);
            await _context.SaveChangesAsync();

            return Ok(new CriticalAnalysisDto
            {
                Id = entity.Id,
                Title = entity.Title,
                Content = entity.Content
            });
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpDelete("{id}")]
    [Authorize(Roles = "Engenheiro,Comercial,Admin")]
    [ProducesResponseType(statusCode: 204)]
    [ProducesResponseType(statusCode: 404, type: typeof(ProblemDetails))]
    [ProducesResponseType(statusCode: 400, type: typeof(ProblemDetails))]
    public async Task<IActionResult> Delete([FromRoute] Guid id)
    {
        var entity = await _context.CriticalAnalyses
            .Include(x => x.Equipments)
            .FirstOrDefaultAsync(x => x.Id == id);

        if (entity == null) return NotFound(new { message = "Análise crítica não encontrada" });

        if (entity.Equipments.Any())
        {
            return BadRequest(new { message = "Não é possível excluir análise crítica com equipamentos existentes" });
        }

        _context.CriticalAnalyses.Remove(entity);
        await _context.SaveChangesAsync();
        return NoContent();
    }
}
