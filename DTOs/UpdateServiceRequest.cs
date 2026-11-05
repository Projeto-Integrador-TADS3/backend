namespace DTOs;

using Models.Enums;

public class UpdateServiceRequest
{
    public string Description { get; set; } = string.Empty;
    /// <summary>Ausente = mantém os valores atuais.</summary>
    public decimal? Price { get; set; }
    public decimal? FinancialPrice { get; set; }
    public decimal? CommercialPrice { get; set; }
    public decimal? CommercialWeight { get; set; }
    public int DeadlineDays { get; set; }
    public ServiceType Type { get; set; }
    public List<ServiceRoleHourRequest>? RoleHours { get; set; }
}
