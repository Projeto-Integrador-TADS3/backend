namespace Models;

public class ManufacturerModel : BaseModel, IVersionedEntity
{
    public string Name { get; private set; } = string.Empty;
    public int Version { get; private set; } = 1;

    public ICollection<EquipmentModel> Equipments { get; private set; } = new List<EquipmentModel>();

    public ICollection<ManufacturerModelEntry> ModelEntries { get; private set; } = new List<ManufacturerModelEntry>();

    public ManufacturerModel(string name)
    {
        SetName(name);
    }

    private ManufacturerModel()
    {
    }

    public void UpdateName(string name)
    {
        SetName(name);
        Touch();
    }

    public void IncrementVersion() => Version++;

    public object BuildVersionSnapshot() => new { Id, Version, Name };

    private void SetName(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("Nome é obrigatório.");
        }

        Name = name.Trim();
    }
}