namespace Models;

public class ContactModel : BaseModel
{
    public Guid CompanyId { get; private set; }
    public CompanyModel? Company { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public string Email { get; private set; } = string.Empty;
    public string Phone { get; private set; } = string.Empty;
    public string Role { get; private set; } = string.Empty;

    public ContactModel(Guid companyId, string name, string email, string phone, string? role = null)
    {
        SetCompanyId(companyId);
        UpdateDetails(name, email, phone, role);
    }

    private ContactModel()
    {
    }

    public void UpdateDetails(string name, string email, string phone, string? role = null)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("Nome do contato é obrigatório.");
        }

        if (string.IsNullOrWhiteSpace(email))
        {
            throw new ArgumentException("E-mail do contato é obrigatório.");
        }

        if (!TextRules.IsEmail(email))
        {
            throw new ArgumentException($"E-mail do contato \"{name.Trim()}\" é inválido.");
        }

        if (string.IsNullOrWhiteSpace(phone))
        {
            throw new ArgumentException("Telefone do contato é obrigatório.");
        }

        Name = name.Trim();
        Email = email.Trim().ToLowerInvariant();
        Phone = phone.Trim();
        Role = role?.Trim() ?? string.Empty;
        Touch();
    }

    private void SetCompanyId(Guid companyId)
    {
        if (companyId == Guid.Empty)
        {
            throw new ArgumentException("Empresa é obrigatória.");
        }

        CompanyId = companyId;
    }
}
