namespace Models;

public class UserModel : BaseModel
{
    public string Name { get; private set; } = string.Empty;
    public string Email { get; private set; } = string.Empty;
    public string PasswordHash { get; private set; } = string.Empty;

    public UserModel(string name, string email, string passwordHash)
    {
        Name = name;
        Email = email;
        PasswordHash = passwordHash;
    }

    private UserModel()
    {
    }

    public void UpdateProfile(string name, string email)
    {
        Name = name;
        Email = email;
        Touch();
    }

    public void UpdatePassword(string passwordHash)
    {
        PasswordHash = passwordHash;
        Touch();
    }
}
