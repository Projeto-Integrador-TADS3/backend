namespace Models;

public class CompanyModel : BaseModel
{
    public string Name { get; private set; } = string.Empty;
    public string Cnpj { get; private set; } = string.Empty;
    public string Address { get; private set; } = string.Empty;

    public ICollection<ContactModel> Contacts { get; private set; } = new List<ContactModel>();
    public ICollection<ProposalModel> Proposals { get; private set; } = new List<ProposalModel>();

    public CompanyModel(string name, string cnpj, string address)
    {
        SetName(name);
        SetCnpj(cnpj);
        SetAddress(address);
    }

    private CompanyModel()
    {
    }

    public void UpdateDetails(string name, string cnpj, string address)
    {
        SetName(name);
        SetCnpj(cnpj);
        SetAddress(address);
        Touch();
    }

    public ContactModel AddContact(string name, string email, string phone, string? role = null)
    {
        var contact = new ContactModel(Id, name, email, phone, role);
        Contacts.Add(contact);
        Touch();
        return contact;
    }

    public void ReplaceContacts(IEnumerable<ContactModel> contacts)
    {
        ArgumentNullException.ThrowIfNull(contacts);

        Contacts.Clear();
        foreach (var contact in contacts)
        {
            Contacts.Add(contact);
        }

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

    private void SetAddress(string address)
    {
        if (string.IsNullOrWhiteSpace(address))
        {
            throw new ArgumentException("Endereço é obrigatório.");
        }

        Address = address.Trim();
    }
}
