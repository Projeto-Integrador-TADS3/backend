using Utils;
using System.Text.Json.Serialization;

namespace DTOs;

public class DashboardSummaryDto
{
    public int TotalProposals { get; set; }
    public int IssuedProposals { get; set; }
    public int ApprovedProposals { get; set; }
    public int RejectedProposals { get; set; }
    [Money]
    public decimal? TotalRevenue { get; set; }
    [Money]
    public decimal? ApprovedRevenue { get; set; }
    [Money]
    public decimal? AverageTicket { get; set; }
    public int TotalClients { get; set; }
    public int TotalServices { get; set; }
    public int InternalServices { get; set; }
    public int ExternalServices { get; set; }
    public int TotalEquipments { get; set; }
    public int ActiveEquipments { get; set; }
    public IEnumerable<DashboardStatusItemDto> StatusBreakdown { get; set; } = [];
    public IEnumerable<DashboardMonthItemDto> MonthlyRevenue { get; set; } = [];
    public IEnumerable<DashboardManufacturerItemDto> EquipmentsByManufacturer { get; set; } = [];
    public IEnumerable<DashboardRecentProposalDto> RecentProposals { get; set; } = [];
}

public class DashboardStatusItemDto
{
    public int Status { get; set; }
    public string Label { get; set; } = string.Empty;
    public int Count { get; set; }
    [Money]
    public decimal? Revenue { get; set; }
}

public class DashboardMonthItemDto
{
    public string Month { get; set; } = string.Empty;
    public int Count { get; set; }
    [Money]
    public decimal? Revenue { get; set; }
}

public class DashboardManufacturerItemDto
{
    public Guid ManufacturerId { get; set; }
    public string ManufacturerName { get; set; } = string.Empty;
    public int TotalEquipments { get; set; }
    public int ActiveEquipments { get; set; }
}

public class DashboardRecentProposalDto
{
    public Guid Id { get; set; }
    public Guid ClientId { get; set; }
    public string ClientName { get; set; } = string.Empty;
    public Guid UserId { get; set; }
    public string UserName { get; set; } = string.Empty;
    public int Status { get; set; }
    [Money]
    public decimal? TotalPrice { get; set; }
    [Money]
    public decimal? FinalPrice { get; set; }
    public DateTime CreatedAt { get; set; }
    public int ItemsCount { get; set; }
    public string Code { get; set; } = string.Empty;
}
