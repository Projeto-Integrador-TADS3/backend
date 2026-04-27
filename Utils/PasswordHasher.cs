namespace Utils;

using BCrypt.Net;

/// <summary>
/// Serviço para hash e verificação segura de senhas usando BCrypt
/// </summary>
public class PasswordHasher
{
    private const int WorkFactor = 12; // Nível de dificuldade (10-12 é recomendado)

    /// <summary>
    /// Gera um hash seguro da senha
    /// </summary>
    /// <param name="password">Senha em plain text</param>
    /// <returns>Hash da senha usando BCrypt</returns>
    public string HashPassword(string password)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(password);
        return BCrypt.HashPassword(password, workFactor: WorkFactor);
    }

    /// <summary>
    /// Verifica se a senha plain text corresponde ao hash armazenado
    /// </summary>
    /// <param name="password">Senha em plain text</param>
    /// <param name="hash">Hash armazenado no banco de dados</param>
    /// <returns>True se a senha corresponde ao hash, false caso contrário</returns>
    public bool VerifyPassword(string password, string hash)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(password);
        ArgumentException.ThrowIfNullOrWhiteSpace(hash);
        
        return BCrypt.Verify(password, hash);
    }
}
