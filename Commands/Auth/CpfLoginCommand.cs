namespace Commands.Auth;

using MediatR;
using DTOs;

/// <summary>
/// Command para autenticar engenheiro com CPF e senha
/// </summary>
public class CpfLoginCommand : IRequest<LoginResponse?>
{
    public string Cpf { get; set; }
    public string Password { get; set; }

    public CpfLoginCommand(string cpf, string password)
    {
        Cpf = cpf;
        Password = password;
    }
}
