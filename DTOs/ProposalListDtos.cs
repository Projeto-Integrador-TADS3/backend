namespace DTOs;

using Utils;

using System.Text.Json.Serialization;
using Models.Enums;

public class ProposalListItemDto
{
    public Guid Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public int Revision { get; set; }
    public string DisplayCode { get; set; } = string.Empty;
    public bool IsCurrentRevision { get; set; }
    public Guid ClientId { get; set; }
    public string ClientName { get; set; } = string.Empty;
    public string ClientTradeName { get; set; } = string.Empty;
    public string ClientCnpj { get; set; } = string.Empty;
    public string ClientCity { get; set; } = string.Empty;
    public string ClientState { get; set; } = string.Empty;
    public string ContactName { get; set; } = string.Empty;
    public Guid UserId { get; set; }
    public string UserName { get; set; } = string.Empty;
    public ProposalStatus Status { get; set; }
    public ProposalStage Stage { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public DateTime? ApprovedAt { get; set; }
    public DateTime? DecidedAt { get; set; }
    public int ItemsCount { get; set; }
    public int TotalEquipmentQuantity { get; set; }
    public int TotalSampleQuantity { get; set; }
    public decimal EngineerHours { get; set; }
    public decimal TechnicianHours { get; set; }
    public int MaxDeadlineDays { get; set; }
    public DateTime? ExpectedDeliveryAt { get; set; }
    /// <summary>Dias desde a emissão (abertas) ou até a aprovação/reprovação.</summary>
    public int AgeDays { get; set; }
    [Money]
    public decimal? TotalPrice { get; set; }
}

public class ProposalListTotalsDto
{
    public int Count { get; set; }
    public int Issued { get; set; }
    public int Approved { get; set; }
    public int Rejected { get; set; }
    public int TotalEquipmentQuantity { get; set; }
    public int TotalSampleQuantity { get; set; }
    public decimal EngineerHours { get; set; }
    public decimal TechnicianHours { get; set; }
    [Money]
    public decimal? TotalPrice { get; set; }
    [Money]
    public decimal? ApprovedPrice { get; set; }
}

public class ProposalListResponseDto
{
    public List<ProposalListItemDto> Items { get; set; } = new();
    public int Page { get; set; }
    public int PageSize { get; set; }
    public int TotalCount { get; set; }
    public int TotalPages { get; set; }
    /// <summary>Totais de TODAS as linhas que passam no filtro (não só da página).</summary>
    public ProposalListTotalsDto Totals { get; set; } = new();
}
