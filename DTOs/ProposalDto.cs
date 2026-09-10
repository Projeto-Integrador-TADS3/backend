using System.Collections.Generic;
using Models.Enums;

namespace DTOs;

public class ProposalServiceDto
{
    public Guid ServiceId { get; set; }
    public decimal PriceAtTime { get; set; }
    public decimal BasePriceAtTime { get; set; }
    public decimal FinancialPriceAtTime { get; set; }
    public decimal CommercialPriceAtTime { get; set; }
    public decimal CommercialWeightAtTime { get; set; }
}

public class ProposalDto
{
    public Guid Id { get; set; }
    public Guid ClientId { get; set; }
    public string Code { get; set; } = string.Empty;
    public Guid UserId { get; set; }
    public ProposalStatus Status { get; set; }
    public ProposalStage Stage { get; set; }
    public decimal TotalPrice { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public DateTime? ApprovedAt { get; set; }
    public List<ProposalServiceDto> Items { get; set; } = new List<ProposalServiceDto>();
}
