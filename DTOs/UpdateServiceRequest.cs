namespace DTOs;

using Models.Enums;

/// <summary>
/// Atualização de serviço. O Engenheiro (e o Admin) alteram os campos operacionais e o equipamento;
/// o Comercial altera apenas a seção de preço — os demais campos enviados por ele são ignorados.
/// </summary>
public class UpdateServiceRequest
{
    public CreateEquipmentRequest? Equipment { get; set; }
    public Guid? TechnologyId { get; set; }
    public string? TechnologyName { get; set; }
    public decimal? Price { get; set; }
    public decimal? FinancialPrice { get; set; }
    public decimal? CommercialPrice { get; set; }
    public decimal? CommercialWeight { get; set; }
    public int DeadlineDays { get; set; }
    public ServiceType Type { get; set; }
    public decimal EngineerHours { get; set; }
    public decimal TechnicianHours { get; set; }
    public List<ServiceRoleHourRequest>? RoleHours { get; set; }
}
