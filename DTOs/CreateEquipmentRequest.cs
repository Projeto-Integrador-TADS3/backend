namespace DTOs;

public class EquipmentTechnologyRequest
{
    public Guid? Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
}

public class CreateEquipmentRequest
{
    public string Name { get; set; } = string.Empty;
    public Guid ManufacturerId { get; set; }
    public string Model { get; set; } = string.Empty;
    public string Requirement { get; set; } = string.Empty;
    public string? Scope { get; set; }
    public Guid CriticalAnalysisId { get; set; }
    public bool IsActive { get; set; } = true;
    public List<EquipmentTechnologyRequest> Technologies { get; set; } = new();
}
