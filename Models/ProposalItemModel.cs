namespace Models;

public class ProposalItemModel : BaseModel
{
    public Guid ProposalId { get; private set; }
    public ProposalModel? Proposal { get; private set; }
    public int Order { get; private set; }

    public Guid EquipmentId { get; private set; }
    public EquipmentModel? Equipment { get; private set; }
    public int EquipmentVersion { get; private set; }
    public string EquipmentName { get; private set; } = string.Empty;
    public string EquipmentModelName { get; private set; } = string.Empty;
    public Guid ManufacturerId { get; private set; }
    public string ManufacturerName { get; private set; } = string.Empty;
    public string Requirement { get; private set; } = string.Empty;
    public string Scope { get; private set; } = string.Empty;

    public Guid TechnologyId { get; private set; }
    public string TechnologyName { get; private set; } = string.Empty;
    public string TechnologyDescription { get; private set; } = string.Empty;

    public Guid CriticalAnalysisId { get; private set; }
    public int CriticalAnalysisVersion { get; private set; }
    public string CriticalAnalysisTitle { get; private set; } = string.Empty;
    public string CriticalAnalysisContent { get; private set; } = string.Empty;
    public decimal EngineerHours { get; private set; }
    public decimal TechnicianHours { get; private set; }

    public int EquipmentQuantity { get; private set; }
    public int SampleQuantity { get; private set; }
    public decimal Subtotal { get; private set; }

    public ICollection<ProposalServiceModel> Services { get; private set; } = new List<ProposalServiceModel>();

    private ProposalItemModel()
    {
    }

    public static ProposalItemModel FromCatalog(
        Guid proposalId,
        int order,
        EquipmentModel equipment,
        EquipmentTechnologyModel technology,
        int equipmentQuantity,
        int sampleQuantity,
        IReadOnlyCollection<ServiceModel> services)
    {
        ArgumentNullException.ThrowIfNull(equipment);
        ArgumentNullException.ThrowIfNull(technology);
        ArgumentNullException.ThrowIfNull(services);

        if (equipmentQuantity < 1)
        {
            throw new ArgumentException("A quantidade de equipamentos deve ser maior que zero.");
        }

        if (sampleQuantity < 0)
        {
            throw new ArgumentException("A quantidade de amostras não pode ser negativa.");
        }

        if (technology.EquipmentId != equipment.Id)
        {
            throw new ArgumentException($"A tecnologia selecionada não pertence ao equipamento {equipment.Name}.");
        }

        if (services.Any(s => s.TechnologyId.HasValue && technology.TechnologyId.HasValue && s.TechnologyId != technology.TechnologyId))
        {
            throw new ArgumentException(
                $"Um ou mais serviços não são da tecnologia {technology.Name} do equipamento {equipment.Name}.");
        }

        if (services.Count == 0)
        {
            throw new ArgumentException($"Selecione pelo menos um serviço para o equipamento {equipment.Name}.");
        }

        if (services.Any(s => s.EquipmentId != equipment.Id))
        {
            throw new ArgumentException($"Um ou mais serviços não pertencem ao equipamento {equipment.Name}.");
        }

        var item = new ProposalItemModel
        {
            ProposalId = proposalId,
            Order = order,
            EquipmentId = equipment.Id,
            EquipmentVersion = equipment.Version,
            EquipmentName = equipment.Name ?? string.Empty,
            EquipmentModelName = equipment.Model ?? string.Empty,
            ManufacturerId = equipment.ManufacturerId,
            ManufacturerName = equipment.Manufacturer?.Name ?? string.Empty,
            // Requisito e escopo geral deixaram de existir; o escopo agora é o da tecnologia.
            Requirement = string.Empty,
            Scope = string.Empty,
            TechnologyId = technology.Id,
            TechnologyName = technology.Name,
            TechnologyDescription = technology.Description ?? string.Empty,
            // A análise crítica foi extinta: as colunas ficam só para propostas antigas.
            CriticalAnalysisId = Guid.Empty,
            CriticalAnalysisVersion = 0,
            CriticalAnalysisTitle = string.Empty,
            CriticalAnalysisContent = string.Empty,
            EngineerHours = services.Sum(s => s.EngineerHours),
            TechnicianHours = services.Sum(s => s.TechnicianHours),
            EquipmentQuantity = equipmentQuantity,
            SampleQuantity = sampleQuantity
        };

        foreach (var service in services)
        {
            item.Services.Add(ProposalServiceModel.FromService(proposalId, item.Id, service, equipment, equipmentQuantity));
        }

        item.Subtotal = item.Services.Sum(s => s.LineTotal);
        return item;
    }
}
