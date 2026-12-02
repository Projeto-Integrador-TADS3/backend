namespace Models;

/// <summary>
/// Modelo de equipamento que pertence a um fabricante. Não tem tela própria:
/// é sugerido ao digitar o modelo do equipamento e criado quando o nome digitado ainda não existe.
/// </summary>
public class ManufacturerModelEntry : BaseModel
{
    public const int NameMaxLength = 120;

    public Guid ManufacturerId { get; private set; }
    public ManufacturerModel? Manufacturer { get; private set; }
    public string Name { get; private set; } = string.Empty;

    public ManufacturerModelEntry(Guid manufacturerId, string name)
    {
        if (manufacturerId == Guid.Empty)
        {
            throw new ArgumentException("Fabricante é obrigatório.");
        }

        ManufacturerId = manufacturerId;
        Name = Normalize(name);
    }

    private ManufacturerModelEntry()
    {
    }

    public static string Normalize(string? name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("Modelo é obrigatório.");
        }

        var normalized = name.Trim();
        if (normalized.Length > NameMaxLength)
        {
            throw new ArgumentException($"Modelo não pode exceder {NameMaxLength} caracteres.");
        }

        return normalized;
    }
}
