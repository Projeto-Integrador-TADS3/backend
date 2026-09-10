namespace DTOs;

public class ServiceRoleHourRequest
{
    public string Role { get; set; } = string.Empty;
    public decimal Hours { get; set; }
    public decimal HourlyRate { get; set; }
}
