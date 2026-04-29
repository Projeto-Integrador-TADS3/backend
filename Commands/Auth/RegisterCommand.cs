namespace Commands.Auth;

using DTOs;
using MediatR;
using Models.Enums;

/// <summary>
/// Command para registrar novo usuário no sistema
/// </summary>
public class RegisterCommand : IRequest<UserAuthDto?>
{
    public string Name { get; set; }
    public string Email { get; set; }
    public string Cpf { get; set; }
    public string Password { get; set; }
    public UserRole Role { get; set; } = UserRole.Engenheiro;

    public RegisterCommand(string name, string email, string cpf, string password, UserRole role = UserRole.Engenheiro)
    {
        Name = name;
        Email = email;
        Cpf = cpf;
        Password = password;
        Role = role;
    }
}
