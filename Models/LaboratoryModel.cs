namespace Models;

public class LaboratoryModel : BaseModel
{
    public string Name { get; private set; } = string.Empty;
    public bool IsActive { get; private set; } = true;

    public LaboratoryModel(string name, bool isActive = true)
    {
        Update(name, isActive);
    }

    private LaboratoryModel()
    {
    }

    public void Update(string name, bool isActive)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("Nome do laboratório é obrigatório.");
        }

        Name = TextRules.Limit(name, 120, "Nome do laboratório");
        IsActive = isActive;
        Touch();
    }
}
