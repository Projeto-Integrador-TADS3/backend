namespace Services.Storage;

public interface IS3StorageService
{
    /// <summary>Uploads a stream to S3 under the given key. Returns the key.</summary>
    Task<string> UploadAsync(
        Stream stream,
        string key,
        string contentType,
        CancellationToken ct = default);

    /// <summary>Generates a presigned GET URL valid for PresignedUrlExpiryMinutes (default 60).</summary>
    Task<string> GetPresignedUrlAsync(string key);

    /// <summary>Tags an object with deleted=true (lifecycle purges it later).</summary>
    Task TagDeletedAsync(string key, CancellationToken ct = default);

    /// <summary>Permanently deletes an object. Reserved for hard cleanup paths.</summary>
    Task DeleteAsync(string key, CancellationToken ct = default);

    /// <summary>Builds a canonical S3 key: {entity}/{entityId}/{newGuid}.{ext}</summary>
    string BuildKey(string entity, Guid entityId, string fileExtension);
}
