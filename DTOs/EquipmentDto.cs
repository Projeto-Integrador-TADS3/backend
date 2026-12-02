namespace DTOs;

using Models.Enums;

public class EquipmentTechnologyDto
{
    public Guid Id { get; set; }
    public Guid? TechnologyId { get; set; }
    public string Name { get; set; } = string.Empty;
    /// <summary>Escopo da tecnologia neste equipamento.</summary>
    public string Scope { get; set; } = string.Empty;
}

public class EquipmentDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public Guid ManufacturerId { get; set; }
    public string ManufacturerName { get; set; } = string.Empty;
    public string Model { get; set; } = string.Empty;
    public Guid? ManufacturerModelId { get; set; }
    public EquipmentType Type { get; set; }
    public bool IsAccredited { get; set; }
    public Guid? SourceEquipmentId { get; set; }
    public bool IsActive { get; set; }
    public List<EquipmentTechnologyDto> Technologies { get; set; } = new();
    public int Version { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public List<EquipmentPhotoDto> Photos { get; set; } = new();
}

public class TechnologyDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
}

public class CreateTechnologyRequest
{
    public string Name { get; set; } = string.Empty;
}
