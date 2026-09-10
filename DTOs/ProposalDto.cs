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
    public string ClientName { get; set; } = string.Empty;
    public Guid UserId { get; set; }
    public string UserName { get; set; } = string.Empty;
    public ProposalStatus Status { get; set; }
    public decimal TotalPrice { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public int ItemsCount { get; set; }
    public List<ProposalServiceDto> Items { get; set; } = new List<ProposalServiceDto>();
}

public class PaginatedProposalDto
{
    public IEnumerable<ProposalDto> Items { get; set; } = [];
    public int Page { get; set; }
    public int Limit { get; set; }
    public int TotalItems { get; set; }
    public int TotalPages { get; set; }
}
