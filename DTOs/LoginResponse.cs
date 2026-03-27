namespace DTOs;

public class LoginResponse
{
    public string Token { get; set; } = string.Empty;
    public UserAuthDto User { get; set; } = null!;
    public long ExpiresIn { get; set; }
}

public class UserAuthDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;
}
