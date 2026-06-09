namespace Controllers;

using Commands.Auth;
using DTOs;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using Models.Enums;

/// <summary>
/// Controller responsável pela autenticação e autorização de usuários
/// </summary>
[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
public class AuthController : ControllerBase
{
    private readonly IMediator _mediator;
    private readonly ILogger<AuthController> _logger;

    public AuthController(IMediator mediator, ILogger<AuthController> logger)
    {
        _mediator = mediator;
        _logger = logger;
    }

    /// <summary>
    /// Autentica um usuário com email e senha
    /// </summary>
    /// <param name="request">Email e senha do usuário</param>
    /// <returns>Token JWT, Refresh Token e dados do usuário</returns>
    /// <response code="200">Login realizado com sucesso</response>
    /// <response code="400">Email ou senha inválidos</response>
    /// <response code="401">Credenciais incorretas</response>
    [HttpPost("login")]
    [ProducesResponseType(statusCode: 200, type: typeof(LoginResponse))]
    [ProducesResponseType(statusCode: 401, type: typeof(ProblemDetails))]
    public async Task<ActionResult<LoginResponse>> Login([FromBody] LoginRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Email) || string.IsNullOrWhiteSpace(request.Password))
        {
            _logger.LogWarning("Login attempt with invalid input");
            return BadRequest(new { message = "Email and password are required" });
        }

        var command = new LoginCommand(request.Email, request.Password);
        var result = await _mediator.Send(command);

        if (result == null)
        {
            return Unauthorized(new { message = "Invalid email or password" });
        }

        return Ok(result);
    }

    /// <summary>
    /// Autentica um engenheiro com CPF e senha
    /// </summary>
    /// <param name="request">CPF e senha do engenheiro</param>
    /// <returns>Token JWT, Refresh Token e dados do usuário</returns>
    /// <response code="200">Login realizado com sucesso</response>
    /// <response code="400">CPF ou senha inválidos</response>
    /// <response code="401">Credenciais incorretas</response>
    [HttpPost("login/cpf")]
    [ProducesResponseType(statusCode: 200, type: typeof(LoginResponse))]
    [ProducesResponseType(statusCode: 401, type: typeof(ProblemDetails))]
    public async Task<ActionResult<LoginResponse>> LoginCpf([FromBody] CpfLoginRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Cpf) || string.IsNullOrWhiteSpace(request.Password))
        {
            return BadRequest(new { message = "CPF e senha são obrigatórios" });
        }

        var command = new CpfLoginCommand(request.Cpf, request.Password);
        var result = await _mediator.Send(command);

        if (result == null)
        {
            return Unauthorized(new { message = "CPF ou senha inválidos" });
        }

        return Ok(result);
    }

    /// <summary>
    /// Renova tokens usando refresh token
    /// </summary>
    [HttpPost("refresh")]
    [ProducesResponseType(statusCode: 200, type: typeof(LoginResponse))]
    [ProducesResponseType(statusCode: 400, type: typeof(ProblemDetails))]
    public async Task<ActionResult<LoginResponse>> Refresh([FromBody] DTOs.RefreshRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.RefreshToken))
        {
            return BadRequest(new { message = "Refresh token is required" });
        }

        var command = new Commands.Auth.RefreshTokenCommand(request.RefreshToken, null);
        var result = await _mediator.Send(command);

        if (result == null)
        {
            return BadRequest(new { message = "Invalid or expired refresh token" });
        }

        return Ok(result);
    }

    /// <summary>
    /// Registra um novo usuário no sistema
    /// </summary>
    /// <param name="request">Dados do novo usuário (name, email, password)</param>
    /// <returns>Dados do usuário criado</returns>
    /// <response code="201">Usuário registrado com sucesso</response>
    /// <response code="400">Dados inválidos</response>
    /// <response code="409">Email ou CPF já existe</response>
    [HttpPost("register")]
    [ProducesResponseType(statusCode: 201, type: typeof(UserAuthDto))]
    [ProducesResponseType(statusCode: 400, type: typeof(ProblemDetails))]
    [ProducesResponseType(statusCode: 409, type: typeof(ProblemDetails))]
    public async Task<ActionResult<UserAuthDto>> Register([FromBody] RegisterRequest request)
    {
        // Validações básicas
        if (string.IsNullOrWhiteSpace(request.Name) ||
            string.IsNullOrWhiteSpace(request.Email) ||
            string.IsNullOrWhiteSpace(request.Cpf) ||
            string.IsNullOrWhiteSpace(request.Password))
        {
            return BadRequest(new { message = "Name, email, CPF and password are required" });
        }

        // Validar força da senha
        if (request.Password.Length < 8)
        {
            return BadRequest(new { message = "Password must be at least 8 characters" });
        }

        // Validar confirmação de senha (se fornecida)
        if (!string.IsNullOrEmpty(request.ConfirmPassword) && request.Password != request.ConfirmPassword)
        {
            return BadRequest(new { message = "Passwords do not match" });
        }

        // Validar formato de email
        try
        {
            var addr = new System.Net.Mail.MailAddress(request.Email);
            if (addr.Address != request.Email)
            {
                return BadRequest(new { message = "Invalid email format" });
            }
        }
        catch
        {
            return BadRequest(new { message = "Invalid email format" });
        }

        if (!Enum.TryParse<UserRole>(request.Role, ignoreCase: true, out var role))
        {
            return BadRequest(new { message = "Invalid role. Use Admin, Comercial or Engenheiro" });
        }

        try
        {
            var command = new RegisterCommand(request.Name, request.Email, request.Cpf, request.Password, role);
            var result = await _mediator.Send(command);

            if (result == null)
            {
                return Conflict(new { message = "Registration failed" });
            }

            // Return 201 Created with location to user resource
            var location = $"/api/users/{result.Id}";
            return Created(location, result);
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { message = ex.Message });
        }
    }
}
