namespace Models;

public class EquipmentTechnologyModel : BaseModel
{
    public Guid EquipmentId { get; private set; }
    public EquipmentModel? Equipment { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public string Description { get; private set; } = string.Empty;

    public EquipmentTechnologyModel(Guid equipmentId, string name, string? description)
    {
        if (equipmentId == Guid.Empty)
        {
            throw new ArgumentException("Equipamento é obrigatório.");
        }

        EquipmentId = equipmentId;
        UpdateDetails(name, description);
    }

    private EquipmentTechnologyModel()
    {
    }

    public void UpdateDetails(string name, string? description)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("Nome da tecnologia é obrigatório.");
        }

        var normalized = name.Trim();
        if (normalized.Length > 120)
        {
            throw new ArgumentException("Nome da tecnologia não pode exceder 120 caracteres.");
        }

        Name = normalized;
        Description = (description ?? string.Empty).Trim();
        Touch();
    }
}
