using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ShareholderVoting.Api.Contracts;
using ShareholderVoting.Api.Services;

namespace ShareholderVoting.Api.Controllers;

[ApiController]
[Route("api/dashboard")]
[Authorize]
[Tags("Dashboard")]
public sealed class DashboardController(DashboardService dashboardService) : ControllerBase
{
    [HttpGet("{meetingId:long}")]
    public async Task<ActionResult<DashboardResponse>> Get(long meetingId, CancellationToken cancellationToken)
    {
        return Ok(await dashboardService.GetAsync(meetingId, cancellationToken));
    }
}
