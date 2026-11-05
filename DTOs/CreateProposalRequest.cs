namespace DTOs;

public class ProposalItemRequest
{
    public Guid EquipmentId { get; set; }
    public Guid TechnologyId { get; set; }
    public int EquipmentQuantity { get; set; } = 1;
    public int SampleQuantity { get; set; }
    public List<Guid> ServiceIds { get; set; } = new();
}

public class CreateProposalRequest
{
    /// <summary>Obrigatório na criação; na revisão, padrão é o cliente da revisão atual.</summary>
    public Guid? ClientId { get; set; }
    public Guid? UserId { get; set; }
    public Guid? ContactId { get; set; }
    public string? Notes { get; set; }
    /// <summary>Usado apenas em POST /api/proposals/{id}/revisions.</summary>
    public string? RevisionReason { get; set; }
    public List<ProposalItemRequest> Items { get; set; } = new();
}
