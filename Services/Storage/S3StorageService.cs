namespace Services.Storage;

using Amazon.S3;
using Amazon.S3.Model;
using Configuration;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Logging;

public class S3StorageService : IS3StorageService
{
    private readonly IAmazonS3 _s3;
    private readonly AwsSettings _settings;
    private readonly ILogger<S3StorageService> _logger;

    public S3StorageService(
        IAmazonS3 s3,
        IOptions<AwsSettings> settings,
        ILogger<S3StorageService> logger)
    {
        _s3 = s3;
        _settings = settings.Value;
        _logger = logger;
    }

    public async Task<string> UploadAsync(
        Stream stream,
        string key,
        string contentType,
        CancellationToken ct = default)
    {
        var req = new PutObjectRequest
        {
            BucketName = _settings.BucketName,
            Key = key,
            InputStream = stream,
            ContentType = contentType,
            AutoCloseStream = false,
            DisablePayloadSigning = true
        };
        await _s3.PutObjectAsync(req, ct);
        return key;
    }

    public Task<string> GetPresignedUrlAsync(string key)
    {
        var req = new GetPreSignedUrlRequest
        {
            BucketName = _settings.BucketName,
            Key = key,
            Verb = HttpVerb.GET,
            Expires = DateTime.UtcNow.AddMinutes(_settings.PresignedUrlExpiryMinutes)
        };
        // GetPreSignedURL is synchronous in the AWS SDK; wrap in Task.FromResult.
        return Task.FromResult(_s3.GetPreSignedURL(req));
    }

    public async Task TagDeletedAsync(string key, CancellationToken ct = default)
    {
        var tagging = new PutObjectTaggingRequest
        {
            BucketName = _settings.BucketName,
            Key = key,
            Tagging = new Tagging
            {
                TagSet = new List<Tag>
                {
                    new() { Key = "deleted", Value = "true" }
                }
            }
        };
        await _s3.PutObjectTaggingAsync(tagging, ct);
    }

    public async Task DeleteAsync(string key, CancellationToken ct = default)
    {
        await _s3.DeleteObjectAsync(_settings.BucketName, key, ct);
    }

    public string BuildKey(string entity, Guid entityId, string fileExtension)
    {
        var ext = fileExtension.TrimStart('.').ToLowerInvariant();
        return $"{entity}/{entityId}/{Guid.NewGuid():N}.{ext}";
    }
}
