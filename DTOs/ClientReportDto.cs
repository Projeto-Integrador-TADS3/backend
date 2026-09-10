namespace DTOs;

public class ClientReportDto
{
    public Guid ClientId { get; set; }
    public string ClientName { get; set; } = string.Empty;
    public string Cnpj { get; set; } = string.Empty;
    public decimal TotalSpent { get; set; }
    public decimal AverageTimeDays { get; set; }
    public int TotalProposals { get; set; }
    public int SentProposals { get; set; }
    public int ApprovedProposals { get; set; }
    public int RejectedProposals { get; set; }
    public decimal ApprovalRate { get; set; }
    public DateTime? LastProposalAt { get; set; }
}
