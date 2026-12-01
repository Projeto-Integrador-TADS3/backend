namespace DTOs;

using System.Text.Json.Serialization;
using Models.Enums;

public class ProposalItemRequest
{
    public Guid EquipmentId { get; set; }
    public Guid TechnologyId { get; set; }
    public int EquipmentQuantity { get; set; } = 1;
    public int SampleQuantity { get; set; }
    public List<Guid> ServiceIds { get; set; } = new();
}

public class ProposalCertificationBodyRequest
{
    public Guid Id { get; set; }
    public string? ContactName { get; set; }
    public string? ContactEmail { get; set; }
    public string? ContactPhone { get; set; }
    public string? Reference { get; set; }
}

/// <summary>
/// Na revisão, campo ausente herda o valor da revisão atual.
/// <c>certificationBody: null</c> remove o organismo.
/// <c>documentOverride</c> ajusta textos e cláusulas do documento só desta proposta: ausente = sem ajuste (na revisão,
/// herda o da revisão atual); presente = substitui (objeto vazio ou igual ao modelo = sem ajuste).
/// </summary>
public class CreateProposalRequest
{
    private ProposalCertificationBodyRequest? _certificationBody;

    public Guid? ClientId { get; set; }
    public Guid? UserId { get; set; }
    public Guid? ContactId { get; set; }
    public string? Notes { get; set; }
    public string? RevisionReason { get; set; }
    public List<ProposalItemRequest> Items { get; set; } = new();

    public Guid? LaboratoryId { get; set; }
    public DateOnly? RequestedAt { get; set; }
    public ProposalLanguage? Language { get; set; }
    public ProposalLanguage? ResultLanguage { get; set; }
    public List<DeliverableType>? Deliverables { get; set; }
    public DiscountType? DiscountType { get; set; }
    public decimal? DiscountValue { get; set; }
    public PaymentMethod? PaymentMethod { get; set; }
    public int? Installments { get; set; }
    public string? PaymentNotes { get; set; }

    public SaveProposalDocumentOverrideRequest? DocumentOverride { get; set; }

    public ProposalCertificationBodyRequest? CertificationBody
    {
        get => _certificationBody;
        set
        {
            _certificationBody = value;
            CertificationBodySpecified = true;
        }
    }

    [JsonIgnore]
    public bool CertificationBodySpecified { get; private set; }
}
