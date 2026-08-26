namespace Models;

public class CriticalAnalysisModel : BaseModel
{
    public string Title { get; private set; } = string.Empty;
    public string Content { get; private set; } = string.Empty;

    public ICollection<EquipmentModel> Equipments { get; private set; } = new List<EquipmentModel>();

    public CriticalAnalysisModel(string title, string content)
    {
        SetTitle(title);
        SetContent(content);
    }

    private CriticalAnalysisModel()
    {
    }

    public void UpdateDetails(string title, string content)
    {
        SetTitle(title);
        SetContent(content);
        Touch();
    }

    private void SetTitle(string title)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(title);
        Title = title.Trim();
    }

    private void SetContent(string content)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(content);
        Content = content.Trim();
    }
}
