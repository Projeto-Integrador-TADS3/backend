namespace Commands.Auth;

using Configuration;
using DTOs;
using MediatR;
using Microsoft.Extensions.Options;
using Services;

/// <summary>
/// Handler para login de engenheiro via CPF
/// </summary>
public class CpfLoginCommandHandler : IRequestHandler<CpfLoginCommand, LoginResponse?>
{
    private readonly AuthService _authService;
    private readonly TokenService _tokenService;
    private readonly JwtSettings _jwtSettings;
    private readonly ILogger<CpfLoginCommandHandler> _logger;

    public CpfLoginCommandHandler(AuthService authService, TokenService tokenService, IOptions<JwtSettings> jwtSettings, ILogger<CpfLoginCommandHandler> logger)
    {
        _authService = authService;
        _tokenService = tokenService;
        _jwtSettings = jwtSettings.Value;
        _logger = logger;
    }

    public async Task<LoginResponse?> Handle(CpfLoginCommand request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Cpf) || string.IsNullOrWhiteSpace(request.Password))
        {
            _logger.LogWarning("CPF login failed: cpf or password is empty");
            return null;
        }

        var user = await _authService.AuthenticateByCpfAsync(request.Cpf, request.Password);
        if (user == null)
        {
            _logger.LogWarning("CPF login failed for cpf: {Cpf}", request.Cpf);
            return null;
        }

        var accessToken = _tokenService.GenerateAccessToken(user);
        var refreshToken = _tokenService.GenerateRefreshToken();

        await _authService.SaveRefreshTokenAsync(user, refreshToken, null);

        var response = new LoginResponse
        {
            Token = accessToken,
            RefreshToken = refreshToken,
            ExpiresIn = _jwtSettings.AccessTokenExpirationMinutes * 60,
            User = new UserAuthDto
            {
                Id = user.Id,
                Name = user.Name,
                Email = user.Email,
                Role = user.Role.ToString(),
                Cpf = user.Cpf
            }
        };

        _logger.LogInformation("Engineer {UserId} logged in via CPF successfully", user.Id);
        return response;
    }
}
