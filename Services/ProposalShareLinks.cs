namespace Services;

using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.WebUtilities;

public class ProposalShareLinks
{
    public static readonly TimeSpan DefaultLifetime = TimeSpan.FromDays(30);
    private const int SignatureLength = 32;
    private readonly byte[] _key;

    public ProposalShareLinks(IConfiguration configuration)
    {
        var secret = configuration["JwtSettings:SecretKey"]
            ?? throw new InvalidOperationException("JwtSettings:SecretKey is not configured");
        _key = HMACSHA256.HashData(Encoding.UTF8.GetBytes(secret), Encoding.UTF8.GetBytes("easy.proposal-share-link.v1"));
    }

    public (string Token, DateTime ExpiresAt) Create(Guid proposalId)
    {
        var expiresAt = DateTime.UtcNow.Add(DefaultLifetime);
        var payload = new byte[24];
        proposalId.TryWriteBytes(payload.AsSpan(0, 16));
        BitConverter.TryWriteBytes(payload.AsSpan(16, 8), new DateTimeOffset(expiresAt).ToUnixTimeSeconds());
        var signature = HMACSHA256.HashData(_key, payload);
        return (WebEncoders.Base64UrlEncode([.. payload, .. signature]), expiresAt);
    }

    public Guid? Validate(string? token) => Read(token)?.ProposalId;

    public DateTime? GetExpiration(string? token) => Read(token)?.ExpiresAt;

    private (Guid ProposalId, DateTime ExpiresAt)? Read(string? token)
    {
        if (string.IsNullOrWhiteSpace(token) || token.Length > 200)
        {
            return null;
        }

        byte[] bytes;
        try
        {
            bytes = WebEncoders.Base64UrlDecode(token);
        }
        catch (FormatException)
        {
            return null;
        }

        if (bytes.Length != 24 + SignatureLength)
        {
            return null;
        }

        var payload = bytes.AsSpan(0, 24);
        var expected = HMACSHA256.HashData(_key, payload);
        if (!CryptographicOperations.FixedTimeEquals(expected, bytes.AsSpan(24)))
        {
            return null;
        }

        var expiresAt = DateTimeOffset.FromUnixTimeSeconds(BitConverter.ToInt64(payload[16..]));
        return expiresAt < DateTimeOffset.UtcNow ? null : (new Guid(payload[..16]), expiresAt.UtcDateTime);
    }
}
