namespace Models;

using Models.Enums;

public class EquipmentModel : BaseModel, IVersionedEntity
{
    public string Name { get; private set; } = string.Empty;
    public Guid ManufacturerId { get; private set; }
    public ManufacturerModel? Manufacturer { get; private set; }
    /// <summary>Nome do modelo (cópia de <see cref="ManufacturerModelEntry"/>).</summary>
    public string Model { get; private set; } = string.Empty;
    public Guid? ManufacturerModelId { get; private set; }
    public ManufacturerModelEntry? ManufacturerModel { get; private set; }
    public EquipmentType Type { get; private set; } = EquipmentType.Ensaio;
    /// <summary>Equipamento acreditado: a proposta recebe automaticamente o selo Anatel.</summary>
    public bool IsAccredited { get; private set; }
    /// <summary>Equipamento de origem quando esta instância foi criada a partir de alterações feitas no serviço.</summary>
    public Guid? SourceEquipmentId { get; private set; }
    public bool IsActive { get; private set; } = true;
    public int Version { get; private set; } = 1;

    public ICollection<EquipmentTechnologyModel> Technologies { get; private set; } = new List<EquipmentTechnologyModel>();

    public ICollection<ServiceModel> Services { get; private set; } = new List<ServiceModel>();

    public ICollection<EquipmentPhotoModel> Photos { get; private set; } = new List<EquipmentPhotoModel>();

    public EquipmentModel(
        string name,
        Guid manufacturerId,
        ManufacturerModelEntry model,
        EquipmentType type,
        bool isAccredited,
        bool isActive = true,
        Guid? sourceEquipmentId = null)
    {
        SetName(name);
        SetManufacturerAndModel(manufacturerId, model);
        SetType(type);
        IsAccredited = isAccredited;
        IsActive = isActive;
        SourceEquipmentId = sourceEquipmentId;
    }

    private EquipmentModel()
    {
    }

    public void UpdateDetails(string name, Guid manufacturerId, ManufacturerModelEntry model, EquipmentType type, bool isAccredited)
    {
        SetName(name);
        SetManufacturerAndModel(manufacturerId, model);
        SetType(type);
        IsAccredited = isAccredited;
        Touch();
    }

    /// <summary>
    /// Sincroniza as tecnologias do equipamento com o catálogo. Cada tecnologia aparece uma vez,
    /// com o seu escopo. Devolve as linhas removidas para que o chamador as exclua do banco.
    /// </summary>
    public IReadOnlyList<EquipmentTechnologyModel> SyncTechnologies(IEnumerable<(TechnologyModel Technology, string? Scope)> technologies)
    {
        ArgumentNullException.ThrowIfNull(technologies);
        var items = technologies.ToList();
        if (items.Count == 0)
        {
            throw new ArgumentException("Informe pelo menos uma tecnologia.");
        }

        if (items.Select(x => x.Technology.Id).Distinct().Count() != items.Count)
        {
            throw new ArgumentException("As tecnologias do equipamento devem ser diferentes.");
        }

        var requested = items.Select(x => x.Technology.Id).ToHashSet();
        var removed = Technologies.Where(x => x.TechnologyId is not { } id || !requested.Contains(id)).ToList();
        foreach (var technology in removed)
        {
            Technologies.Remove(technology);
        }

        foreach (var (technology, scope) in items)
        {
            var existing = Technologies.FirstOrDefault(x => x.TechnologyId == technology.Id);
            if (existing == null)
            {
                Technologies.Add(new EquipmentTechnologyModel(Id, technology, scope));
            }
            else
            {
                existing.UpdateDetails(technology, scope);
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
        ManufacturerName = Manufacturer?.Name,
        Model,
        Type = Type.ToString(),
        IsAccredited,
        SourceEquipmentId,
        IsActive,
        Technologies = Technologies
            .OrderBy(x => x.Name)
            .Select(x => new { x.TechnologyId, x.Name, Scope = x.Description })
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

    private void SetManufacturerAndModel(Guid manufacturerId, ManufacturerModelEntry model)
    {
        if (manufacturerId == Guid.Empty)
        {
            throw new ArgumentException("Fabricante é obrigatório.");
        }

        ArgumentNullException.ThrowIfNull(model);
        if (model.ManufacturerId != manufacturerId)
        {
            throw new ArgumentException("O modelo informado não pertence ao fabricante selecionado.");
        }

        ManufacturerId = manufacturerId;
        ManufacturerModelId = model.Id;
        ManufacturerModel = model;
        Model = model.Name;
    }

    private void SetType(EquipmentType type)
    {
        if (!Enum.IsDefined(type))
        {
            throw new ArgumentException("Tipo do equipamento deve ser Ensaio ou Calibração.");
        }

        Type = type;
    }
}
