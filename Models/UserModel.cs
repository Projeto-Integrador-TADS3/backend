namespace Models;

using System.Linq;
using Models.Enums;

public class UserModel : BaseModel
{
    public string Name { get; private set; } = string.Empty;
    public string Email { get; private set; } = string.Empty;
    public string Cpf { get; private set; } = string.Empty;
    public string PasswordHash { get; private set; } = string.Empty;
    public UserRole Role { get; private set; }

    public ICollection<ProposalModel> Proposals { get; private set; } = new List<ProposalModel>();
    public ICollection<RefreshToken> RefreshTokens { get; private set; } = new List<RefreshToken>();

    public UserModel(string name, string email, string cpf, string passwordHash, UserRole role)
    {
        SetName(name);
        SetEmail(email);
        SetCpf(cpf);
        SetPasswordHash(passwordHash);
        SetRole(role);
    }

    private UserModel()
    {
    }

    public void UpdateProfile(string name, string email)
    {
        SetName(name);
        SetEmail(email);
        Touch();
    }

    public void UpdateCpf(string cpf)
    {
        SetCpf(cpf);
        Touch();
    }

    public void UpdatePassword(string passwordHash)
    {
        SetPasswordHash(passwordHash);
        Touch();
    }

    public void UpdateRole(UserRole role)
    {
        SetRole(role);
        Touch();
    }

    private void SetName(string name)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        Name = name.Trim();
    }

    private void SetEmail(string email)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(email);
        Email = email.Trim().ToLowerInvariant();
    }

    private void SetCpf(string cpf)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(cpf);
        var clean = cpf.Trim().Replace(".", "").Replace("-", "");
        if (clean.Length != 11 || !clean.All(char.IsDigit))
            throw new ArgumentException("CPF deve conter 11 dígitos numéricos.", nameof(cpf));
        Cpf = clean;
    }

    private void SetPasswordHash(string passwordHash)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(passwordHash);
        PasswordHash = passwordHash.Trim();
    }

    private void SetRole(UserRole role)
    {
        if (!Enum.IsDefined(typeof(UserRole), role))
        {
            throw new ArgumentOutOfRangeException(nameof(role));
        }

        Role = role;
    }
}
