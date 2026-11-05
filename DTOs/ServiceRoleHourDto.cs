namespace DTOs;

using Utils;

using System.Text.Json.Serialization;

public class ServiceRoleHourDto
{
    public Guid Id { get; set; }
    public Guid ServiceId { get; set; }
    public string Role { get; set; } = string.Empty;
    public decimal Hours { get; set; }
    [Money]
    public decimal? HourlyRate { get; set; }
    [Money]
    public decimal? BasePrice { get; set; }
}
