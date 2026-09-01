using System.Collections.Generic;
using Models.Enums;

namespace DTOs;

public class ProposalServiceDto
{
    public Guid ServiceId { get; set; }
    public decimal PriceAtTime { get; set; }
}

public class ProposalDto
{
    public Guid Id { get; set; }
    public Guid ClientId { get; set; }
    public Guid UserId { get; set; }
    public ProposalStatus Status { get; set; }
    public ProposalStage Stage { get; set; }
    public decimal TotalPrice { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public List<ProposalServiceDto> Items { get; set; } = new List<ProposalServiceDto>();
}
