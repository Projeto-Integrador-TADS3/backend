namespace Controllers;

using DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.StaticFiles;
using Services.Storage;

/// <summary>
/// Entrega os arquivos do armazenamento local. Só existe com <c>Storage:Provider=Local</c>; com S3 as URLs
/// apontam direto para o bucket e esta rota responde 404. O acesso é por URL assinada (sem token), como no S3.
/// </summary>
[ApiController]
[AllowAnonymous]
[Route("api/files")]
public class StorageFilesController : ControllerBase
{
    private static readonly FileExtensionContentTypeProvider ContentTypes = new();

    private readonly IServiceProvider _services;
    private readonly LocalFileSigner? _signer;

    public StorageFilesController(IServiceProvider services)
    {
        _services = services;
        _signer = services.GetService<LocalFileSigner>();
    }

    [HttpGet("{**key}")]
    [ProducesResponseType(200)]
    [ProducesResponseType(typeof(ApiErrorDto), 403)]
    [ProducesResponseType(typeof(ApiErrorDto), 404)]
    public IActionResult Get(string key, [FromQuery] long exp, [FromQuery] string? sig)
    {
        var storage = _services.GetService<LocalStorageService>();
        if (storage is null || _signer is null)
            return NotFound(new { message = "Arquivo não encontrado." });

        if (!_signer.Verify(key, exp, sig, DateTimeOffset.UtcNow))
            return StatusCode(403, new { message = "Link inválido ou expirado." });

        if (!storage.TryResolve(key, out var path) || !System.IO.File.Exists(path))
            return NotFound(new { message = "Arquivo não encontrado." });

        if (!ContentTypes.TryGetContentType(path, out var contentType) || !contentType.StartsWith("image/"))
            contentType = "application/octet-stream";

        Response.Headers["X-Content-Type-Options"] = "nosniff";
        Response.Headers.CacheControl = "private, max-age=300";
        return PhysicalFile(path, contentType);
    }
}
