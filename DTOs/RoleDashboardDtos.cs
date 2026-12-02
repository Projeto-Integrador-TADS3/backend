namespace DTOs;

using Utils;

using Models.Enums;

public class CommercialDashboardDto
{
    public DashboardPeriodDto Period { get; set; } = new();
    public CommercialKpisDto Kpis { get; set; } = new();
    public CommercialKpisDto? PreviousKpis { get; set; }
    public List<CommercialMonthDto> Monthly { get; set; } = new();
    public List<CountItemDto> ByStatus { get; set; } = new();
    public List<CountItemDto> ByStage { get; set; } = new();
    public List<CommercialClientDto> TopClients { get; set; } = new();
    public List<CommercialEquipmentDto> TopEquipments { get; set; } = new();
    public List<FollowUpDto> FollowUps { get; set; } = new();
    public List<CommercialUserDto>? ByUser { get; set; }
}

public class DashboardPeriodDto
{
    public DateTime? From { get; set; }
    public DateTime? To { get; set; }
    public string Label { get; set; } = string.Empty;
}

public class CommercialKpisDto
{
    public int TotalProposals { get; set; }
    public int Issued { get; set; }
    public int Approved { get; set; }
    public int Rejected { get; set; }
    [NotMoney]
    public decimal ConversionRate { get; set; }
    [Money]
    public decimal TotalValue { get; set; }
    [Money]
    public decimal ApprovedValue { get; set; }
    [Money]
    public decimal PipelineValue { get; set; }
    [Money]
    public decimal RejectedValue { get; set; }
    [Money]
    public decimal AverageTicket { get; set; }
    public decimal AverageDaysToDecision { get; set; }
    /// <summary>Média de dias entre a solicitação e a emissão; null sem data de solicitação no período.</summary>
    public decimal? AverageResponseDays { get; set; }
    public int ActiveClients { get; set; }
    public int TotalEquipmentQuantity { get; set; }
}

public class CommercialMonthDto
{
    public string Month { get; set; } = string.Empty;
    public string Label { get; set; } = string.Empty;
    public int Issued { get; set; }
    public int Approved { get; set; }
    public int Rejected { get; set; }
    [Money]
    public decimal IssuedValue { get; set; }
    [Money]
    public decimal ApprovedValue { get; set; }
}

public class CountItemDto
{
    public int Key { get; set; }
    public string Label { get; set; } = string.Empty;
    public int Count { get; set; }
}

public class CommercialClientDto
{
    public Guid ClientId { get; set; }
    public string ClientName { get; set; } = string.Empty;
    public int Proposals { get; set; }
    public int Approved { get; set; }
    [NotMoney]
    public decimal ConversionRate { get; set; }
    [Money]
    public decimal TotalValue { get; set; }
    [Money]
    public decimal ApprovedValue { get; set; }
    public DateTime? LastProposalAt { get; set; }
}

public class CommercialEquipmentDto
{
    public Guid EquipmentId { get; set; }
    public string EquipmentName { get; set; } = string.Empty;
    public string ManufacturerName { get; set; } = string.Empty;
    public int Proposals { get; set; }
    public int Quantity { get; set; }
    [Money]
    public decimal TotalValue { get; set; }
}

public class FollowUpDto
{
    public Guid Id { get; set; }
    public string DisplayCode { get; set; } = string.Empty;
    public Guid ClientId { get; set; }
    public string ClientName { get; set; } = string.Empty;
    public string ContactName { get; set; } = string.Empty;
    public string UserName { get; set; } = string.Empty;
    public ProposalStage Stage { get; set; }
    public DateTime CreatedAt { get; set; }
    public int DaysOpen { get; set; }
    [Money]
    public decimal TotalPrice { get; set; }
    [Money]
    public decimal FinalPrice { get; set; }
}

public class CommercialUserDto
{
    public Guid UserId { get; set; }
    public string UserName { get; set; } = string.Empty;
    public int Proposals { get; set; }
    public int Approved { get; set; }
    public int Rejected { get; set; }
    [NotMoney]
    public decimal ConversionRate { get; set; }
    [Money]
    public decimal TotalValue { get; set; }
    [Money]
    public decimal ApprovedValue { get; set; }
}

public class EngineeringDashboardDto
{
    public DashboardPeriodDto Period { get; set; } = new();
    public EngineeringKpisDto Kpis { get; set; } = new();
    public List<CountItemDto> ByStage { get; set; } = new();
    public List<EngineeringMonthDto> Monthly { get; set; } = new();
    public List<ExecutionQueueItemDto> Queue { get; set; } = new();
    public List<EngineeringEquipmentDto> TopEquipments { get; set; } = new();
    public List<EngineeringTechnologyDto> Technologies { get; set; } = new();
    public EngineeringCatalogHealthDto Catalog { get; set; } = new();
}

public class EngineeringKpisDto
{
    public int OpenExecution { get; set; }
    public int AwaitingStart { get; set; }
    public int InExecution { get; set; }
    public int Overdue { get; set; }
    public int DueNext7Days { get; set; }
    public int CompletedInPeriod { get; set; }
    public int ApprovedInPeriod { get; set; }
    public decimal OpenEngineerHours { get; set; }
    public decimal OpenTechnicianHours { get; set; }
    public int OpenEquipmentQuantity { get; set; }
    public int OpenSampleQuantity { get; set; }
    public int PendingTechnicalAnalysis { get; set; }
}

public class EngineeringMonthDto
{
    public string Month { get; set; } = string.Empty;
    public string Label { get; set; } = string.Empty;
    public int Approved { get; set; }
    public decimal EngineerHours { get; set; }
    public decimal TechnicianHours { get; set; }
    public int EquipmentQuantity { get; set; }
    public int SampleQuantity { get; set; }
}

public class ExecutionQueueItemDto
{
    public Guid Id { get; set; }
    public string DisplayCode { get; set; } = string.Empty;
    public Guid ClientId { get; set; }
    public string ClientName { get; set; } = string.Empty;
    public ProposalStage Stage { get; set; }
    public DateTime? ApprovedAt { get; set; }
    public DateTime? ExpectedDeliveryAt { get; set; }
    public int? DaysRemaining { get; set; }
    public int ItemsCount { get; set; }
    public int EquipmentQuantity { get; set; }
    public int SampleQuantity { get; set; }
    public decimal EngineerHours { get; set; }
    public decimal TechnicianHours { get; set; }
    public List<DeliverableType> Deliverables { get; set; } = new();
}

public class EngineeringEquipmentDto
{
    public Guid EquipmentId { get; set; }
    public string EquipmentName { get; set; } = string.Empty;
    public string ManufacturerName { get; set; } = string.Empty;
    public int Proposals { get; set; }
    public int Quantity { get; set; }
    public int Samples { get; set; }
}

public class EngineeringTechnologyDto
{
    public string TechnologyName { get; set; } = string.Empty;
    public int Items { get; set; }
    public int Quantity { get; set; }
}

public class EngineeringCatalogHealthDto
{
    public int ActiveEquipments { get; set; }
    public int InactiveEquipments { get; set; }
    public int Services { get; set; }
    /// <summary>Serviços sem horas de engenheiro e de técnico definidas.</summary>
    public List<CatalogIssueDto> ServicesWithoutHours { get; set; } = new();
    public List<CatalogIssueDto> EquipmentsWithoutServices { get; set; } = new();
}

public class CatalogIssueDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
}
