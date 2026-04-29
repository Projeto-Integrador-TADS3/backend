namespace DTOs;

using Models.Enums;

public class UpdateServiceRequest
{
    public string Description { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public int DeadlineDays { get; set; }
    public ServiceType Type { get; set; }
}
