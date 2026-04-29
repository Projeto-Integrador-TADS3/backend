namespace DTOs;

/// <summary>
/// Response após login bem-sucedido
/// </summary>
public class LoginResponse
{
    /// <summary>
    /// JWT access token para autenticação em requisições
    /// </summary>
    public string Token { get; set; } = string.Empty;

    /// <summary>
    /// Refresh token para renovar o JWT quando expirar
    /// </summary>
    public string RefreshToken { get; set; } = string.Empty;

    /// <summary>
    /// Dados do usuário autenticado
    /// </summary>
    public UserAuthDto User { get; set; } = null!;

    /// <summary>
    /// Tempo em segundos até o JWT expirar
    /// </summary>
    public long ExpiresIn { get; set; }
}

/// <summary>
/// Informações do usuário retornadas após autenticação
/// </summary>
public class UserAuthDto
{
    /// <summary>
    /// ID único do usuário
    /// </summary>
    public Guid Id { get; set; }

    /// <summary>
    /// Nome do usuário
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Email do usuário
    /// </summary>
    public string Email { get; set; } = string.Empty;

    /// <summary>
    /// Role/perfil do usuário (Admin, Comercial, Engenheiro)
    /// </summary>
    public string Role { get; set; } = string.Empty;

    /// <summary>
    /// CPF do usuário (apenas dígitos)
    /// </summary>
    public string Cpf { get; set; } = string.Empty;
}
