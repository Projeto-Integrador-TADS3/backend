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
    public Guid? ClientId { get; set; }
    public Guid? UserId { get; set; }
    public Guid? ContactId { get; set; }
    public string? Notes { get; set; }
    public string? RevisionReason { get; set; }
    public List<ProposalItemRequest> Items { get; set; } = new();
}
