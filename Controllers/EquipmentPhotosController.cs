namespace Controllers;

using Data;
using DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Models;
using Services.Storage;

[ApiController]
[Authorize]
[Route("api/equipment/{equipmentId:guid}/photos")]
[Produces("application/json")]
public class EquipmentPhotosController : ControllerBase
{
    private const long MaxFileBytes = 10 * 1024 * 1024; // 10 MB
    private const int MaxPhotosPerEquipment = 5;

    private static readonly HashSet<string> AllowedMime = new(StringComparer.OrdinalIgnoreCase)
    {
        "image/jpeg",
        "image/png",
        "image/webp"
    };

    private static readonly Dictionary<string, string> MimeToExt = new(StringComparer.OrdinalIgnoreCase)
    {
        { "image/jpeg", "jpg" },
        { "image/png", "png" },
        { "image/webp", "webp" }
    };

    private readonly AppDbContext _context;
    private readonly IS3StorageService _storage;
    private readonly ILogger<EquipmentPhotosController> _logger;

    public EquipmentPhotosController(
        AppDbContext context,
        IS3StorageService storage,
        ILogger<EquipmentPhotosController> logger)
    {
        _context = context;
        _storage = storage;
        _logger = logger;
    }

    [HttpGet]
    [ProducesResponseType(typeof(IEnumerable<EquipmentPhotoDto>), 200)]
    [ProducesResponseType(typeof(ApiErrorDto), 404)]
    public async Task<ActionResult<IEnumerable<EquipmentPhotoDto>>> List(
        [FromRoute] Guid equipmentId,
        CancellationToken ct)
    {
        var exists = await _context.Equipments.AnyAsync(e => e.Id == equipmentId, ct);
        if (!exists) return NotFound(new { message = "Equipamento não encontrado" });

        var photos = await _context.EquipmentPhotos
            .Where(p => p.EquipmentId == equipmentId)
            .OrderBy(p => p.Order)
            .ToListAsync(ct);

        var dtos = new List<EquipmentPhotoDto>(photos.Count);
        foreach (var p in photos)
        {
            dtos.Add(new EquipmentPhotoDto
            {
                Id = p.Id,
                Url = await _storage.GetPresignedUrlAsync(p.S3Key),
                IsPrimary = p.IsPrimary,
                Order = p.Order
            });
        }
        return Ok(dtos);
    }

    [HttpPost]
    [Authorize(Roles = Utils.CatalogRoles.Editors)]
    [RequestSizeLimit(MaxFileBytes)]
    [RequestFormLimits(MultipartBodyLengthLimit = MaxFileBytes)]
    [ProducesResponseType(typeof(EquipmentPhotoDto), 201)]
    [ProducesResponseType(typeof(ApiErrorDto), 400)]
    [ProducesResponseType(typeof(ApiErrorDto), 404)]
    [ProducesResponseType(typeof(ApiErrorDto), 409)]
    public async Task<ActionResult<EquipmentPhotoDto>> Upload(
        [FromRoute] Guid equipmentId,
        [FromForm] IFormFile file,
        [FromForm] bool isPrimary = false,
        CancellationToken ct = default)
    {
        if (file is null || file.Length == 0)
            return BadRequest(new { message = "Arquivo é obrigatório." });

        if (file.Length > MaxFileBytes)
            return BadRequest(new { message = "Arquivo excede o limite de 10 MB." });

        var mime = file.ContentType;
        if (!AllowedMime.Contains(mime))
            return BadRequest(new { message = "Formato não suportado. Use JPG, PNG ou WEBP." });

        var equipment = await _context.Equipments.FirstOrDefaultAsync(e => e.Id == equipmentId, ct);
        if (equipment is null) return NotFound(new { message = "Equipamento não encontrado" });

        var currentCount = await _context.EquipmentPhotos
            .CountAsync(p => p.EquipmentId == equipmentId, ct);
        if (currentCount >= MaxPhotosPerEquipment)
            return Conflict(new { message = $"Máximo de {MaxPhotosPerEquipment} fotos por equipamento." });

        var ext = MimeToExt.TryGetValue(mime, out var e) ? e : "bin";
        var key = _storage.BuildKey("equipment", equipmentId, ext);

        await using (var stream = file.OpenReadStream())
        {
            await _storage.UploadAsync(stream, key, mime, ct);
        }

        var nextOrder = currentCount;

        var photo = EquipmentPhotoModel.Create(
            equipmentId: equipmentId,
            s3Key: key,
            contentType: mime,
            sizeBytes: file.Length,
            isPrimary: isPrimary,
            order: nextOrder);

        if (isPrimary)
        {
            var existingPrimary = await _context.EquipmentPhotos
                .Where(p => p.EquipmentId == equipmentId && p.IsPrimary)
                .ToListAsync(ct);
            foreach (var ep in existingPrimary) ep.Demote();
        }

        _context.EquipmentPhotos.Add(photo);
        try
        {
            await _context.SaveChangesAsync(ct);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "DB save failed after S3 upload (key={Key}); cleaning up S3 orphan.", key);
            try
            {
                await _storage.DeleteAsync(key, ct);
            }
            catch (Exception cleanupEx)
            {
                _logger.LogError(cleanupEx, "Failed to clean up S3 orphan (key={Key}). Manual cleanup required.", key);
            }
            throw;
        }

        var url = await _storage.GetPresignedUrlAsync(photo.S3Key);
        var dto = new EquipmentPhotoDto
        {
            Id = photo.Id,
            Url = url,
            IsPrimary = photo.IsPrimary,
            Order = photo.Order
        };
        return CreatedAtAction(nameof(List), new { equipmentId }, dto);
    }

    [HttpPatch("{photoId:guid}/promote")]
    [Authorize(Roles = Utils.CatalogRoles.Editors)]
    [ProducesResponseType(typeof(EquipmentPhotoDto), 200)]
    [ProducesResponseType(typeof(ApiErrorDto), 404)]
    public async Task<ActionResult<EquipmentPhotoDto>> Promote(
        [FromRoute] Guid equipmentId,
        [FromRoute] Guid photoId,
        CancellationToken ct)
    {
        var photo = await _context.EquipmentPhotos
            .FirstOrDefaultAsync(p => p.Id == photoId && p.EquipmentId == equipmentId, ct);
        if (photo is null) return NotFound(new { message = "Foto não encontrada" });

        var others = await _context.EquipmentPhotos
            .Where(p => p.EquipmentId == equipmentId && p.IsPrimary && p.Id != photoId)
            .ToListAsync(ct);
        foreach (var o in others) o.Demote();

        photo.Promote();
        await _context.SaveChangesAsync(ct);

        return Ok(new EquipmentPhotoDto
        {
            Id = photo.Id,
            Url = await _storage.GetPresignedUrlAsync(photo.S3Key),
            IsPrimary = photo.IsPrimary,
            Order = photo.Order
        });
    }

    public class ReorderRequest
    {
        public int Order { get; set; }
    }

    [HttpPatch("{photoId:guid}/reorder")]
    [Authorize(Roles = Utils.CatalogRoles.Editors)]
    [ProducesResponseType(typeof(EquipmentPhotoDto), 200)]
    [ProducesResponseType(typeof(ApiErrorDto), 404)]
    public async Task<ActionResult<EquipmentPhotoDto>> Reorder(
        [FromRoute] Guid equipmentId,
        [FromRoute] Guid photoId,
        [FromBody] ReorderRequest body,
        CancellationToken ct)
    {
        if (body.Order < 0 || body.Order > 99)
        {
            return BadRequest(new { message = "A ordem deve estar entre 0 e 99." });
        }

        var photo = await _context.EquipmentPhotos
            .FirstOrDefaultAsync(p => p.Id == photoId && p.EquipmentId == equipmentId, ct);
        if (photo is null) return NotFound(new { message = "Foto não encontrada" });

        photo.Reorder(body.Order);
        await _context.SaveChangesAsync(ct);

        return Ok(new EquipmentPhotoDto
        {
            Id = photo.Id,
            Url = await _storage.GetPresignedUrlAsync(photo.S3Key),
            IsPrimary = photo.IsPrimary,
            Order = photo.Order
        });
    }

    [HttpDelete("{photoId:guid}")]
    [Authorize(Roles = Utils.CatalogRoles.Editors)]
    [ProducesResponseType(204)]
    [ProducesResponseType(typeof(ApiErrorDto), 404)]
    public async Task<IActionResult> Delete(
        [FromRoute] Guid equipmentId,
        [FromRoute] Guid photoId,
        CancellationToken ct)
    {
        var photo = await _context.EquipmentPhotos
            .FirstOrDefaultAsync(p => p.Id == photoId && p.EquipmentId == equipmentId, ct);
        if (photo is null) return NotFound(new { message = "Foto não encontrada" });

        photo.SoftDelete();
        await _context.SaveChangesAsync(ct);

        try
        {
            await _storage.TagDeletedAsync(photo.S3Key, ct);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex,
                "Failed to tag S3 object as deleted (key={Key}). Lifecycle catch-all will purge.",
                photo.S3Key);
        }

        return NoContent();
    }
}
