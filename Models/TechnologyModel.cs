namespace Models;

/// <summary>
/// Catálogo de tecnologias. Toda tecnologia digitada em um equipamento é salva aqui
/// e passa a aparecer no dropdown de seleção de equipamentos e serviços.
/// </summary>
public class TechnologyModel : BaseModel
{
    public const int NameMaxLength = 120;

    public string Name { get; private set; } = string.Empty;

    public TechnologyModel(string name)
    {
        Name = Normalize(name);
    }

    private TechnologyModel()
    {
    }

    public static string Normalize(string? name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("Nome da tecnologia é obrigatório.");
        }

        var normalized = name.Trim();
        if (normalized.Length > NameMaxLength)
        {
            throw new ArgumentException($"Nome da tecnologia não pode exceder {NameMaxLength} caracteres.");
        }

        return normalized;
    }
}
