namespace Commands.Auth;

using DTOs;
using MediatR;

public class RefreshTokenCommand : IRequest<LoginResponse?>
{
    public string RefreshToken { get; set; }

    public string? CreatedByIp { get; set; }

    public RefreshTokenCommand(string refreshToken, string? createdByIp = null)
    {
        RefreshToken = refreshToken;
        CreatedByIp = createdByIp;
    }
}
