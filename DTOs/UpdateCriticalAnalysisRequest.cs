namespace DTOs;

public class UpdateCriticalAnalysisRequest
{
    public string Title { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
    public decimal EngineerHours { get; set; }
    public decimal TechnicianHours { get; set; }
}
