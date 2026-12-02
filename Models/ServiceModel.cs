namespace Models;

using Models.Enums;

public class ServiceModel : BaseModel, IVersionedEntity
{
    public Guid EquipmentId { get; private set; }
    public EquipmentModel? Equipment { get; private set; }
    /// <summary>Tecnologia (do catálogo) atendida pelo serviço; deve ser uma das tecnologias do equipamento.</summary>
    public Guid? TechnologyId { get; private set; }
    public TechnologyModel? Technology { get; private set; }
    /// <summary>Horas operacionais definidas pelo Engenheiro (antes ficavam na análise crítica).</summary>
    public decimal EngineerHours { get; private set; }
    public decimal TechnicianHours { get; private set; }
    // Price is the final weighted price used by proposals. It remains persisted for backwards compatibility.
    public decimal Price { get; private set; }
    public decimal BasePrice { get; private set; }
    public decimal FinancialPrice { get; private set; }
    public decimal CommercialPrice { get; private set; }
    public decimal CommercialWeight { get; private set; }
    public int DeadlineDays { get; private set; }
    public ServiceType Type { get; private set; }
    public int Version { get; private set; } = 1;

    public ICollection<ProposalServiceModel> ProposalServices { get; private set; } = new List<ProposalServiceModel>();
    public ICollection<ServiceRoleHourModel> RoleHours { get; private set; } = new List<ServiceRoleHourModel>();

    public ServiceModel(
        Guid equipmentId,
        TechnologyModel technology,
        decimal price,
        int deadlineDays,
        ServiceType type,
        decimal engineerHours = 0m,
        decimal technicianHours = 0m)
    {
        SetEquipmentId(equipmentId);
        SetTechnology(technology);
        SetLegacyPricing(price);
        SetDeadlineDays(deadlineDays);
        SetType(type);
        SetHours(engineerHours, technicianHours);
    }

    private ServiceModel()
    {
    }

    /// <summary>Campos operacionais, editados pelo Engenheiro (e pelo Admin).</summary>
    public void UpdateOperationalDetails(TechnologyModel technology, int deadlineDays, decimal engineerHours, decimal technicianHours)
    {
        SetTechnology(technology);
        SetDeadlineDays(deadlineDays);
        SetHours(engineerHours, technicianHours);
        Touch();
    }

    public void UpdateLegacyPrice(decimal price)
    {
        SetLegacyPricing(price);
        Touch();
    }

    public void UpdateType(ServiceType type)
    {
        SetType(type);
        Touch();
    }

    public void UpdatePricing(decimal financialPrice, decimal commercialPrice, decimal commercialWeight)
    {
        SetNonNegative(financialPrice, "Preço financeiro");
        SetNonNegative(commercialPrice, "Preço comercial");

        if (commercialWeight < 0m || commercialWeight > 100m)
        {
            throw new ArgumentException("O peso comercial deve estar entre 0 e 100.");
        }

        FinancialPrice = financialPrice;
        CommercialPrice = commercialPrice;
        CommercialWeight = commercialWeight;
        RecalculatePricing();
        Touch();
    }

    public ServiceRoleHourModel AddRoleHour(string role, decimal hours, decimal hourlyRate)
    {
        var roleHour = new ServiceRoleHourModel(Id, role, hours, hourlyRate);
        if (RoleHours.Any(item => string.Equals(item.Role, roleHour.Role, StringComparison.OrdinalIgnoreCase)))
        {
            throw new ArgumentException("Já existe uma composição para este cargo no serviço.");
        }

        RoleHours.Add(roleHour);
        RecalculatePricing(recalculateBasePrice: true);
        Touch();
        return roleHour;
    }

    public void ReplaceRoleHours(IEnumerable<(string Role, decimal Hours, decimal HourlyRate)> roleHours)
    {
        ArgumentNullException.ThrowIfNull(roleHours);

        RoleHours.Clear();
        foreach (var roleHour in roleHours)
        {
            AddRoleHour(roleHour.Role, roleHour.Hours, roleHour.HourlyRate);
        }

        RecalculatePricing(recalculateBasePrice: true);
        Touch();
    }

    public void IncrementVersion() => Version++;

    public object BuildVersionSnapshot() => new
    {
        Id,
        Version,
        EquipmentId,
        EquipmentName = Equipment?.Name,
        EquipmentModel = Equipment?.Model,
        TechnologyId,
        TechnologyName = Technology?.Name,
        Type = Type.ToString(),
        DeadlineDays,
        EngineerHours,
        TechnicianHours,
        Price,
        BasePrice,
        FinancialPrice,
        CommercialPrice,
        CommercialWeight,
        RoleHours = RoleHours
            .OrderBy(x => x.Role)
            .Select(x => new { x.Role, x.Hours, x.HourlyRate, x.BasePrice })
            .ToList()
    };

    public void UpdateEquipment(EquipmentModel equipment)
    {
        ArgumentNullException.ThrowIfNull(equipment);
        SetEquipmentId(equipment.Id);
        Equipment = equipment;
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

    private void SetTechnology(TechnologyModel technology)
    {
        Technology = technology ?? throw new ArgumentException("Tecnologia é obrigatória.");
        TechnologyId = technology.Id;
    }

    private void SetHours(decimal engineerHours, decimal technicianHours)
    {
        if (engineerHours < 0m)
        {
            throw new ArgumentException("Horas do engenheiro não podem ser negativas.");
        }

        if (technicianHours < 0m)
        {
            throw new ArgumentException("Horas do técnico não podem ser negativas.");
        }

        EngineerHours = Math.Round(engineerHours, 2, MidpointRounding.AwayFromZero);
        TechnicianHours = Math.Round(technicianHours, 2, MidpointRounding.AwayFromZero);
    }

    private void SetLegacyPricing(decimal price)
    {
        // O preço-base vem só das horas por cargo (RecalculatePricing); copiar o preço aqui
        // fazia o "preço base por horas" aparecer igual ao preço final sem nenhuma hora lançada.
        SetNonNegative(price, "Preço");
        FinancialPrice = price;
        CommercialPrice = price;
        CommercialWeight = 100m;
        Price = price;
    }

    private void RecalculatePricing(bool recalculateBasePrice = false)
    {
        // Existing services may not have a role-hour composition yet. Preserve
        // their migrated legacy base price until a composition is supplied.
        if (recalculateBasePrice || RoleHours.Count > 0)
        {
            BasePrice = Math.Round(RoleHours.Sum(item => item.BasePrice), 2, MidpointRounding.AwayFromZero);
        }

        var financialWeight = 1m - CommercialWeight / 100m;
        Price = Math.Round(
            FinancialPrice * financialWeight + CommercialPrice * (CommercialWeight / 100m),
            2,
            MidpointRounding.AwayFromZero);
    }

    private static void SetNonNegative(decimal value, string fieldName)
    {
        if (value < 0m)
        {
            throw new ArgumentException($"{fieldName} não pode ser negativo.");
        }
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
