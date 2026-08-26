namespace Models;

using Models.Enums;

public class ServiceModel : BaseModel
{
    public Guid EquipmentId { get; private set; }
    public EquipmentModel? Equipment { get; private set; }
    public string Description { get; private set; } = string.Empty;
    public decimal Price { get; private set; }
    public int DeadlineDays { get; private set; }
    public ServiceType Type { get; private set; }

    public ICollection<ProposalServiceModel> ProposalServices { get; private set; } = new List<ProposalServiceModel>();

    public ServiceModel(Guid equipmentId, string description, decimal price, int deadlineDays, ServiceType type)
    {
        SetEquipmentId(equipmentId);
        SetDescription(description);
        SetPrice(price);
        SetDeadlineDays(deadlineDays);
        SetType(type);
    }

    private ServiceModel()
    {
    }

    public void UpdateDetails(string description, decimal price, int deadlineDays, ServiceType type)
    {
        SetDescription(description);
        SetPrice(price);
        SetDeadlineDays(deadlineDays);
        SetType(type);
        Touch();
    }

    public void UpdateEquipment(Guid equipmentId)
    {
        SetEquipmentId(equipmentId);
        Touch();
    }

    private void SetEquipmentId(Guid equipmentId)
    {
        if (equipmentId == Guid.Empty)
        {
            throw new ArgumentException("Equipamento é obrigatório.");
        }

        EquipmentId = equipmentId;
    }

    private void SetDescription(string description)
    {
        if (string.IsNullOrWhiteSpace(description))
        {
            throw new ArgumentException("Descrição é obrigatória.");
        }

        Description = description.Trim();
    }

    private void SetPrice(decimal price)
    {
        if (price < 0m)
        {
            throw new ArgumentException("Preço não pode ser negativo.");
        }

        Price = price;
    }

    private void SetDeadlineDays(int deadlineDays)
    {
        if (deadlineDays < 0)
        {
            throw new ArgumentException("Prazo não pode ser negativo.");
        }

        DeadlineDays = deadlineDays;
    }

    private void SetType(ServiceType type)
    {
        if (!Enum.IsDefined(typeof(ServiceType), type))
        {
            throw new ArgumentException("Tipo de serviço inválido.");
        }

        Type = type;
    }
}