using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ShareholderVoting.Api.Common;
using ShareholderVoting.Api.Contracts;
using ShareholderVoting.Api.Domain;
using ShareholderVoting.Api.Services;

namespace ShareholderVoting.Api.Controllers;

[ApiController]
[Route("api")]
[Tags("Tickets")]
public sealed class TicketsController(TicketService ticketService, NotificationService notificationService) : ControllerBase
{
    /// <summary>
    /// Resolves a portal/check-in token and returns meeting, shareholder, ticket, and proxy visibility data.
    /// </summary>
    [HttpGet("ci")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(PortalAccessResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiErrorEnvelope), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiErrorEnvelope), StatusCodes.Status410Gone)]
    public async Task<ActionResult<PortalAccessResponse>> ResolvePortal([FromQuery(Name = "t")] string token, CancellationToken cancellationToken)
    {
        return Ok(await ticketService.ResolvePortalAsync(token, HttpContext.BuildRequestMetadata(), cancellationToken));
    }

    /// <summary>
    /// Returns the rendered invite email payload for a specific ticket.
    /// </summary>
    [HttpGet("tickets/{ticketId:long}/email-preview")]
    [Authorize(Roles = $"{nameof(UserRole.SuperAdmin)},{nameof(UserRole.MeetingAdmin)}")]
    [ProducesResponseType(typeof(NotificationEmailPreviewResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiErrorEnvelope), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<NotificationEmailPreviewResponse>> PreviewEmail(long ticketId, CancellationToken cancellationToken)
    {
        return Ok(await notificationService.PreviewEmailAsync(ticketId, cancellationToken));
    }

    /// <summary>
    /// Sends a one-off test email for a specific ticket.
    /// </summary>
    [HttpPost("tickets/{ticketId:long}/test-email")]
    [Authorize(Roles = $"{nameof(UserRole.SuperAdmin)},{nameof(UserRole.MeetingAdmin)}")]
    [ProducesResponseType(typeof(NotificationDispatchResult), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiErrorEnvelope), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiErrorEnvelope), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<NotificationDispatchResult>> SendTestEmail(long ticketId, [FromBody] SendTestEmailRequest request, CancellationToken cancellationToken)
    {
        return Ok(await notificationService.SendTestEmailAsync(ticketId, request, HttpContext.BuildRequestMetadata(), cancellationToken));
    }

    /// <summary>
    /// Revokes a ticket so the token can no longer be used for check-in or portal access.
    /// </summary>
    [HttpPost("tickets/{ticketId:long}/revoke")]
    [Authorize(Roles = $"{nameof(UserRole.SuperAdmin)},{nameof(UserRole.MeetingAdmin)}")]
    public async Task<IActionResult> Revoke(long ticketId, [FromBody] RevokeTicketRequest request, CancellationToken cancellationToken)
    {
        await ticketService.RevokeAsync(ticketId, request, HttpContext.BuildRequestMetadata(), cancellationToken);
        return NoContent();
    }

    /// <summary>
    /// Sends a one-off notification for a specific ticket.
    /// </summary>
    [HttpPost("tickets/send")]
    [Authorize(Roles = $"{nameof(UserRole.SuperAdmin)},{nameof(UserRole.MeetingAdmin)}")]
    public async Task<ActionResult<NotificationDispatchResult>> SendSingle([FromBody] SendSingleNotificationRequest request, CancellationToken cancellationToken)
    {
        return Ok(await notificationService.SendSingleAsync(request, HttpContext.BuildRequestMetadata(), cancellationToken));
    }
}
