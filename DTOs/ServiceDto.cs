namespace DTOs;

using Utils;

using Models.Enums;

public class ServiceDto
{
    public Guid Id { get; set; }
    public Guid EquipmentId { get; set; }
    public string EquipmentName { get; set; } = string.Empty;
    public EquipmentType? EquipmentType { get; set; }
    /// <summary>Equipamento acreditado: a proposta recebe o selo Anatel automaticamente.</summary>
    public bool IsAccredited { get; set; }
    public Guid? TechnologyId { get; set; }
    public string TechnologyName { get; set; } = string.Empty;
    /// <summary>Identificação do serviço: tipo do equipamento, tecnologia e equipamento.</summary>
    public string Label { get; set; } = string.Empty;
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
    public decimal EngineerHours { get; set; }
    public decimal TechnicianHours { get; set; }
    public int Version { get; set; }
    public IEnumerable<ServiceRoleHourDto> RoleHours { get; set; } = [];
}
