namespace Configuration;

public class AwsSettings
{
    public string BucketName { get; init; } = string.Empty;
    public string Region { get; init; } = "us-east-1";
    public int PresignedUrlExpiryMinutes { get; init; } = 60;
}
