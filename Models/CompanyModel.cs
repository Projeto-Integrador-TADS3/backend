namespace Models;

public record CompanyDetails(
    string Name,
    string Cnpj,
    string? TradeName = null,
    string? StateRegistration = null,
    string? MunicipalRegistration = null,
    string? Email = null,
    string? Phone = null,
    string? Website = null,
    string? Segment = null,
    string? ZipCode = null,
    string? Street = null,
    string? Number = null,
    string? Complement = null,
    string? District = null,
    string? City = null,
    string? State = null,
    string? Address = null,
    string? Notes = null,
    string? DefaultPaymentTerms = null);

public class CompanyModel : BaseModel, IVersionedEntity
{
    public string Name { get; private set; } = string.Empty;
    public string TradeName { get; private set; } = string.Empty;
    public string Cnpj { get; private set; } = string.Empty;
    public string StateRegistration { get; private set; } = string.Empty;
    public string MunicipalRegistration { get; private set; } = string.Empty;
    public string Email { get; private set; } = string.Empty;
    public string Phone { get; private set; } = string.Empty;
    public string Website { get; private set; } = string.Empty;
    public string Segment { get; private set; } = string.Empty;
    public string ZipCode { get; private set; } = string.Empty;
    public string Street { get; private set; } = string.Empty;
    public string Number { get; private set; } = string.Empty;
    public string Complement { get; private set; } = string.Empty;
    public string District { get; private set; } = string.Empty;
    public string City { get; private set; } = string.Empty;
    public string State { get; private set; } = string.Empty;
    public string Address { get; private set; } = string.Empty;
    public string Notes { get; private set; } = string.Empty;
    public string DefaultPaymentTerms { get; private set; } = string.Empty;
    public int Version { get; private set; } = 1;

    public ICollection<ContactModel> Contacts { get; private set; } = new List<ContactModel>();
    public ICollection<ProposalModel> Proposals { get; private set; } = new List<ProposalModel>();

    public CompanyModel(CompanyDetails details)
    {
        Apply(details);
    }

    public CompanyModel(string name, string cnpj, string address)
        : this(new CompanyDetails(name, cnpj, Address: address))
    {
    }

    private CompanyModel()
    {
    }

    public void UpdateDetails(CompanyDetails details)
    {
        Apply(details);
        Touch();
    }

    public string FullAddress
    {
        get
        {
            if (string.IsNullOrWhiteSpace(Street) && string.IsNullOrWhiteSpace(City))
            {
                return Address;
            }

            var line1 = string.Join(", ", new[] { Street, Number, Complement }.Where(x => !string.IsNullOrWhiteSpace(x)));
            var cityState = string.Join("/", new[] { City, State }.Where(x => !string.IsNullOrWhiteSpace(x)));
            var parts = new[] { line1, District, cityState, string.IsNullOrWhiteSpace(ZipCode) ? string.Empty : $"CEP {ZipCode}" };
            return string.Join(" - ", parts.Where(x => !string.IsNullOrWhiteSpace(x)));
        }
    }

    public ContactModel? PrimaryContact => Contacts.OrderBy(x => x.CreatedAt).FirstOrDefault();

    public string EffectiveEmail => string.IsNullOrWhiteSpace(Email) ? PrimaryContact?.Email ?? string.Empty : Email;

    public string EffectivePhone => string.IsNullOrWhiteSpace(Phone) ? PrimaryContact?.Phone ?? string.Empty : Phone;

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

    public void IncrementVersion() => Version++;

    public object BuildVersionSnapshot() => new
    {
        Id,
        Version,
        Name,
        TradeName,
        Cnpj,
        StateRegistration,
        MunicipalRegistration,
        Email,
        Phone,
        Website,
        Segment,
        ZipCode,
        Street,
        Number,
        Complement,
        District,
        City,
        State,
        Address,
        Notes,
        DefaultPaymentTerms,
        Contacts = Contacts
            .OrderBy(x => x.CreatedAt)
            .Select(x => new { x.Id, x.Name, x.Email, x.Phone, x.Role })
            .ToList()
    };

    private void Apply(CompanyDetails details)
    {
        ArgumentNullException.ThrowIfNull(details);

        if (string.IsNullOrWhiteSpace(details.Name))
        {
            throw new ArgumentException("Razão social é obrigatória.");
        }

        if (string.IsNullOrWhiteSpace(details.Cnpj))
        {
            throw new ArgumentException("CNPJ é obrigatório.");
        }

        var state = TextRules.Clean(details.State).ToUpperInvariant();
        if (state.Length > 2)
        {
            throw new ArgumentException("UF deve ter 2 letras.");
        }

        Name = TextRules.Limit(details.Name, 120, "Razão social");
        Cnpj = TextRules.Limit(details.Cnpj, 18, "CNPJ");
        TradeName = TextRules.Limit(details.TradeName, 120, "Nome fantasia");
        StateRegistration = TextRules.Limit(details.StateRegistration, 30, "Inscrição estadual");
        MunicipalRegistration = TextRules.Limit(details.MunicipalRegistration, 30, "Inscrição municipal");
        Email = TextRules.OptionalEmail(details.Email, 180, "E-mail da empresa").ToLowerInvariant();
        Phone = TextRules.Limit(details.Phone, 30, "Telefone");
        Website = TextRules.Limit(details.Website, 200, "Site");
        Segment = TextRules.Limit(details.Segment, 120, "Segmento");
        ZipCode = TextRules.Limit(details.ZipCode, 10, "CEP");
        Street = TextRules.Limit(details.Street, 160, "Logradouro");
        Number = TextRules.Limit(details.Number, 20, "Número");
        Complement = TextRules.Limit(details.Complement, 120, "Complemento");
        District = TextRules.Limit(details.District, 120, "Bairro");
        City = TextRules.Limit(details.City, 120, "Cidade");
        State = state;
        Address = TextRules.Limit(details.Address, 255, "Endereço");
        Notes = TextRules.Clean(details.Notes);
        DefaultPaymentTerms = TextRules.Limit(details.DefaultPaymentTerms, 300, "Condição de pagamento padrão");
    }
}
