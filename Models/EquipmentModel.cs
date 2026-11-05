namespace Models;

public class EquipmentModel : BaseModel, IVersionedEntity
{
    public string Name { get; private set; } = string.Empty;
    public Guid ManufacturerId { get; private set; }
    public ManufacturerModel? Manufacturer { get; private set; }
    public string Model { get; private set; } = string.Empty;
    public string Requirement { get; private set; } = string.Empty;
    public string Scope { get; private set; } = string.Empty;
    public Guid CriticalAnalysisId { get; private set; }
    public CriticalAnalysisModel? CriticalAnalysis { get; private set; }
    public bool IsActive { get; private set; } = true;
    public int Version { get; private set; } = 1;

    public ICollection<EquipmentTechnologyModel> Technologies { get; private set; } = new List<EquipmentTechnologyModel>();

    public ICollection<ServiceModel> Services { get; private set; } = new List<ServiceModel>();

    public ICollection<EquipmentPhotoModel> Photos { get; private set; } = new List<EquipmentPhotoModel>();

    public EquipmentModel(string name, Guid manufacturerId, string model, string requirement, string? scope, Guid criticalAnalysisId, bool isActive = true)
    {
        SetName(name);
        SetManufacturerId(manufacturerId);
        SetModel(model);
        SetRequirement(requirement);
        SetScope(scope);
        SetCriticalAnalysisId(criticalAnalysisId);
        IsActive = isActive;
    }

    private EquipmentModel()
    {
    }

    public void UpdateDetails(string name, Guid manufacturerId, string model, string requirement, string? scope, Guid criticalAnalysisId)
    {
        SetName(name);
        SetManufacturerId(manufacturerId);
        SetModel(model);
        SetRequirement(requirement);
        SetScope(scope);
        SetCriticalAnalysisId(criticalAnalysisId);
        Touch();
    }

    /// <summary>
    /// Sincroniza a lista de tecnologias: itens com Id existente são atualizados,
    /// itens sem Id são criados e os ausentes são removidos.
    /// Retorna as tecnologias removidas para o chamador excluir do contexto.
    /// </summary>
    public IReadOnlyList<EquipmentTechnologyModel> SyncTechnologies(IEnumerable<(Guid? Id, string Name, string? Description)> technologies)
    {
        ArgumentNullException.ThrowIfNull(technologies);
        var items = technologies.ToList();
        if (items.Count == 0)
        {
            throw new ArgumentException("Informe pelo menos uma tecnologia.");
        }

        var names = items.Select(x => (x.Name ?? string.Empty).Trim().ToLowerInvariant()).ToList();
        if (names.Distinct().Count() != names.Count)
        {
            throw new ArgumentException("As tecnologias do equipamento devem ter nomes diferentes.");
        }

        var requestedIds = items.Where(x => x.Id.HasValue).Select(x => x.Id!.Value).ToHashSet();
        var existingIds = Technologies.Select(x => x.Id).ToHashSet();
        if (requestedIds.Any(id => !existingIds.Contains(id)))
        {
            throw new ArgumentException("Uma ou mais tecnologias não pertencem a este equipamento.");
        }

        var removed = Technologies.Where(x => !requestedIds.Contains(x.Id)).ToList();
        foreach (var technology in removed)
        {
            Technologies.Remove(technology);
        }

        foreach (var item in items)
        {
            var existing = item.Id.HasValue ? Technologies.First(x => x.Id == item.Id.Value) : null;
            if (existing == null)
            {
                Technologies.Add(new EquipmentTechnologyModel(Id, item.Name, item.Description));
            }
            else
            {
                existing.UpdateDetails(item.Name, item.Description);
            }
        }

        Touch();
        return removed;
    }

    public void IncrementVersion() => Version++;

    public object BuildVersionSnapshot() => new
    {
        Id,
        Version,
        Name,
        ManufacturerId,
        Model,
        Requirement,
        Scope,
        CriticalAnalysisId,
        IsActive,
        Technologies = Technologies
            .OrderBy(x => x.CreatedAt)
            .Select(x => new { x.Id, x.Name, x.Description })
            .ToList()
    };

    public void Activate()
    {
        IsActive = true;
        Touch();
    }

    public void Deactivate()
    {
        IsActive = false;
        Touch();
    }

    private void SetName(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("Nome é obrigatório.");
        }

        Name = name.Trim();
    }

    private void SetManufacturerId(Guid manufacturerId)
    {
        if (manufacturerId == Guid.Empty)
        {
            throw new ArgumentException("Fabricante é obrigatório.");
        }

        ManufacturerId = manufacturerId;
    }

    private void SetModel(string model)
    {
        if (string.IsNullOrWhiteSpace(model))
        {
            throw new ArgumentException("Modelo é obrigatório.");
        }

        Model = model.Trim();
    }

    private void SetCriticalAnalysisId(Guid criticalAnalysisId)
    {
        if (criticalAnalysisId == Guid.Empty)
        {
            throw new ArgumentException("Análise crítica é obrigatória.");
        }

        CriticalAnalysisId = criticalAnalysisId;
    }

    private void SetRequirement(string requirement)
    {
        if (string.IsNullOrWhiteSpace(requirement))
        {
            throw new ArgumentException("Requisito é obrigatório.");
        }

        var normalizedRequirement = requirement.Trim();
        if (normalizedRequirement.Length > 40)
        {
            throw new ArgumentException("Requisito não pode exceder 40 caracteres.");
        }

        Requirement = normalizedRequirement;
    }

    private void SetScope(string? scope)
    {
        Scope = (scope ?? string.Empty).Trim();
    }
}
