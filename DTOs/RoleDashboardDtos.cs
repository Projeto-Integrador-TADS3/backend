namespace DTOs;

using Utils;

using Models.Enums;

// ---------------------------------------------------------------------------
// Painel COMERCIAL (Comercial e Admin). Pode conter valores.
// ---------------------------------------------------------------------------

public class CommercialDashboardDto
{
    public DashboardPeriodDto Period { get; set; } = new();
    public CommercialKpisDto Kpis { get; set; } = new();
    /// <summary>Comparação com o período anterior de mesmo tamanho (null sem filtro de data).</summary>
    public CommercialKpisDto? PreviousKpis { get; set; }
    public List<CommercialMonthDto> Monthly { get; set; } = new();
    public List<CountItemDto> ByStatus { get; set; } = new();
    public List<CountItemDto> ByStage { get; set; } = new();
    public List<CommercialClientDto> TopClients { get; set; } = new();
    public List<CommercialEquipmentDto> TopEquipments { get; set; } = new();
    /// <summary>Emitidas ainda sem resposta, mais antigas primeiro.</summary>
    public List<FollowUpDto> FollowUps { get; set; } = new();
    /// <summary>Desempenho por responsável. Só para Admin (null para Comercial).</summary>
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
    /// <summary>Aprovadas / (aprovadas + reprovadas), em %.</summary>
    [NotMoney]
    public decimal ConversionRate { get; set; }
    [Money]
    public decimal TotalValue { get; set; }
    [Money]
    public decimal ApprovedValue { get; set; }
    /// <summary>Valor das emitidas ainda em aberto.</summary>
    [Money]
    public decimal PipelineValue { get; set; }
    [Money]
    public decimal RejectedValue { get; set; }
    [Money]
    public decimal AverageTicket { get; set; }
    public decimal AverageDaysToDecision { get; set; }
    public int ActiveClients { get; set; }
    public int TotalEquipmentQuantity { get; set; }
}

public class CommercialMonthDto
{
    public string Month { get; set; } = string.Empty; // yyyy-MM
    public string Label { get; set; } = string.Empty; // MM/yyyy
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

// ---------------------------------------------------------------------------
// Painel de ENGENHARIA (Engenheiro e Admin). NUNCA contém valores.
// ---------------------------------------------------------------------------

public class EngineeringDashboardDto
{
    public DashboardPeriodDto Period { get; set; } = new();
    public EngineeringKpisDto Kpis { get; set; } = new();
    /// <summary>Aprovadas por etapa (fila de execução).</summary>
    public List<CountItemDto> ByStage { get; set; } = new();
    /// <summary>Horas e quantidades aprovadas por mês de aprovação.</summary>
    public List<EngineeringMonthDto> Monthly { get; set; } = new();
    /// <summary>Aprovadas ainda não concluídas, por entrega prevista.</summary>
    public List<ExecutionQueueItemDto> Queue { get; set; } = new();
    public List<EngineeringEquipmentDto> TopEquipments { get; set; } = new();
    public List<EngineeringTechnologyDto> Technologies { get; set; } = new();
    public EngineeringCatalogHealthDto Catalog { get; set; } = new();
}

public class EngineeringKpisDto
{
    /// <summary>Aprovadas e não concluídas (independe do período).</summary>
    public int OpenExecution { get; set; }
    public int AwaitingStart { get; set; }
    public int InExecution { get; set; }
    public int Overdue { get; set; }
    public int DueNext7Days { get; set; }
    /// <summary>Concluídas entre as aprovadas no período.</summary>
    public int CompletedInPeriod { get; set; }
    public int ApprovedInPeriod { get; set; }
    public decimal OpenEngineerHours { get; set; }
    public decimal OpenTechnicianHours { get; set; }
    public int OpenEquipmentQuantity { get; set; }
    public int OpenSampleQuantity { get; set; }
    /// <summary>Propostas emitidas aguardando análise técnica (etapa Em análise).</summary>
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
    /// <summary>Negativo = atrasada.</summary>
    public int? DaysRemaining { get; set; }
    public int ItemsCount { get; set; }
    public int EquipmentQuantity { get; set; }
    public int SampleQuantity { get; set; }
    public decimal EngineerHours { get; set; }
    public decimal TechnicianHours { get; set; }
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
    public int CriticalAnalyses { get; set; }
    /// <summary>Análises sem horas de engenheiro nem de técnico.</summary>
    public List<CatalogIssueDto> AnalysesWithoutHours { get; set; } = new();
    /// <summary>Equipamentos ativos sem nenhum serviço cadastrado.</summary>
    public List<CatalogIssueDto> EquipmentsWithoutServices { get; set; } = new();
}

public class CatalogIssueDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
}
