namespace DTOs;

using Utils;

using System.Text.Json.Serialization;
using Models.Enums;

public class ServiceDto
{
    public Guid Id { get; set; }
    public Guid EquipmentId { get; set; }
    public string Description { get; set; } = string.Empty;
    [Money]
    public decimal? Price { get; set; }
    [Money]
    public decimal? BasePrice { get; set; }
    [Money]
    public decimal? FinancialPrice { get; set; }
    [Money]
    public decimal? CommercialPrice { get; set; }
    [Money]
    public decimal? CommercialWeight { get; set; }
    public int DeadlineDays { get; set; }
    public ServiceType Type { get; set; }
    /// <summary>Classificação NATEL (1 = Rastreável, 2 = Acreditado); null = sem selo.</summary>
    public ServiceClassification? Classification { get; set; }
    public int Version { get; set; }
    public IEnumerable<ServiceRoleHourDto> RoleHours { get; set; } = [];
}
