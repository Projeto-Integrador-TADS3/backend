namespace Services;

using Data;
using DTOs;
using Microsoft.EntityFrameworkCore;
using Models;
using Utils;

/// <summary>
/// Serviço de autenticação com lógica de login, registro e validação de usuário
/// </summary>
public class AuthService
{
    private readonly AppDbContext _context;
    private readonly PasswordHasher _passwordHasher;
    private readonly TokenService _tokenService;
    private readonly Configuration.JwtSettings _jwtSettings;
    private readonly ILogger<AuthService> _logger;

    public AuthService(AppDbContext context, PasswordHasher passwordHasher, TokenService tokenService, Microsoft.Extensions.Options.IOptions<Configuration.JwtSettings> jwtSettings, ILogger<AuthService> logger)
    {
        _context = context;
        _passwordHasher = passwordHasher;
        _tokenService = tokenService;
        _jwtSettings = jwtSettings.Value;
        _logger = logger;
    }

    /// <summary>
    /// Autentica um usuário com email e senha
    /// </summary>
    /// <param name="email">Email do usuário</param>
    /// <param name="password">Senha em plain text</param>
    /// <returns>Usuário autenticado se as credenciais forem válidas, null caso contrário</returns>
    public async Task<UserModel?> AuthenticateAsync(string email, string password)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(email);
        ArgumentException.ThrowIfNullOrWhiteSpace(password);

        var user = await _context.Users.FirstOrDefaultAsync(u => u.Email == email.ToLower());

        if (user == null)
        {
            _logger.LogWarning("Login attempt failed: user '{Email}' not found", email);
            return null;
        }

        if (!_passwordHasher.VerifyPassword(password, user.PasswordHash))
        {
            _logger.LogWarning("Login attempt failed: invalid password for user '{Email}'", email);
            return null;
        }

        _logger.LogInformation("User '{Email}' authenticated successfully", email);
        return user;
    }

    /// <summary>
    /// Autentica um engenheiro com CPF e senha
    /// </summary>
    public async Task<UserModel?> AuthenticateByCpfAsync(string cpf, string password)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(cpf);
        ArgumentException.ThrowIfNullOrWhiteSpace(password);

        var cleanCpf = cpf.Trim().Replace(".", "").Replace("-", "");
        var user = await _context.Users.FirstOrDefaultAsync(u => u.Cpf == cleanCpf);

        if (user == null)
        {
            _logger.LogWarning("CPF login attempt failed: user with cpf '{Cpf}' not found", cleanCpf);
            return null;
        }

        if (!_passwordHasher.VerifyPassword(password, user.PasswordHash))
        {
            _logger.LogWarning("CPF login attempt failed: invalid password for cpf '{Cpf}'", cleanCpf);
            return null;
        }

        _logger.LogInformation("User with cpf '{Cpf}' authenticated successfully", cleanCpf);
        return user;
    }

    /// <summary>
    /// Registra novo usuário no sistema
    /// </summary>
    /// <param name="name">Nome do usuário</param>
    /// <param name="email">Email do usuário</param>
    /// <param name="password">Senha em plain text</param>
    /// <param name="role">Role padrão do usuário</param>
    /// <returns>Usuário criado se bem-sucedido</returns>
    public async Task<UserModel> RegisterAsync(string name, string email, string cpf, string password, Models.Enums.UserRole role)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentException.ThrowIfNullOrWhiteSpace(email);
        ArgumentException.ThrowIfNullOrWhiteSpace(cpf);
        ArgumentException.ThrowIfNullOrWhiteSpace(password);

        email = email.ToLower();

        // Verificar se email já existe
        var existingUser = await _context.Users.FirstOrDefaultAsync(u => u.Email == email);
        if (existingUser != null)
        {
            _logger.LogWarning("Registration failed: email '{Email}' already exists", email);
            throw new InvalidOperationException("Email already exists");
        }

        // Verificar se CPF já existe
        var cleanCpf = cpf.Trim().Replace(".", "").Replace("-", "");
        var existingCpf = await _context.Users.FirstOrDefaultAsync(u => u.Cpf == cleanCpf);
        if (existingCpf != null)
        {
            _logger.LogWarning("Registration failed: cpf '{Cpf}' already exists", cleanCpf);
            throw new InvalidOperationException("CPF already exists");
        }

        // Validar senha (mínimo 8 caracteres)
        if (password.Length < 8)
        {
            _logger.LogWarning("Registration failed: password must be at least 8 characters");
            throw new InvalidOperationException("Password must be at least 8 characters");
        }

        var passwordHash = _passwordHasher.HashPassword(password);
        var newUser = new UserModel(name, email, cleanCpf, passwordHash, role);

        _context.Users.Add(newUser);
        await _context.SaveChangesAsync();

        _logger.LogInformation("User '{Email}' registered successfully with role '{Role}'", email, role);
        return newUser;
    }

    /// <summary>
    /// Retorna um usuário pelo ID
    /// </summary>
    public async Task<UserModel?> GetUserByIdAsync(Guid userId)
    {
        return await _context.Users.FirstOrDefaultAsync(u => u.Id == userId);
    }

    private static string HashToken(string token)
    {
        using var sha = System.Security.Cryptography.SHA256.Create();
        var bytes = System.Text.Encoding.UTF8.GetBytes(token);
        var hash = sha.ComputeHash(bytes);
        return Convert.ToBase64String(hash);
    }

    public async Task SaveRefreshTokenAsync(UserModel user, string refreshTokenPlain, string? createdByIp)
    {
        var hash = HashToken(refreshTokenPlain);
        var expiresAt = DateTime.UtcNow.AddDays(_jwtSettings.RefreshTokenExpirationDays);
        var entity = new Models.RefreshToken(hash, expiresAt, createdByIp, user.Id);
        _context.RefreshTokens.Add(entity);
        await _context.SaveChangesAsync();
    }

    public async Task<Models.RefreshToken?> GetRefreshTokenByPlainAsync(string refreshTokenPlain)
    {
        var hash = HashToken(refreshTokenPlain);
        return await _context.RefreshTokens.FirstOrDefaultAsync(t => t.TokenHash == hash);
    }

    public async Task RotateRefreshTokenAsync(Models.RefreshToken currentToken, string newRefreshPlain, string? createdByIp)
    {
        // create new
        var newHash = HashToken(newRefreshPlain);
        var expiresAt = DateTime.UtcNow.AddDays(_jwtSettings.RefreshTokenExpirationDays);
        var newToken = new Models.RefreshToken(newHash, expiresAt, createdByIp, currentToken.UserId);
        // revoke current and reference the new token hash
        currentToken.Revoke(createdByIp, newHash);
        _context.RefreshTokens.Add(newToken);
        await _context.SaveChangesAsync();
    }
}
