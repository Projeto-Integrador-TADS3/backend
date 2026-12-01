namespace DTOs;

using System.Text.Json.Serialization;
using Models.Enums;

/// <summary>
/// <c>classification</c> ausente mantém a classificação atual; <c>classification: null</c> remove o selo.
/// </summary>
public class UpdateServiceRequest
{
    private ServiceClassification? _classification;

    public string Description { get; set; } = string.Empty;
    public decimal? Price { get; set; }
    public decimal? FinancialPrice { get; set; }
    public decimal? CommercialPrice { get; set; }
    public decimal? CommercialWeight { get; set; }
    public int DeadlineDays { get; set; }
    public ServiceType Type { get; set; }

    public ServiceClassification? Classification
    {
        get => _classification;
        set
        {
            _classification = value;
            ClassificationSpecified = true;
        }
    }

    [JsonIgnore]
    public bool ClassificationSpecified { get; private set; }
    public List<ServiceRoleHourRequest>? RoleHours { get; set; }
}
