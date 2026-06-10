namespace Commands.Auth;

using DTOs;
using MediatR;
using Services;
using System.Security.Cryptography;
using System.Text;

public class RefreshTokenCommandHandler : IRequestHandler<RefreshTokenCommand, LoginResponse?>
{
    private readonly AuthService _authService;
    private readonly TokenService _tokenService;
    private readonly ILogger<RefreshTokenCommandHandler> _logger;

    public RefreshTokenCommandHandler(AuthService authService, TokenService tokenService, ILogger<RefreshTokenCommandHandler> logger)
    {
        _authService = authService;
        _tokenService = tokenService;
        _logger = logger;
    }

    public async Task<LoginResponse?> Handle(RefreshTokenCommand request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.RefreshToken))
        {
            _logger.LogWarning("Refresh token missing");
            return null;
        }

        var tokenRecord = await _authService.GetRefreshTokenByPlainAsync(request.RefreshToken);
        if (tokenRecord == null || !tokenRecord.IsActive)
        {
            _logger.LogWarning("Refresh token invalid or inactive");
            return null;
        }

        var user = await _authService.GetUserByIdAsync(tokenRecord.UserId);
        if (user == null)
        {
            _logger.LogWarning("User not found for refresh token");
            return null;
        }

        // gerar novos tokens
        var accessToken = _tokenService.GenerateAccessToken(user);
        var newRefresh = _tokenService.GenerateRefreshToken();

        // rotacionar: revogar antigo e salvar novo
        await _authService.RotateRefreshTokenAsync(tokenRecord, newRefresh, request.CreatedByIp);

        var response = new LoginResponse
        {
            Token = accessToken,
            RefreshToken = newRefresh,
            ExpiresIn = 60 * 60, // fallback, TokenService doesn't expose expiry minutes here
            User = new DTOs.UserAuthDto
            {
                Id = user.Id,
                Name = user.Name,
                Email = user.Email,
                Role = user.Role.ToString()
            }
        };

        _logger.LogInformation("Refresh token rotated for user {UserId}", user.Id);
        return response;
    }
}
