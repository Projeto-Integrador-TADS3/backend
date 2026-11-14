namespace Models;

public class ProposalEditLockModel
{
    public string Code { get; private set; } = string.Empty;
    public Guid ProposalId { get; private set; }
    public Guid UserId { get; private set; }
    public string UserName { get; private set; } = string.Empty;
    public DateTime AcquiredAt { get; private set; }
    public DateTime ExpiresAt { get; private set; }

    public ProposalEditLockModel(string code, Guid proposalId, Guid userId, string userName, DateTime acquiredAt, DateTime expiresAt)
    {
        Code = code;
        ProposalId = proposalId;
        UserId = userId;
        UserName = userName;
        AcquiredAt = acquiredAt;
        ExpiresAt = expiresAt;
    }

    private ProposalEditLockModel()
    {
    }

    public bool IsActive(DateTime now) => ExpiresAt > now;
}
