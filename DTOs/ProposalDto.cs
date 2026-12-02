using Utils;
using System.Text.Json.Serialization;
using Models.Enums;

namespace DTOs;

public class ProposalRoleHourDto
{
    public string Role { get; set; } = string.Empty;
    public decimal Hours { get; set; }
    [Money]
    public decimal? HourlyRate { get; set; }
    [Money]
    public decimal? BasePrice { get; set; }
}

public class ProposalItemServiceDto
{
    public Guid Id { get; set; }
    public Guid ServiceId { get; set; }
    public int ServiceVersion { get; set; }
    public string Description { get; set; } = string.Empty;
    public ServiceType Type { get; set; }
    /// <summary>Classificação NATEL do serviço no momento da proposta; null = sem selo.</summary>
    public ServiceClassification? Classification { get; set; }
    public int DeadlineDays { get; set; }
    [Money]
    public decimal? UnitPrice { get; set; }
    [Money]
    public decimal? LineTotal { get; set; }
    [Money]
    public decimal? BasePriceAtTime { get; set; }
    [Money]
    public decimal? FinancialPriceAtTime { get; set; }
    [Money]
    public decimal? CommercialPriceAtTime { get; set; }
    [Money]
    public decimal? CommercialWeightAtTime { get; set; }
    public List<ProposalRoleHourDto> RoleHours { get; set; } = new();
}

public class ProposalItemDto
{
    public Guid Id { get; set; }
    public int Order { get; set; }
    public Guid EquipmentId { get; set; }
    public int EquipmentVersion { get; set; }
    public string EquipmentName { get; set; } = string.Empty;
    public string EquipmentModel { get; set; } = string.Empty;
    public string ManufacturerName { get; set; } = string.Empty;
    public string Requirement { get; set; } = string.Empty;
    public string Scope { get; set; } = string.Empty;
    public Guid TechnologyId { get; set; }
    public string TechnologyName { get; set; } = string.Empty;
    public string TechnologyDescription { get; set; } = string.Empty;
    public Guid CriticalAnalysisId { get; set; }
    public int CriticalAnalysisVersion { get; set; }
    public string CriticalAnalysisTitle { get; set; } = string.Empty;
    public string CriticalAnalysisContent { get; set; } = string.Empty;
    public decimal EngineerHours { get; set; }
    public decimal TechnicianHours { get; set; }
    public int EquipmentQuantity { get; set; }
    public int SampleQuantity { get; set; }
    [Money]
    public decimal? Subtotal { get; set; }
    public List<ProposalItemServiceDto> Services { get; set; } = new();
}

public class ProposalContactSnapshotDto
{
    public Guid? Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;
}

public class ProposalClientSnapshotDto
{
    public string Name { get; set; } = string.Empty;
    public string TradeName { get; set; } = string.Empty;
    public string Cnpj { get; set; } = string.Empty;
    public string StateRegistration { get; set; } = string.Empty;
    public string MunicipalRegistration { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string FullAddress { get; set; } = string.Empty;
    public string City { get; set; } = string.Empty;
    public string State { get; set; } = string.Empty;
    public int ClientVersion { get; set; }
    public ProposalContactSnapshotDto? Contact { get; set; }
}

public class ProposalCertificationBodyDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public CertificationBodyType Type { get; set; }
    public string ContactName { get; set; } = string.Empty;
    public string ContactEmail { get; set; } = string.Empty;
    public string ContactPhone { get; set; } = string.Empty;
    public string Reference { get; set; } = string.Empty;
}

public class ProposalEventDto
{
    public Guid Id { get; set; }
    public string Type { get; set; } = string.Empty;
    public string? FromValue { get; set; }
    public string? ToValue { get; set; }
    public string UserName { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
}

public class ProposalDto
{
    public Guid Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public int Revision { get; set; }
    public string DisplayCode { get; set; } = string.Empty;
    public bool IsCurrentRevision { get; set; }
    public Guid? PreviousRevisionId { get; set; }
    public Guid? SupersededByProposalId { get; set; }
    public DateTime? SupersededAt { get; set; }
    public string RevisionReason { get; set; } = string.Empty;
    public Guid ClientId { get; set; }
    public Guid UserId { get; set; }
    public string UserName { get; set; } = string.Empty;
    public ProposalStatus Status { get; set; }
    public ProposalStage Stage { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public DateTime? ApprovedAt { get; set; }
    public DateTime? DecidedAt { get; set; }
    public int MaxDeadlineDays { get; set; }
    public DateTime? ExpectedDeliveryAt { get; set; }
    public string Notes { get; set; } = string.Empty;
    public ProposalClientSnapshotDto Client { get; set; } = new();
    [Money]
    public decimal? TotalPrice { get; set; }
    public int TotalEquipmentQuantity { get; set; }
    public int TotalSampleQuantity { get; set; }

    public Guid? LaboratoryId { get; set; }
    public string LaboratoryName { get; set; } = string.Empty;
    public DateOnly? RequestedAt { get; set; }
    public int? ResponseDays { get; set; }
    public ProposalLanguage Language { get; set; }
    public ProposalLanguage ResultLanguage { get; set; }
    public ProposalCertificationBodyDto? CertificationBody { get; set; }
    public List<DeliverableType> Deliverables { get; set; } = new();
    /// <summary>Selo NATEL derivado da classificação dos serviços.</summary>
    public NatelSealDto Natel { get; set; } = new();

    [Money]
    public decimal? InternalValue { get; set; }
    [Money]
    public decimal? SubcontractedValue { get; set; }
    [Money]
    public DiscountType? DiscountType { get; set; }
    [Money]
    public decimal? DiscountValue { get; set; }
    [Money]
    public decimal? DiscountAmount { get; set; }
    [Money]
    public decimal? FinalPrice { get; set; }
    [Money]
    public PaymentMethod? PaymentMethod { get; set; }
    [Money]
    public int? Installments { get; set; }
    [Money]
    public string? PaymentNotes { get; set; }
    [Money]
    public string? PaymentTermsText { get; set; }

    public List<ProposalItemDto> Items { get; set; } = new();
    public List<ProposalEventDto> Events { get; set; } = new();
    public ProposalEditLockDto? EditLock { get; set; }
}

public class ProposalRevisionSummaryDto
{
    public Guid Id { get; set; }
    public int Revision { get; set; }
    public string DisplayCode { get; set; } = string.Empty;
    public ProposalStatus Status { get; set; }
    public ProposalStage Stage { get; set; }
    public bool IsCurrentRevision { get; set; }
    public string RevisionReason { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public string UserName { get; set; } = string.Empty;
    public DateTime? SupersededAt { get; set; }
    [Money]
    public decimal? TotalPrice { get; set; }
    [Money]
    public decimal? FinalPrice { get; set; }
}
