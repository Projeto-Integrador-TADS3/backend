namespace Controllers;

using System.Text.Json.Nodes;
using Data;
using DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Utils;

/// <summary>Histórico de versões dos cadastros (fotos completas de cada versão).</summary>
[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
[Authorize]
public class VersionsController : ControllerBase
{
    private static readonly HashSet<string> AllowedEntities =
        new(StringComparer.OrdinalIgnoreCase) { "Equipment", "Service", "CriticalAnalysis", "Client", "Manufacturer" };

    private readonly AppDbContext _context;

    public VersionsController(AppDbContext context)
    {
        _context = context;
    }

    [HttpGet]
    [ProducesResponseType(statusCode: 200, type: typeof(IEnumerable<EntityVersionDto>))]
    [ProducesResponseType(statusCode: 400, type: typeof(ProblemDetails))]
    public async Task<ActionResult<IEnumerable<EntityVersionDto>>> Get(
        [FromQuery] string entityName,
        [FromQuery] Guid entityId)
    {
        if (string.IsNullOrWhiteSpace(entityName) || !AllowedEntities.TryGetValue(entityName, out var normalized))
        {
            return BadRequest(new { message = "Entidade inválida. Use Equipment, Service, CriticalAnalysis, Client ou Manufacturer." });
        }

        if (entityId == Guid.Empty)
        {
            return BadRequest(new { message = "Informe o registro (entityId)." });
        }

        var versions = await _context.EntityVersions
            .AsNoTracking()
            .Where(v => v.EntityName == normalized && v.EntityId == entityId)
            .OrderByDescending(v => v.Version)
            .ToListAsync();

        return Ok(versions.Select(v => new EntityVersionDto
        {
            Id = v.Id,
            EntityName = v.EntityName,
            EntityId = v.EntityId,
            Version = v.Version,
            ChangedByUserName = v.ChangedByUserName,
            ChangedAt = v.ChangedAt,
            Snapshot = PriceRedaction.RedactSnapshot(JsonNode.Parse(v.SnapshotJson), User)
        }));
    }
}
