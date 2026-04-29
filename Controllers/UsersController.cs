namespace Controllers;

using Microsoft.AspNetCore.Mvc;
using Services;
using DTOs;

[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
public class UsersController : ControllerBase
{
    private readonly AuthService _authService;

    public UsersController(AuthService authService)
    {
        _authService = authService;
    }

    [HttpGet("{id}")]
    [ProducesResponseType(statusCode: 200, type: typeof(UserAuthDto))]
    [ProducesResponseType(statusCode: 404, type: typeof(ProblemDetails))]
    public async Task<ActionResult<UserAuthDto>> GetById([FromRoute] Guid id)
    {
        var user = await _authService.GetUserByIdAsync(id);
        if (user == null) return NotFound(new { message = "User not found" });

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
}
