namespace DTOs;

using Models.Enums;

public class ServiceDto
{
    public Guid Id { get; set; }
    public Guid EquipmentId { get; set; }
    public string Description { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public decimal BasePrice { get; set; }
    public decimal FinancialPrice { get; set; }
    public decimal CommercialPrice { get; set; }
    public decimal CommercialWeight { get; set; }
    public int DeadlineDays { get; set; }
    public ServiceType Type { get; set; }
    public IEnumerable<ServiceRoleHourDto> RoleHours { get; set; } = [];
}
