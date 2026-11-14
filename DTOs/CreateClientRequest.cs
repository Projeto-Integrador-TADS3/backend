namespace DTOs;

using Models;

public class CreateClientRequest
{
    public string Name { get; set; } = string.Empty;
    public string? TradeName { get; set; }
    public string Cnpj { get; set; } = string.Empty;
    public string? StateRegistration { get; set; }
    public string? MunicipalRegistration { get; set; }
    public string? Email { get; set; }
    public string? Phone { get; set; }
    public string? Website { get; set; }
    public string? Segment { get; set; }
    public string? ZipCode { get; set; }
    public string? Street { get; set; }
    public string? Number { get; set; }
    public string? Complement { get; set; }
    public string? District { get; set; }
    public string? City { get; set; }
    public string? State { get; set; }
    public string? Address { get; set; }
    public string? Notes { get; set; }
    public string? DefaultPaymentTerms { get; set; }
    public List<ContactRequest>? Contacts { get; set; }

    public CompanyDetails ToDetails() => new(
        Name,
        Cnpj,
        TradeName,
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
        DefaultPaymentTerms);
}
