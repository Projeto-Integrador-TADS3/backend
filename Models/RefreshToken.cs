namespace Models;

public class RefreshToken : BaseModel
{
    public string TokenHash { get; private set; } = string.Empty;
    public DateTime ExpiresAt { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public string? CreatedByIp { get; private set; }
    public DateTime? RevokedAt { get; private set; }
    public string? RevokedByIp { get; private set; }
    public string? ReplacedByToken { get; private set; }

    public Guid UserId { get; private set; }
    public UserModel? User { get; private set; }

    public RefreshToken(string tokenHash, DateTime expiresAt, string? createdByIp, Guid userId)
    {
        TokenHash = tokenHash;
        ExpiresAt = expiresAt;
        CreatedAt = DateTime.UtcNow;
        CreatedByIp = createdByIp;
        UserId = userId;
    }

    private RefreshToken()
    {
    }

    public bool IsActive => RevokedAt == null && DateTime.UtcNow <= ExpiresAt;

    public void Revoke(string? revokedByIp, string? replacedByToken = null)
    {
        RevokedAt = DateTime.UtcNow;
        RevokedByIp = revokedByIp;
        ReplacedByToken = replacedByToken;
        Touch();
    }
}
