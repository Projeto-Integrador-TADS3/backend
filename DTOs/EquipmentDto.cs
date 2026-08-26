namespace DTOs;

public class EquipmentDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public Guid ManufacturerId { get; set; }
    public string Model { get; set; } = string.Empty;
    public string Technology { get; set; } = string.Empty;
    public string Requirement { get; set; } = string.Empty;
    public string Scope { get; set; } = string.Empty;
    public string CriticalAnalysis { get; set; } = string.Empty;
    public bool IsActive { get; set; }
    public List<EquipmentPhotoDto> Photos { get; set; } = new();
}
