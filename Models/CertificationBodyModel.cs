namespace Models;

using Models.Enums;

public class CertificationBodyModel : BaseModel, IVersionedEntity
{
    public string Name { get; private set; } = string.Empty;
    public CertificationBodyType Type { get; private set; } = CertificationBodyType.OCD;
    public string Email { get; private set; } = string.Empty;
    public string Phone { get; private set; } = string.Empty;
    public bool IsActive { get; private set; } = true;
    public int Version { get; private set; } = 1;

    public CertificationBodyModel(string name, CertificationBodyType type, string? email, string? phone, bool isActive = true)
    {
        Update(name, type, email, phone, isActive);
    }

    private CertificationBodyModel()
    {
    }

    public void Update(string name, CertificationBodyType type, string? email, string? phone, bool isActive)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("Nome do organismo é obrigatório.");
        }

        if (!Enum.IsDefined(type))
        {
            throw new ArgumentException("Tipo de organismo inválido.");
        }

        Name = TextRules.Limit(name, 120, "Nome do organismo");
        Type = type;
        Email = TextRules.Limit(email, 180, "E-mail").ToLowerInvariant();
        Phone = TextRules.Limit(phone, 30, "Telefone");
        IsActive = isActive;
        Touch();
    }

    public void IncrementVersion() => Version++;

    public object BuildVersionSnapshot() => new { Id, Version, Name, Type, Email, Phone, IsActive };
}
