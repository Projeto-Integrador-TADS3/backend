namespace Models;

public class ServiceRoleHourModel : BaseModel
{
    public Guid ServiceId { get; private set; }
    public ServiceModel? Service { get; private set; }
    public string Role { get; private set; } = string.Empty;
    public decimal Hours { get; private set; }
    public decimal HourlyRate { get; private set; }

    public decimal BasePrice => Math.Round(Hours * HourlyRate, 2, MidpointRounding.AwayFromZero);

    public ServiceRoleHourModel(Guid serviceId, string role, decimal hours, decimal hourlyRate)
    {
        SetServiceId(serviceId);
        UpdateDetails(role, hours, hourlyRate);
    }

    private ServiceRoleHourModel()
    {
    }

    public void UpdateDetails(string role, decimal hours, decimal hourlyRate)
    {
        if (string.IsNullOrWhiteSpace(role))
        {
            throw new ArgumentException("Cargo é obrigatório.");
        }

        if (hours <= 0m)
        {
            throw new ArgumentException("A quantidade de horas deve ser maior que zero.");
        }

        if (hourlyRate < 0m)
        {
            throw new ArgumentException("Valor da hora não pode ser negativo.");
        }

        Role = role.Trim();
        Hours = hours;
        HourlyRate = hourlyRate;
        Touch();
    }

    private void SetServiceId(Guid serviceId)
    {
        if (serviceId == Guid.Empty)
        {
            throw new ArgumentException("Serviço é obrigatório.");
        }

        ServiceId = serviceId;
    }
}
