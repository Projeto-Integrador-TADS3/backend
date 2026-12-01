namespace Services.Storage;

using Configuration;
using Microsoft.Extensions.Options;

/// <summary>
/// Armazenamento em disco para desenvolvimento e demonstração: não exige AWS. Os arquivos ficam em
/// <see cref="StorageSettings.LocalPath"/> e são entregues por <c>GET /api/files/{key}</c> com URL assinada
/// (<see cref="LocalFileSigner"/>). Em produção use o provedor S3.
/// </summary>
public class LocalStorageService : IS3StorageService
{
    private readonly string _root;
    private readonly StorageSettings _settings;
    private readonly LocalFileSigner _signer;
    private readonly IHttpContextAccessor _http;

    public LocalStorageService(IOptions<StorageSettings> settings, LocalFileSigner signer, IHttpContextAccessor http)
    {
        _settings = settings.Value;
        _signer = signer;
        _http = http;
        _root = Path.GetFullPath(_settings.LocalPath);
    }

    public async Task<string> UploadAsync(Stream stream, string key, string contentType, CancellationToken ct = default)
    {
        var path = ResolveOrThrow(key);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);

        // Grava num arquivo temporário e troca no final, para nunca expor um arquivo pela metade.
        var temp = path + ".tmp";
        await using (var file = new FileStream(temp, FileMode.Create, FileAccess.Write, FileShare.None))
        {
            await stream.CopyToAsync(file, ct);
        }
        File.Move(temp, path, overwrite: true);
        return key;
    }

    public Task<string> GetPresignedUrlAsync(string key)
    {
        var expires = DateTimeOffset.UtcNow.AddMinutes(_settings.SignedUrlExpiryMinutes).ToUnixTimeSeconds();
        var signature = _signer.Sign(key, expires);
        var path = string.Join('/', key.Split('/').Select(Uri.EscapeDataString));
        return Task.FromResult($"{BaseUrl()}/api/files/{path}?exp={expires}&sig={signature}");
    }

    // Em disco não há política de expiração por tag como no S3: a foto removida some na hora.
    public Task TagDeletedAsync(string key, CancellationToken ct = default) => DeleteAsync(key, ct);

    public Task DeleteAsync(string key, CancellationToken ct = default)
    {
        if (TryResolve(key, out var path) && File.Exists(path))
            File.Delete(path);
        return Task.CompletedTask;
    }

    public string BuildKey(string entity, Guid entityId, string fileExtension) =>
        StorageKeys.Build(entity, entityId, fileExtension);

    /// <summary>Caminho físico do arquivo, ou false se a chave tentar sair da pasta de armazenamento.</summary>
    public bool TryResolve(string key, out string path)
    {
        path = string.Empty;
        if (string.IsNullOrWhiteSpace(key) || key.Contains('\\') || Path.IsPathRooted(key))
            return false;

        var full = Path.GetFullPath(Path.Combine(_root, key));
        if (!full.StartsWith(_root + Path.DirectorySeparatorChar, StringComparison.Ordinal))
            return false;

        path = full;
        return true;
    }

    private string ResolveOrThrow(string key) =>
        TryResolve(key, out var path) ? path : throw new ArgumentException("Chave de arquivo inválida.", nameof(key));

    private string BaseUrl()
    {
        if (!string.IsNullOrWhiteSpace(_settings.PublicBaseUrl))
            return _settings.PublicBaseUrl.TrimEnd('/');

        var request = _http.HttpContext?.Request;
        return request is null ? string.Empty : $"{request.Scheme}://{request.Host}";
    }
}
