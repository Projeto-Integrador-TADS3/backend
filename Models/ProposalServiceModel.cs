namespace Models;

using System.Text.Json;
using Models.Enums;

/// <summary>
/// Serviço dentro de um item da proposta. Guarda uma cópia congelada do serviço
/// (descrição, prazo, tipo, horas por cargo e preços) no momento da criação.
/// </summary>
public class ProposalServiceModel : BaseModel
{
    public Guid ProposalId { get; private set; }
    public ProposalModel? Proposal { get; private set; }
    public Guid ProposalItemId { get; private set; }
    public ProposalItemModel? ProposalItem { get; private set; }
    public Guid ServiceId { get; private set; }
    public ServiceModel? Service { get; private set; }
    public int ServiceVersion { get; private set; }
    public string Description { get; private set; } = string.Empty;
    public ServiceType Type { get; private set; }
    public int DeadlineDays { get; private set; }

    /// <summary>Preço unitário do serviço no momento da proposta.</summary>
    public decimal PriceAtTime { get; private set; }
    public decimal BasePriceAtTime { get; private set; }
    public decimal FinancialPriceAtTime { get; private set; }
    public decimal CommercialPriceAtTime { get; private set; }
    public decimal CommercialWeightAtTime { get; private set; }
    public int Quantity { get; private set; } = 1;
    public decimal LineTotal { get; private set; }
    public string RoleHoursJson { get; private set; } = "[]";

    private ProposalServiceModel()
    {
    }

    public static ProposalServiceModel FromService(Guid proposalId, Guid proposalItemId, ServiceModel service, int quantity)
    {
        ArgumentNullException.ThrowIfNull(service);
        if (quantity < 1)
        {
            throw new ArgumentException("A quantidade de equipamentos deve ser maior que zero.");
        }

        if (service.Price < 0m)
        {
            throw new ArgumentException($"O serviço {service.Description} tem preço negativo.");
        }

        var roleHours = service.RoleHours
            .OrderBy(x => x.Role)
            .Select(x => new ProposalRoleHourSnapshot(x.Role, x.Hours, x.HourlyRate, x.BasePrice))
            .ToList();

        return new ProposalServiceModel
        {
            ProposalId = proposalId,
            ProposalItemId = proposalItemId,
            ServiceId = service.Id,
            ServiceVersion = service.Version,
            Description = service.Description,
            Type = service.Type,
            DeadlineDays = service.DeadlineDays,
            PriceAtTime = service.Price,
            BasePriceAtTime = service.BasePrice,
            FinancialPriceAtTime = service.FinancialPrice,
            CommercialPriceAtTime = service.CommercialPrice,
            CommercialWeightAtTime = service.CommercialWeight,
            Quantity = quantity,
            LineTotal = Math.Round(service.Price * quantity, 2, MidpointRounding.AwayFromZero),
            RoleHoursJson = JsonSerializer.Serialize(roleHours)
        };
    }

    public IReadOnlyList<ProposalRoleHourSnapshot> GetRoleHours()
    {
        if (string.IsNullOrWhiteSpace(RoleHoursJson))
        {
            return [];
        }

        return JsonSerializer.Deserialize<List<ProposalRoleHourSnapshot>>(RoleHoursJson) ?? [];
    }
}

public record ProposalRoleHourSnapshot(string Role, decimal Hours, decimal HourlyRate, decimal BasePrice);
