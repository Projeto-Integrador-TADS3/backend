namespace DTOs;

using Models.Enums;

public class EquipmentTechnologyRequest
{
    /// <summary>Tecnologia do catálogo. Sem id, a tecnologia é procurada pelo nome e criada se não existir.</summary>
    public Guid? TechnologyId { get; set; }
    public string Name { get; set; } = string.Empty;
    /// <summary>Escopo da tecnologia neste equipamento (texto rico).</summary>
    public string? Scope { get; set; }
}

public class CreateEquipmentRequest
{
    public string Name { get; set; } = string.Empty;
    public Guid ManufacturerId { get; set; }
    /// <summary>Nome do modelo. Se ainda não existir para o fabricante, é criado.</summary>
    public string Model { get; set; } = string.Empty;
    public EquipmentType Type { get; set; } = EquipmentType.Ensaio;
    public bool IsAccredited { get; set; }
    public bool IsActive { get; set; } = true;
    public List<EquipmentTechnologyRequest> Technologies { get; set; } = new();
}
