namespace Models;

using Models.Enums;

public class UserModel : BaseModel
{
    public string Name { get; private set; } = string.Empty;
    public string Email { get; private set; } = string.Empty;
    public string PasswordHash { get; private set; } = string.Empty;
    public UserRole Role { get; private set; }

    public ICollection<ProposalModel> Proposals { get; private set; } = new List<ProposalModel>();
    public ICollection<RefreshToken> RefreshTokens { get; private set; } = new List<RefreshToken>();

    public UserModel(string name, string email, string passwordHash, UserRole role)
    {
        SetName(name);
        SetEmail(email);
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
