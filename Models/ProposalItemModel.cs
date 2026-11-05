namespace Models;

/// <summary>
/// Item da proposta: um equipamento com UMA tecnologia, quantidades e serviços.
/// O mesmo equipamento pode aparecer em outro item com outra tecnologia.
/// Todos os dados do cadastro são copiados (congelados) na criação.
/// </summary>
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

    /// <param name="equipment">Equipamento com Manufacturer, CriticalAnalysis e Technologies carregados.</param>
    /// <param name="services">Serviços do equipamento com RoleHours carregados.</param>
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

        if (services.Count == 0)
        {
            throw new ArgumentException($"Selecione pelo menos um serviço para o equipamento {equipment.Name}.");
        }

        if (services.Any(s => s.EquipmentId != equipment.Id))
        {
            throw new ArgumentException($"Um ou mais serviços não pertencem ao equipamento {equipment.Name}.");
        }

        var analysis = equipment.CriticalAnalysis
            ?? throw new InvalidOperationException("Análise crítica do equipamento não carregada.");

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
            Requirement = equipment.Requirement ?? string.Empty,
            // Equipamentos antigos podem ter Scope nulo no banco.
            Scope = equipment.Scope ?? string.Empty,
            TechnologyId = technology.Id,
            TechnologyName = technology.Name,
            TechnologyDescription = technology.Description ?? string.Empty,
            CriticalAnalysisId = analysis.Id,
            CriticalAnalysisVersion = analysis.Version,
            CriticalAnalysisTitle = analysis.Title,
            CriticalAnalysisContent = analysis.Content ?? string.Empty,
            EngineerHours = analysis.EngineerHours,
            TechnicianHours = analysis.TechnicianHours,
            EquipmentQuantity = equipmentQuantity,
            SampleQuantity = sampleQuantity
        };

        foreach (var service in services)
        {
            item.Services.Add(ProposalServiceModel.FromService(proposalId, item.Id, service, equipmentQuantity));
        }

        // Subtotal = soma dos preços dos serviços × quantidade de equipamentos.
        item.Subtotal = item.Services.Sum(s => s.LineTotal);
        return item;
    }
}
