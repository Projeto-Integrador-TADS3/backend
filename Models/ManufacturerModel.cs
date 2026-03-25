namespace Models;

public class ManufacturerModel : BaseModel
{
    public string Name { get; private set; } = string.Empty;

    public ICollection<EquipmentModel> Equipments { get; private set; } = new List<EquipmentModel>();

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

    private void SetName(string name)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        Name = name.Trim();
    }
}