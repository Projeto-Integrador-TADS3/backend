namespace DTOs;

public class EquipmentTechnologyDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
}

public class EquipmentDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public Guid ManufacturerId { get; set; }
    public string ManufacturerName { get; set; } = string.Empty;
    public string Model { get; set; } = string.Empty;
    public string Requirement { get; set; } = string.Empty;
    public string Scope { get; set; } = string.Empty;
    public Guid CriticalAnalysisId { get; set; }
    public bool IsActive { get; set; }
    public List<EquipmentTechnologyDto> Technologies { get; set; } = new();
    public int Version { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public List<EquipmentPhotoDto> Photos { get; set; } = new();
}
