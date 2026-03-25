namespace Models;

public class ClientModel : BaseModel
{
    public string Name { get; private set; } = string.Empty;
    public string Cnpj { get; private set; } = string.Empty;
    public string Email { get; private set; } = string.Empty;
    public string Phone { get; private set; } = string.Empty;
    public string Address { get; private set; } = string.Empty;

    public ICollection<ProposalModel> Proposals { get; private set; } = new List<ProposalModel>();

    public ClientModel(string name, string cnpj, string email, string phone, string address)
    {
        SetName(name);
        SetCnpj(cnpj);
        SetEmail(email);
        SetPhone(phone);
        SetAddress(address);
    }

    private ClientModel()
    {
    }

    public void UpdateContactInfo(string name, string cnpj, string email, string phone, string address)
    {
        SetName(name);
        SetCnpj(cnpj);
        SetEmail(email);
        SetPhone(phone);
        SetAddress(address);
        Touch();
    }

    private void SetName(string name)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        Name = name.Trim();
    }

    private void SetCnpj(string cnpj)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(cnpj);
        Cnpj = cnpj.Trim();
    }

    private void SetEmail(string email)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(email);
        Email = email.Trim().ToLowerInvariant();
    }

    private void SetPhone(string phone)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(phone);
        Phone = phone.Trim();
    }

    private void SetAddress(string address)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(address);
        Address = address.Trim();
    }
}