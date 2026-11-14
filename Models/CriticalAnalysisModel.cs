namespace Models;

public class CriticalAnalysisModel : BaseModel, IVersionedEntity
{
    public string Title { get; private set; } = string.Empty;
    public string Content { get; private set; } = string.Empty;
    public decimal EngineerHours { get; private set; }
    public decimal TechnicianHours { get; private set; }
    public int Version { get; private set; } = 1;

    public ICollection<EquipmentModel> Equipments { get; private set; } = new List<EquipmentModel>();

    public CriticalAnalysisModel(string title, string content, decimal engineerHours = 0m, decimal technicianHours = 0m)
    {
        SetTitle(title);
        SetContent(content);
        SetHours(engineerHours, technicianHours);
    }

    private CriticalAnalysisModel()
    {
    }

    public void UpdateDetails(string title, string content, decimal engineerHours, decimal technicianHours)
    {
        SetTitle(title);
        SetContent(content);
        SetHours(engineerHours, technicianHours);
        Touch();
    }

    public void IncrementVersion() => Version++;

    public object BuildVersionSnapshot() => new
    {
        Id,
        Version,
        Title,
        Content,
        EngineerHours,
        TechnicianHours
    };

    private void SetTitle(string title)
    {
        if (string.IsNullOrWhiteSpace(title))
        {
            throw new ArgumentException("Título é obrigatório.");
        }

        Title = title.Trim();
    }

    private void SetContent(string content)
    {
        if (string.IsNullOrWhiteSpace(content))
        {
            throw new ArgumentException("Conteúdo é obrigatório.");
        }

        Content = content.Trim();
    }

    private void SetHours(decimal engineerHours, decimal technicianHours)
    {
        if (engineerHours < 0m)
        {
            throw new ArgumentException("Horas do engenheiro não podem ser negativas.");
        }

        if (technicianHours < 0m)
        {
            throw new ArgumentException("Horas do técnico não podem ser negativas.");
        }

        EngineerHours = Math.Round(engineerHours, 2, MidpointRounding.AwayFromZero);
        TechnicianHours = Math.Round(technicianHours, 2, MidpointRounding.AwayFromZero);
    }
}
