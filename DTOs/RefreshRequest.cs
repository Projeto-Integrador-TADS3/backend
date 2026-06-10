namespace DTOs;

/// <summary>
/// Request para renovar tokens usando refresh token
/// </summary>
public class RefreshRequest
{
    public string RefreshToken { get; set; } = string.Empty;
}
