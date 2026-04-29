namespace Commands.Auth;

using DTOs;
using MediatR;
using Services;

/// <summary>
/// Handler para registrar novo usuário
/// </summary>
public class RegisterCommandHandler : IRequestHandler<RegisterCommand, UserAuthDto?>
{
    private readonly AuthService _authService;
    private readonly ILogger<RegisterCommandHandler> _logger;

    public RegisterCommandHandler(AuthService authService, ILogger<RegisterCommandHandler> logger)
    {
        _authService = authService;
        _logger = logger;
    }

    public async Task<UserAuthDto?> Handle(RegisterCommand request, CancellationToken cancellationToken)
    {
        // Validar entrada
        if (string.IsNullOrWhiteSpace(request.Name) ||
            string.IsNullOrWhiteSpace(request.Email) ||
            string.IsNullOrWhiteSpace(request.Cpf) ||
            string.IsNullOrWhiteSpace(request.Password))
        {
            _logger.LogWarning("Register failed: invalid input data");
            return null;
        }

        // Registrar usuário
        var user = await _authService.RegisterAsync(request.Name, request.Email, request.Cpf, request.Password, request.Role);
        
        if (user == null)
        {
            _logger.LogWarning("Register failed for email: {Email}", request.Email);
            return null;
        }

        _logger.LogInformation("User {UserId} registered successfully", user.Id);

        return new UserAuthDto
        {
            Id = user.Id,
            Name = user.Name,
            Email = user.Email,
            Role = user.Role.ToString(),
            Cpf = user.Cpf
        };
    }
}
