namespace Controllers;

using DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Services;

[ApiController]
[Route("api/dashboard")]
[Produces("application/json")]
[Authorize]
public class RoleDashboardsController : ControllerBase
{
    private readonly RoleDashboardService _dashboards;

    public RoleDashboardsController(RoleDashboardService dashboards)
    {
        _dashboards = dashboards;
    }

    [HttpGet("commercial")]
    [Authorize(Roles = "Comercial,Admin")]
    [ProducesResponseType(statusCode: 200, type: typeof(CommercialDashboardDto))]
    [ProducesResponseType(statusCode: 400, type: typeof(ApiErrorDto))]
    public async Task<ActionResult<CommercialDashboardDto>> Commercial([FromQuery] ProposalFilterQuery filter)
    {
        if (filter.Validate() is { } error) return BadRequest(new { message = error });
        return Ok(await _dashboards.BuildCommercialAsync(filter, includeByUser: User.IsInRole("Admin")));
    }

    [HttpGet("engineering")]
    [Authorize(Roles = "Engenheiro,Admin")]
    [ProducesResponseType(statusCode: 200, type: typeof(EngineeringDashboardDto))]
    [ProducesResponseType(statusCode: 400, type: typeof(ApiErrorDto))]
    public async Task<ActionResult<EngineeringDashboardDto>> Engineering([FromQuery] ProposalFilterQuery filter)
    {
        if (filter.Validate() is { } error) return BadRequest(new { message = error });
        return Ok(await _dashboards.BuildEngineeringAsync(filter));
    }
}
