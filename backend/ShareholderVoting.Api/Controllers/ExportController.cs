using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ShareholderVoting.Api.Services;

namespace ShareholderVoting.Api.Controllers;

[ApiController]
[Route("api/export")]
[Authorize]
[Tags("Export")]
public sealed class ExportController(ExportService exportService) : ControllerBase
{
    [HttpGet("{meetingId:long}/attendance")]
    public async Task<IActionResult> Attendance(long meetingId, CancellationToken cancellationToken)
    {
        var bytes = await exportService.ExportAttendanceCsvAsync(meetingId, cancellationToken);
        return File(bytes, "text/csv", $"attendance-{meetingId}.csv");
    }

    [HttpGet("{meetingId:long}/audit")]
    public async Task<IActionResult> Audit(long meetingId, CancellationToken cancellationToken)
    {
        var bytes = await exportService.ExportAuditCsvAsync(meetingId, cancellationToken);
        return File(bytes, "text/csv", $"audit-{meetingId}.csv");
    }

    [HttpGet("resolutions/{resolutionId:long}/results")]
    public async Task<IActionResult> ResolutionResults(long resolutionId, CancellationToken cancellationToken)
    {
        var bytes = await exportService.ExportResolutionResultCsvAsync(resolutionId, cancellationToken);
        return File(bytes, "text/csv", $"resolution-{resolutionId}-results.csv");
    }
}
