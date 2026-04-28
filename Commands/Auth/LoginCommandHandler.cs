namespace Commands.Auth;

using Configuration;
using DTOs;
using MediatR;
using Microsoft.Extensions.Options;
using Services;

/// <summary>
/// Handler para executar login do usuário
/// </summary>
public class LoginCommandHandler : IRequestHandler<LoginCommand, LoginResponse?>
{
    private readonly AuthService _authService;
    private readonly TokenService _tokenService;
    private readonly JwtSettings _jwtSettings;
    private readonly ILogger<LoginCommandHandler> _logger;

    public LoginCommandHandler(AuthService authService, TokenService tokenService, IOptions<JwtSettings> jwtSettings, ILogger<LoginCommandHandler> logger)
    {
        _authService = authService;
        _tokenService = tokenService;
        _jwtSettings = jwtSettings.Value;
        _logger = logger;
    }

    public async Task<LoginResponse?> Handle(LoginCommand request, CancellationToken cancellationToken)
    {
        // Validar entrada
        if (string.IsNullOrWhiteSpace(request.Email) || string.IsNullOrWhiteSpace(request.Password))
        {
            _logger.LogWarning("Login failed: email or password is empty");
            return null;
        }

        // Autenticar usuário
        var user = await _authService.AuthenticateAsync(request.Email, request.Password);
        if (user == null)
        {
            _logger.LogWarning("Login failed for email: {Email}", request.Email);
            return null;
        }

        // Gerar tokens
        var accessToken = _tokenService.GenerateAccessToken(user);
        var refreshToken = _tokenService.GenerateRefreshToken();

        // Armazenar refreshToken no banco com expiração
        await _authService.SaveRefreshTokenAsync(user, refreshToken, null);

        // Preparar response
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

        _logger.LogInformation("User {UserId} logged in successfully", user.Id);
        return response;
    }
}
