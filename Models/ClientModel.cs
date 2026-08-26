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
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("Nome é obrigatório.");
        }

        Name = name.Trim();
    }

    private void SetCnpj(string cnpj)
    {
        if (string.IsNullOrWhiteSpace(cnpj))
        {
            throw new ArgumentException("CNPJ é obrigatório.");
        }

        Cnpj = cnpj.Trim();
    }

    private void SetEmail(string email)
    {
        if (string.IsNullOrWhiteSpace(email))
        {
            throw new ArgumentException("E-mail é obrigatório.");
        }

        Email = email.Trim().ToLowerInvariant();
    }

    private void SetPhone(string phone)
    {
        if (string.IsNullOrWhiteSpace(phone))
        {
            throw new ArgumentException("Telefone é obrigatório.");
        }

        Phone = phone.Trim();
    }

    private void SetAddress(string address)
    {
        if (string.IsNullOrWhiteSpace(address))
        {
            throw new ArgumentException("Endereço é obrigatório.");
        }

        Address = address.Trim();
    }
}