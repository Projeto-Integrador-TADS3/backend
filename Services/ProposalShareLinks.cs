namespace Services;

using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.WebUtilities;

/// <summary>
/// Token assinado (HMAC-SHA256) que dá ao cliente acesso a UMA proposta, por tempo limitado,
/// sem login. Formato: base64url(proposalId[16] + expiraEm[8] + assinatura[32]).
/// A chave é derivada do segredo do JWT, então os links sobrevivem a reinícios/deploys.
/// </summary>
public class ProposalShareLinks
{
    public static readonly TimeSpan DefaultLifetime = TimeSpan.FromDays(30);
    private const int SignatureLength = 32;
    private readonly byte[] _key;

    public ProposalShareLinks(IConfiguration configuration)
    {
        var secret = configuration["JwtSettings:SecretKey"]
            ?? throw new InvalidOperationException("JwtSettings:SecretKey is not configured");
        // Chave própria para este uso (não reaproveita a chave do JWT diretamente).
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

    /// <summary>Retorna o id da proposta, ou null se o token for inválido ou estiver expirado.</summary>
    public Guid? Validate(string? token) => Read(token)?.ProposalId;

    /// <summary>Data de expiração (UTC) de um token válido.</summary>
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
