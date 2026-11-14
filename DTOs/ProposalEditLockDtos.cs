namespace DTOs;

public class ProposalEditLockDto
{
    public Guid ProposalId { get; set; }
    public string Code { get; set; } = string.Empty;
    public Guid UserId { get; set; }
    public string UserName { get; set; } = string.Empty;
    public DateTime AcquiredAt { get; set; }
    public DateTime ExpiresAt { get; set; }
    public int LeaseSeconds { get; set; }
    public bool IsMine { get; set; }
}

public class AcquireProposalLockRequest
{
    public bool Force { get; set; }
}
