using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ShareholderVoting.Api.Common;
using ShareholderVoting.Api.Contracts;
using ShareholderVoting.Api.Domain;
using ShareholderVoting.Api.Services;

namespace ShareholderVoting.Api.Controllers;

[ApiController]
[Route("api")]
[Tags("Voting")]
public sealed class VotingController(ResolutionService resolutionService, VoteService voteService) : ControllerBase
{
    /// <summary>
    /// Opens, closes, reopens, or finalizes a resolution according to the workflow rules.
    /// </summary>
    [HttpPut("resolutions/{resolutionId:long}/status")]
    [Authorize(Roles = $"{nameof(UserRole.SuperAdmin)},{nameof(UserRole.MeetingAdmin)},{nameof(UserRole.VoteOperator)}")]
    [Consumes("application/json")]
    [ProducesResponseType(typeof(ResolutionResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiErrorEnvelope), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ResolutionResponse>> UpdateResolutionStatus(long resolutionId, [FromBody] UpdateResolutionStatusRequest request, CancellationToken cancellationToken)
    {
        return Ok(await resolutionService.UpdateStatusAsync(resolutionId, request, HttpContext.BuildRequestMetadata(), cancellationToken));
    }

    /// <summary>
    /// Returns the latest aggregate result for a resolution.
    /// </summary>
    [HttpGet("resolutions/{resolutionId:long}/results")]
    [Authorize]
    [ProducesResponseType(typeof(ResolutionResultResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiErrorEnvelope), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ResolutionResultResponse>> GetResolutionResult(long resolutionId, CancellationToken cancellationToken)
    {
        return Ok(await resolutionService.GetResultAsync(resolutionId, cancellationToken));
    }

    /// <summary>
    /// Casts a shareholder vote using the ticket token and server-side voting weight.
    /// </summary>
    [HttpPost("voting/vote")]
    [AllowAnonymous]
    [Consumes("application/json")]
    [ProducesResponseType(typeof(VoteReceiptResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiErrorEnvelope), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<VoteReceiptResponse>> Vote([FromBody] CastVoteRequest request, CancellationToken cancellationToken)
    {
        return Ok(await voteService.CastAsync(request, HttpContext.BuildRequestMetadata(), cancellationToken));
    }
}
