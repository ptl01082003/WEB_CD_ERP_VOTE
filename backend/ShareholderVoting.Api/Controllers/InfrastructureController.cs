using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ShareholderVoting.Api.Contracts;
using ShareholderVoting.Api.Services;

namespace ShareholderVoting.Api.Controllers;

[ApiController]
[Route("api/infrastructure")]
[Authorize]
[Tags("Dashboard")]
public sealed class InfrastructureController(InfrastructureService infrastructureService) : ControllerBase
{
    [HttpGet("realtime-strategy")]
    [ProducesResponseType(typeof(RealtimeStrategyResponse), StatusCodes.Status200OK)]
    public ActionResult<RealtimeStrategyResponse> GetRealtimeStrategy()
    {
        return Ok(infrastructureService.GetRealtimeStrategy());
    }
}
