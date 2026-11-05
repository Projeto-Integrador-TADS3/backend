namespace DTOs;

using Models.Enums;
using Utils;

/// <summary>
/// Visão do CLIENTE (link público). Mostra os valores da proposta dele, mas nunca a
/// composição interna de custo (horas por cargo, valor-hora, preço financeiro/comercial,
/// peso), nem a análise crítica e as horas internas.
/// </summary>
[ClientFacing]
public class PublicProposalDto
{
    public string DisplayCode { get; set; } = string.Empty;
    public bool IsCurrentRevision { get; set; }
    public ProposalStatus Status { get; set; }
    public ProposalStage Stage { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? ApprovedAt { get; set; }
    public DateTime LinkExpiresAt { get; set; }
    public bool CanDecide { get; set; }
    public string IssuedBy { get; set; } = string.Empty;
    public string Notes { get; set; } = string.Empty;
    public ProposalClientSnapshotDto Client { get; set; } = new();
    public decimal TotalPrice { get; set; }
    public int TotalEquipmentQuantity { get; set; }
    public int TotalSampleQuantity { get; set; }
    public List<PublicProposalItemDto> Items { get; set; } = new();
}

[ClientFacing]
public class PublicProposalItemDto
{
    public string EquipmentName { get; set; } = string.Empty;
    public string EquipmentModel { get; set; } = string.Empty;
    public string ManufacturerName { get; set; } = string.Empty;
    public string Requirement { get; set; } = string.Empty;
    public string Scope { get; set; } = string.Empty;
    public string TechnologyName { get; set; } = string.Empty;
    public string TechnologyDescription { get; set; } = string.Empty;
    public int EquipmentQuantity { get; set; }
    public int SampleQuantity { get; set; }
    public decimal Subtotal { get; set; }
    public List<PublicProposalServiceDto> Services { get; set; } = new();
}

[ClientFacing]
public class PublicProposalServiceDto
{
    public string Description { get; set; } = string.Empty;
    public int DeadlineDays { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal LineTotal { get; set; }
}

public class PublicDecisionRequest
{
    /// <summary>Nome de quem decide do lado do cliente (vai para a linha do tempo).</summary>
    public string? DecidedBy { get; set; }
}

public class ProposalShareLinkDto
{
    public string Token { get; set; } = string.Empty;
    public DateTime ExpiresAt { get; set; }
}
