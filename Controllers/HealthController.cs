using Microsoft.AspNetCore.Authorization;
namespace Controllers;

using Microsoft.AspNetCore.Mvc;
using MediatR;
using Commands;
using Queries;

/// <summary>
/// Controller responsável pela verificação de saúde da aplicação e banco de dados
/// </summary>
[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
public class HealthController : ControllerBase
{
    private readonly IMediator _mediator;

    /// <summary>
    /// Inicializa uma nova instância do HealthController
    /// </summary>
    public HealthController(IMediator mediator)
    {
        _mediator = mediator;
    }

    /// <summary>
    /// Verifica a saúde geral da aplicação e da conexão com o banco de dados
    /// </summary>
    /// <returns>Status de saúde da aplicação</returns>
    [HttpGet("check")]
    [AllowAnonymous]
    [ProducesResponseType(statusCode: 200, type: typeof(HealthCheckResponse))]
    public async Task<ActionResult<HealthCheckResponse>> Check()
    {
        var response = await _mediator.Send(new HealthCheckCommand());
        return Ok(response);
    }

    /// <summary>
    /// Obtém o status atual do sistema
    /// </summary>
    /// <returns>Informações de status do sistema</returns>
    [HttpGet("status")]
    [AllowAnonymous]
    [ProducesResponseType(statusCode: 200, type: typeof(StatusResponse))]
    public async Task<ActionResult<StatusResponse>> GetStatus()
    {
        var response = await _mediator.Send(new GetStatusQuery());
        return Ok(response);
    }
}
