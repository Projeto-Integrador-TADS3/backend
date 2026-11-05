namespace Models;

/// <summary>Dados cadastrais do cliente (tudo opcional, exceto razão social e CNPJ).</summary>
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
    string? Notes = null);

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

    /// <summary>Endereço montado a partir dos campos estruturados (ou o endereço livre legado).</summary>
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

    /// <summary>E-mail da empresa; se vazio, o do contato principal.</summary>
    public string EffectiveEmail => string.IsNullOrWhiteSpace(Email) ? PrimaryContact?.Email ?? string.Empty : Email;

    /// <summary>Telefone da empresa; se vazio, o do contato principal.</summary>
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

        var state = Clean(details.State).ToUpperInvariant();
        if (state.Length > 2)
        {
            throw new ArgumentException("UF deve ter 2 letras.");
        }

        Name = Limit(details.Name, 120, "Razão social");
        Cnpj = Limit(details.Cnpj, 18, "CNPJ");
        TradeName = Limit(details.TradeName, 120, "Nome fantasia");
        StateRegistration = Limit(details.StateRegistration, 30, "Inscrição estadual");
        MunicipalRegistration = Limit(details.MunicipalRegistration, 30, "Inscrição municipal");
        Email = Limit(details.Email, 180, "E-mail").ToLowerInvariant();
        Phone = Limit(details.Phone, 30, "Telefone");
        Website = Limit(details.Website, 200, "Site");
        Segment = Limit(details.Segment, 120, "Segmento");
        ZipCode = Limit(details.ZipCode, 10, "CEP");
        Street = Limit(details.Street, 160, "Logradouro");
        Number = Limit(details.Number, 20, "Número");
        Complement = Limit(details.Complement, 120, "Complemento");
        District = Limit(details.District, 120, "Bairro");
        City = Limit(details.City, 120, "Cidade");
        State = state;
        Address = Limit(details.Address, 255, "Endereço");
        Notes = Clean(details.Notes);
    }

    private static string Clean(string? value) => (value ?? string.Empty).Trim();

    private static string Limit(string? value, int max, string field)
    {
        var clean = Clean(value);
        if (clean.Length > max)
        {
            throw new ArgumentException($"{field} não pode exceder {max} caracteres.");
        }

        return clean;
    }
}
