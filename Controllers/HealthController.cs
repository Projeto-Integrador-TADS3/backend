namespace Controllers;

using Microsoft.AspNetCore.Mvc;
using MediatR;
using Commands;
using Queries;

[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
public class HealthController : ControllerBase
{
    private readonly IMediator _mediator;

    public HealthController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [HttpGet("check")]
    [ProducesResponseType(statusCode: 200, type: typeof(HealthCheckResponse))]
    public async Task<ActionResult<HealthCheckResponse>> Check()
    {
        var response = await _mediator.Send(new HealthCheckCommand());
        return Ok(response);
    }

    [HttpGet("status")]
    [ProducesResponseType(statusCode: 200, type: typeof(StatusResponse))]
    public async Task<ActionResult<StatusResponse>> GetStatus()
    {
        var response = await _mediator.Send(new GetStatusQuery());
        return Ok(response);
    }
}
