using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ShareholderVoting.Api.Common;
using ShareholderVoting.Api.Contracts;
using ShareholderVoting.Api.Domain;
using ShareholderVoting.Api.Services;

namespace ShareholderVoting.Api.Controllers;

[ApiController]
[Route("api/meetings")]
[Authorize]
[Tags("Meetings")]
public sealed class MeetingsController(
    MeetingService meetingService,
    TicketService ticketService,
    ResolutionService resolutionService,
    NotificationService notificationService) : ControllerBase
{
    /// <summary>
    /// Creates a new AGM meeting shell before shareholder snapshot freeze.
    /// </summary>
    [HttpPost]
    [Authorize(Roles = $"{nameof(UserRole.SuperAdmin)},{nameof(UserRole.MeetingAdmin)}")]
    [Consumes("application/json")]
    [ProducesResponseType(typeof(MeetingResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiErrorEnvelope), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<MeetingResponse>> Create([FromBody] CreateMeetingRequest request, CancellationToken cancellationToken)
    {
        return Ok(await meetingService.CreateAsync(request, HttpContext.BuildRequestMetadata(), cancellationToken));
    }

    /// <summary>
    /// Retrieves a meeting and its current workflow state.
    /// </summary>
    [HttpGet("{meetingId:long}")]
    [ProducesResponseType(typeof(MeetingResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiErrorEnvelope), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<MeetingResponse>> Get(long meetingId, CancellationToken cancellationToken)
    {
        return Ok(await meetingService.GetAsync(meetingId, cancellationToken));
    }

    /// <summary>
    /// Moves a meeting through the allowed state machine.
    /// </summary>
    [HttpPut("{meetingId:long}/status")]
    [Authorize(Roles = $"{nameof(UserRole.SuperAdmin)},{nameof(UserRole.MeetingAdmin)}")]
    [Consumes("application/json")]
    [ProducesResponseType(typeof(MeetingResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiErrorEnvelope), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<MeetingResponse>> UpdateStatus(long meetingId, [FromBody] UpdateMeetingStatusRequest request, CancellationToken cancellationToken)
    {
        return Ok(await meetingService.UpdateStatusAsync(meetingId, request, HttpContext.BuildRequestMetadata(), cancellationToken));
    }

    /// <summary>
    /// Generates one ticket/token per frozen shareholder snapshot.
    /// </summary>
    [HttpPost("{meetingId:long}/tickets/generate")]
    [Authorize(Roles = $"{nameof(UserRole.SuperAdmin)},{nameof(UserRole.MeetingAdmin)}")]
    [Consumes("application/json")]
    [ProducesResponseType(typeof(GenerateTicketsResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiErrorEnvelope), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<GenerateTicketsResponse>> GenerateTickets(long meetingId, [FromBody] GenerateTicketsRequest request, CancellationToken cancellationToken)
    {
        return Ok(await ticketService.GenerateAsync(meetingId, request, HttpContext.BuildRequestMetadata(), cancellationToken));
    }

    /// <summary>
    /// Lists all resolutions defined for a meeting.
    /// </summary>
    [HttpGet("{meetingId:long}/resolutions")]
    [ProducesResponseType(typeof(IReadOnlyCollection<ResolutionResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyCollection<ResolutionResponse>>> ListResolutions(long meetingId, CancellationToken cancellationToken)
    {
        return Ok(await resolutionService.ListByMeetingAsync(meetingId, cancellationToken));
    }

    /// <summary>
    /// Creates a voting resolution with single-choice or multi-choice options.
    /// </summary>
    [HttpPost("{meetingId:long}/resolutions")]
    [Authorize(Roles = $"{nameof(UserRole.SuperAdmin)},{nameof(UserRole.MeetingAdmin)},{nameof(UserRole.VoteOperator)}")]
    [Consumes("application/json")]
    [ProducesResponseType(typeof(ResolutionResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiErrorEnvelope), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ResolutionResponse>> CreateResolution(long meetingId, [FromBody] CreateResolutionRequest request, CancellationToken cancellationToken)
    {
        return Ok(await resolutionService.CreateAsync(meetingId, request, HttpContext.BuildRequestMetadata(), cancellationToken));
    }

    /// <summary>
    /// Sends meeting invite notifications in bulk for the generated ticket set.
    /// </summary>
    [HttpPost("{meetingId:long}/notifications/send")]
    [Authorize(Roles = $"{nameof(UserRole.SuperAdmin)},{nameof(UserRole.MeetingAdmin)}")]
    [Consumes("application/json")]
    [ProducesResponseType(typeof(SendMeetingNotificationsResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<SendMeetingNotificationsResponse>> SendNotifications(long meetingId, [FromBody] SendMeetingNotificationsRequest request, CancellationToken cancellationToken)
    {
        return Ok(await notificationService.SendMeetingInvitesAsync(meetingId, request, HttpContext.BuildRequestMetadata(), cancellationToken));
    }
}
