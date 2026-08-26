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
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("Nome é obrigatório.");
        }

        Name = name.Trim();
    }

    private void SetEmail(string email)
    {
        if (string.IsNullOrWhiteSpace(email))
        {
            throw new ArgumentException("E-mail é obrigatório.");
        }

        Email = email.Trim().ToLowerInvariant();
    }

    private void SetCpf(string cpf)
    {
        if (string.IsNullOrWhiteSpace(cpf))
        {
            throw new ArgumentException("CPF é obrigatório.");
        }

        var clean = cpf.Trim().Replace(".", "").Replace("-", "");
        if (clean.Length != 11 || !clean.All(char.IsDigit))
            throw new ArgumentException("CPF deve conter 11 dígitos numéricos.");
        Cpf = clean;
    }

    private void SetPasswordHash(string passwordHash)
    {
        if (string.IsNullOrWhiteSpace(passwordHash))
        {
            throw new ArgumentException("Hash de senha é obrigatório.");
        }

        PasswordHash = passwordHash.Trim();
    }

    private void SetRole(UserRole role)
    {
        if (!Enum.IsDefined(typeof(UserRole), role))
        {
            throw new ArgumentException("Papel de usuário inválido.");
        }

        Role = role;
    }
}
