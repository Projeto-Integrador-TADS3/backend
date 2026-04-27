namespace Commands.Auth;

using MediatR;
using DTOs;

/// <summary>
/// Command para autenticar usuário com email e senha
/// </summary>
public class LoginCommand : IRequest<LoginResponse?>
{
    public string Email { get; set; }
    public string Password { get; set; }

    public LoginCommand(string email, string password)
    {
        Email = email;
        Password = password;
    }
}
