namespace DTOs;

using Models.Enums;

/// <summary>
/// Cadastro de serviço (fluxo principal do Engenheiro). O equipamento pode ser escolhido pelo id e,
/// opcionalmente, enviado em <see cref="Equipment"/> com os campos como estão no formulário: se algo
/// for diferente do equipamento escolhido, uma nova instância do equipamento é criada e ligada ao serviço.
/// </summary>
public class CreateServiceRequest
{
    public Guid? EquipmentId { get; set; }
    public CreateEquipmentRequest? Equipment { get; set; }
    /// <summary>Tecnologia do catálogo atendida pelo serviço (precisa estar no equipamento).</summary>
    public Guid? TechnologyId { get; set; }
    public string? TechnologyName { get; set; }
    public decimal Price { get; set; }
    public decimal? FinancialPrice { get; set; }
    public decimal? CommercialPrice { get; set; }
    public decimal? CommercialWeight { get; set; }
    public int DeadlineDays { get; set; }
    public ServiceType Type { get; set; }
    public decimal EngineerHours { get; set; }
    public decimal TechnicianHours { get; set; }
    public List<ServiceRoleHourRequest>? RoleHours { get; set; }
}
