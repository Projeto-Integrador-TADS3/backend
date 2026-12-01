namespace DTOs;

using Models.Enums;

public class CreateServiceRequest
{
    public Guid EquipmentId { get; set; }
    public string Description { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public decimal? FinancialPrice { get; set; }
    public decimal? CommercialPrice { get; set; }
    public decimal? CommercialWeight { get; set; }
    public int DeadlineDays { get; set; }
    public ServiceType Type { get; set; }
    /// <summary>Classificação NATEL (1 = Rastreável, 2 = Acreditado). Omitido/null = sem selo.</summary>
    public ServiceClassification? Classification { get; set; }
    public List<ServiceRoleHourRequest>? RoleHours { get; set; }
}
