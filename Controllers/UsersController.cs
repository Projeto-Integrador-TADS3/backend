namespace Controllers;

using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Services;
using DTOs;
using Data;
using Models.Enums;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
public class UsersController : ControllerBase
{
    private readonly AuthService _authService;
    private readonly AppDbContext _context;

    public UsersController(AuthService authService, AppDbContext context)
    {
        _authService = authService;
        _context = context;
    }

    [HttpGet]
    [Authorize]
    [ProducesResponseType(statusCode: 200, type: typeof(IEnumerable<UserAuthDto>))]
    public async Task<ActionResult<IEnumerable<UserAuthDto>>> GetAll()
    {
        // A lista alimenta filtros (ex.: responsável); CPF é dado pessoal e só o Admin vê.
        var isAdmin = User.IsInRole("Admin");
        var users = await _context.Users
            .AsNoTracking()
            .OrderBy(u => u.Name)
            .Select(user => new UserAuthDto
            {
                Id = user.Id,
                Name = user.Name,
                Email = user.Email,
                Role = user.Role.ToString(),
                Cpf = isAdmin ? user.Cpf : string.Empty
            })
            .ToListAsync();

        return Ok(users);
    }

    [HttpGet("{id}")]
    [Authorize]
    [ProducesResponseType(statusCode: 200, type: typeof(UserAuthDto))]
    [ProducesResponseType(statusCode: 404, type: typeof(ProblemDetails))]
    public async Task<ActionResult<UserAuthDto>> GetById([FromRoute] Guid id)
    {
        var isSelf = User.FindFirst(ClaimTypes.NameIdentifier)?.Value == id.ToString();
        if (!isSelf && !User.IsInRole("Admin"))
        {
            return Forbid();
        }

        var user = await _authService.GetUserByIdAsync(id);
        if (user == null) return NotFound(new { message = "Usuário não encontrado" });

        var dto = new UserAuthDto
        {
            Id = user.Id,
            Name = user.Name,
            Email = user.Email,
            Role = user.Role.ToString(),
            Cpf = user.Cpf
        };

        return Ok(dto);
    }

    [HttpPut("{id}")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(statusCode: 200, type: typeof(UserAuthDto))]
    [ProducesResponseType(statusCode: 400, type: typeof(ProblemDetails))]
    [ProducesResponseType(statusCode: 404, type: typeof(ProblemDetails))]
    public async Task<ActionResult<UserAuthDto>> Update([FromRoute] Guid id, [FromBody] UpdateUserRequest req)
    {
        var user = await _context.Users.FirstOrDefaultAsync(u => u.Id == id);
        if (user == null) return NotFound(new { message = "Usuário não encontrado" });

        if (string.IsNullOrWhiteSpace(req.Name) ||
            string.IsNullOrWhiteSpace(req.Email) ||
            string.IsNullOrWhiteSpace(req.Cpf) ||
            string.IsNullOrWhiteSpace(req.Role))
        {
            return BadRequest(new { message = "Nome, e-mail, CPF e papel são obrigatórios" });
        }

        if (!Enum.TryParse<UserRole>(req.Role, ignoreCase: true, out var role))
        {
            return BadRequest(new { message = "Papel inválido. Use Admin, Comercial ou Engenheiro" });
        }

        var email = req.Email.Trim().ToLowerInvariant();
        try
        {
            var addr = new System.Net.Mail.MailAddress(email);
            if (addr.Address != email)
            {
                return BadRequest(new { message = "Formato de e-mail inválido" });
            }
        }
        catch
        {
            return BadRequest(new { message = "Formato de e-mail inválido" });
        }

        var cpf = req.Cpf.Trim().Replace(".", "").Replace("-", "");
        var emailExists = await _context.Users.AnyAsync(u => u.Id != id && u.Email == email);
        if (emailExists) return BadRequest(new { message = "E-mail já existe" });

        var cpfExists = await _context.Users.AnyAsync(u => u.Id != id && u.Cpf == cpf);
        if (cpfExists) return BadRequest(new { message = "CPF já existe" });

        if (user.Role == UserRole.Admin && role != UserRole.Admin
            && !await _context.Users.AnyAsync(u => u.Id != id && u.Role == UserRole.Admin))
        {
            return BadRequest(new { message = "O sistema precisa de pelo menos um Admin" });
        }

        try
        {
            user.UpdateProfile(req.Name, email);
            user.UpdateCpf(cpf);
            user.UpdateRole(role);
            await _context.SaveChangesAsync();

            return Ok(new UserAuthDto
            {
                Id = user.Id,
                Name = user.Name,
                Email = user.Email,
                Role = user.Role.ToString(),
                Cpf = user.Cpf
            });
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpDelete("{id}")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(statusCode: 204)]
    [ProducesResponseType(statusCode: 400, type: typeof(ProblemDetails))]
    [ProducesResponseType(statusCode: 404, type: typeof(ProblemDetails))]
    public async Task<IActionResult> Delete([FromRoute] Guid id)
    {
        var currentUserId = User?.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (Guid.TryParse(currentUserId, out var parsedCurrentUserId) && parsedCurrentUserId == id)
        {
            return BadRequest(new { message = "Não é possível excluir o usuário autenticado" });
        }

        var user = await _context.Users
            .Include(u => u.Proposals)
            .Include(u => u.RefreshTokens)
            .FirstOrDefaultAsync(u => u.Id == id);

        if (user == null) return NotFound(new { message = "Usuário não encontrado" });

        if (user.Proposals.Any())
        {
            return BadRequest(new { message = "Não é possível excluir usuário com propostas existentes" });
        }

        _context.RefreshTokens.RemoveRange(user.RefreshTokens);
        _context.Users.Remove(user);
        await _context.SaveChangesAsync();

        return NoContent();
    }
}
