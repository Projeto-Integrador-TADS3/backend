namespace DTOs;

public class ServiceRoleHourDto
{
    public Guid Id { get; set; }
    public Guid ServiceId { get; set; }
    public string Role { get; set; } = string.Empty;
    public decimal Hours { get; set; }
    public decimal HourlyRate { get; set; }
    public decimal BasePrice { get; set; }
}
