using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ShareholderVoting.Api.Common;
using ShareholderVoting.Api.Contracts;
using ShareholderVoting.Api.Domain;
using ShareholderVoting.Api.Services;

namespace ShareholderVoting.Api.Controllers;

[ApiController]
[Route("api")]
[Authorize]
[Tags("Shareholders")]
public sealed class ShareholdersController(
    SnapshotService snapshotService,
    ProxyAuthorizationService proxyAuthorizationService) : ControllerBase
{
    /// <summary>
    /// Imports the shareholder/VSD freeze source rows into an import batch.
    /// </summary>
    [HttpPost("meetings/{meetingId:long}/shareholders/import")]
    [Authorize(Roles = $"{nameof(UserRole.SuperAdmin)},{nameof(UserRole.MeetingAdmin)}")]
    [ProducesResponseType(typeof(ImportBatchResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiErrorEnvelope), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ImportBatchResponse>> ImportShareholders(long meetingId, [FromBody] ImportShareholdersRequest request, CancellationToken cancellationToken)
    {
        return Ok(await snapshotService.ImportAsync(meetingId, request, HttpContext.BuildRequestMetadata(), cancellationToken));
    }

    /// <summary>
    /// Freezes a previously imported batch into immutable meeting shareholder snapshots.
    /// </summary>
    [HttpPost("meetings/{meetingId:long}/shareholders/freeze")]
    [Authorize(Roles = $"{nameof(UserRole.SuperAdmin)},{nameof(UserRole.MeetingAdmin)}")]
    [ProducesResponseType(typeof(FreezeSnapshotResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiErrorEnvelope), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<FreezeSnapshotResponse>> FreezeSnapshot(long meetingId, [FromBody] FreezeSnapshotRequest request, CancellationToken cancellationToken)
    {
        return Ok(await snapshotService.FreezeAsync(meetingId, request, HttpContext.BuildRequestMetadata(), cancellationToken));
    }

    /// <summary>
    /// Lists shareholder snapshots together with active proxy visibility.
    /// </summary>
    [HttpGet("meetings/{meetingId:long}/shareholders")]
    [ProducesResponseType(typeof(IReadOnlyCollection<ShareholderProxySummaryDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyCollection<ShareholderProxySummaryDto>>> ListShareholders(long meetingId, CancellationToken cancellationToken)
    {
        return Ok(await proxyAuthorizationService.ListShareholdersAsync(meetingId, cancellationToken));
    }

    /// <summary>
    /// Lists proxy authorizations configured for the meeting.
    /// </summary>
    [HttpGet("meetings/{meetingId:long}/proxies")]
    [ProducesResponseType(typeof(IReadOnlyCollection<ProxyAuthorizationResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyCollection<ProxyAuthorizationResponse>>> ListProxies(long meetingId, CancellationToken cancellationToken)
    {
        return Ok(await proxyAuthorizationService.ListByMeetingAsync(meetingId, cancellationToken));
    }

    /// <summary>
    /// Creates a proxy authorization for a shareholder snapshot in the meeting.
    /// </summary>
    [HttpPost("meetings/{meetingId:long}/proxies")]
    [Authorize(Roles = $"{nameof(UserRole.SuperAdmin)},{nameof(UserRole.MeetingAdmin)}")]
    [ProducesResponseType(typeof(ProxyAuthorizationResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiErrorEnvelope), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ProxyAuthorizationResponse>> CreateProxy(long meetingId, [FromBody] CreateProxyAuthorizationRequest request, CancellationToken cancellationToken)
    {
        return Ok(await proxyAuthorizationService.CreateAsync(meetingId, request, HttpContext.BuildRequestMetadata(), cancellationToken));
    }

    /// <summary>
    /// Revokes an active proxy authorization.
    /// </summary>
    [HttpPost("proxies/{proxyAuthorizationId:long}/revoke")]
    [Authorize(Roles = $"{nameof(UserRole.SuperAdmin)},{nameof(UserRole.MeetingAdmin)}")]
    [ProducesResponseType(typeof(ProxyAuthorizationResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiErrorEnvelope), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ProxyAuthorizationResponse>> RevokeProxy(long proxyAuthorizationId, [FromBody] RevokeProxyAuthorizationRequest request, CancellationToken cancellationToken)
    {
        return Ok(await proxyAuthorizationService.RevokeAsync(proxyAuthorizationId, request, HttpContext.BuildRequestMetadata(), cancellationToken));
    }
}
