namespace Services.Storage;

/// <summary>
/// Armazenamento de arquivos enviados. O nome vem do provedor original; hoje há duas implementações,
/// escolhidas por <c>Storage:Provider</c>: <see cref="S3StorageService"/> (S3) e <see cref="LocalStorageService"/> (disco).
/// </summary>
public interface IS3StorageService
{
    /// <summary>Uploads a stream to S3 under the given key. Returns the key.</summary>
    Task<string> UploadAsync(
        Stream stream,
        string key,
        string contentType,
        CancellationToken ct = default);

    /// <summary>Generates a signed GET URL that expires (60 minutes by default).</summary>
    Task<string> GetPresignedUrlAsync(string key);

    /// <summary>Marks an object as deleted (S3: tag purged by lifecycle; local: removed at once).</summary>
    Task TagDeletedAsync(string key, CancellationToken ct = default);

    /// <summary>Permanently deletes an object. Reserved for hard cleanup paths.</summary>
    Task DeleteAsync(string key, CancellationToken ct = default);

    /// <summary>Builds a canonical S3 key: {entity}/{entityId}/{newGuid}.{ext}</summary>
    string BuildKey(string entity, Guid entityId, string fileExtension);
}
