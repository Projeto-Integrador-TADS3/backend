namespace DTOs;

using Utils;

using System.Text.Json.Serialization;
using Models.Enums;

public class ClientOverviewDto
{
    public ClientDto Client { get; set; } = new();
    public ClientOverviewStatsDto Stats { get; set; } = new();
    public List<ClientProposalSummaryDto> Proposals { get; set; } = new();
}

public class ClientOverviewStatsDto
{
    public int TotalProposals { get; set; }
    public int Issued { get; set; }
    public int Approved { get; set; }
    public int Rejected { get; set; }
    public int InAnalysis { get; set; }
    public int AwaitingClient { get; set; }
    public int InExecution { get; set; }
    public int Completed { get; set; }
    [Money]
    public decimal? ApprovedValue { get; set; }
    public DateTime? LastProposalAt { get; set; }
}

public class ClientProposalSummaryDto
{
    public Guid Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public int Revision { get; set; }
    public string DisplayCode { get; set; } = string.Empty;
    public ProposalStatus Status { get; set; }
    public ProposalStage Stage { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public DateTime? ApprovedAt { get; set; }
    public int ItemsCount { get; set; }
    public int TotalEquipmentQuantity { get; set; }
    public int TotalSampleQuantity { get; set; }
    [Money]
    public decimal? TotalPrice { get; set; }
    [Money]
    public decimal? FinalPrice { get; set; }
}
