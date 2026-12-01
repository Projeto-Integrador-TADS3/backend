namespace Models;

using Models.Enums;

public class ServiceModel : BaseModel, IVersionedEntity
{
    public Guid EquipmentId { get; private set; }
    public EquipmentModel? Equipment { get; private set; }
    public string Description { get; private set; } = string.Empty;
    // Price is the final weighted price used by proposals. It remains persisted for backwards compatibility.
    public decimal Price { get; private set; }
    public decimal BasePrice { get; private set; }
    public decimal FinancialPrice { get; private set; }
    public decimal CommercialPrice { get; private set; }
    public decimal CommercialWeight { get; private set; }
    public int DeadlineDays { get; private set; }
    public ServiceType Type { get; private set; }
    /// <summary>Classificação NATEL (Rastreável/Acreditado). Null = serviço sem selo.</summary>
    public ServiceClassification? Classification { get; private set; }
    public int Version { get; private set; } = 1;

    public ICollection<ProposalServiceModel> ProposalServices { get; private set; } = new List<ProposalServiceModel>();
    public ICollection<ServiceRoleHourModel> RoleHours { get; private set; } = new List<ServiceRoleHourModel>();

    public ServiceModel(Guid equipmentId, string description, decimal price, int deadlineDays, ServiceType type)
    {
        SetEquipmentId(equipmentId);
        SetDescription(description);
        SetLegacyPricing(price);
        SetDeadlineDays(deadlineDays);
        SetType(type);
    }

    private ServiceModel()
    {
    }

    public void UpdateDetails(string description, decimal price, int deadlineDays, ServiceType type)
    {
        SetDescription(description);
        SetLegacyPricing(price);
        SetDeadlineDays(deadlineDays);
        SetType(type);
        Touch();
    }

    public void UpdateOperationalDetails(string description, int deadlineDays)
    {
        SetDescription(description);
        SetDeadlineDays(deadlineDays);
        Touch();
    }

    public void UpdateClassification(ServiceClassification? classification)
    {
        SetClassification(classification);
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
        Description,
        Type = Type.ToString(),
        Classification = Classification?.ToString(),
        DeadlineDays,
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

    private void SetLegacyPricing(decimal price)
    {
        SetNonNegative(price, "Preço");
        BasePrice = price;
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

    private void SetClassification(ServiceClassification? classification)
    {
        if (classification.HasValue && !Enum.IsDefined(typeof(ServiceClassification), classification.Value))
        {
            throw new ArgumentException("Classificação NATEL inválida.");
        }

        Classification = classification;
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
