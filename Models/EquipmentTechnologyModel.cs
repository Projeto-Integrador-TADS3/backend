namespace Models;

/// <summary>Tecnologia atendida por um equipamento, com o escopo daquela tecnologia.</summary>
public class EquipmentTechnologyModel : BaseModel
{
    public Guid EquipmentId { get; private set; }
    public EquipmentModel? Equipment { get; private set; }
    public Guid? TechnologyId { get; private set; }
    public TechnologyModel? Technology { get; private set; }
    /// <summary>Nome da tecnologia (cópia do catálogo, mantida para leitura rápida e histórico).</summary>
    public string Name { get; private set; } = string.Empty;
    /// <summary>Escopo da tecnologia neste equipamento (texto rico).</summary>
    public string Description { get; private set; } = string.Empty;

    public EquipmentTechnologyModel(Guid equipmentId, TechnologyModel technology, string? scope)
    {
        if (equipmentId == Guid.Empty)
        {
            throw new ArgumentException("Equipamento é obrigatório.");
        }

        ArgumentNullException.ThrowIfNull(technology);
        EquipmentId = equipmentId;
        UpdateDetails(technology, scope);
    }

    private EquipmentTechnologyModel()
    {
    }

    public void UpdateDetails(TechnologyModel technology, string? scope)
    {
        ArgumentNullException.ThrowIfNull(technology);
        TechnologyId = technology.Id;
        Technology = technology;
        Name = TechnologyModel.Normalize(technology.Name);
        Description = (scope ?? string.Empty).Trim();
        Touch();
    }
}
