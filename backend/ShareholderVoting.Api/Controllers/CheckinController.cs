using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ShareholderVoting.Api.Common;
using ShareholderVoting.Api.Contracts;
using ShareholderVoting.Api.Domain;
using ShareholderVoting.Api.Services;

namespace ShareholderVoting.Api.Controllers;

[ApiController]
[Route("api/checkin")]
[Tags("Checkin")]
public sealed class CheckinController(CheckinService checkinService) : ControllerBase
{
    /// <summary>
    /// Processes a BTC scanner check-in request using a ticket token and returns the quorum delta.
    /// </summary>
    [HttpPost]
    [Authorize(Roles = $"{nameof(UserRole.SuperAdmin)},{nameof(UserRole.MeetingAdmin)},{nameof(UserRole.CheckinOperator)}")]
    [Consumes("application/json")]
    [ProducesResponseType(typeof(CheckinResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiErrorEnvelope), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiErrorEnvelope), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ApiErrorEnvelope), StatusCodes.Status410Gone)]
    public async Task<ActionResult<CheckinResponse>> Checkin([FromBody] CheckinRequest request, CancellationToken cancellationToken)
    {
        return Ok(await checkinService.CheckinAsync(request, HttpContext.BuildRequestMetadata(), cancellationToken));
    }
}
