namespace DTOs;

public class CreateCriticalAnalysisRequest
{
    public string Title { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
    public decimal EngineerHours { get; set; }
    public decimal TechnicianHours { get; set; }
}
