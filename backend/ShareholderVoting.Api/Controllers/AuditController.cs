using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ShareholderVoting.Api.Contracts;
using ShareholderVoting.Api.Services;

namespace ShareholderVoting.Api.Controllers;

[ApiController]
[Route("api/audit")]
[Authorize]
[Tags("Audit")]
public sealed class AuditController(AuditQueryService auditQueryService) : ControllerBase
{
    [HttpGet("{meetingId:long}")]
    public async Task<ActionResult<IReadOnlyCollection<AuditLogResponse>>> Get(long meetingId, [FromQuery] int? take, CancellationToken cancellationToken)
    {
        return Ok(await auditQueryService.ListByMeetingAsync(meetingId, take ?? 100, cancellationToken));
    }
}
