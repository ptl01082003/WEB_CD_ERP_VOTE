using Microsoft.EntityFrameworkCore;
using ShareholderVoting.Api.Common;
using ShareholderVoting.Api.Contracts;
using ShareholderVoting.Api.Data;
using ShareholderVoting.Api.Domain;

namespace ShareholderVoting.Api.Services;

public sealed class MeetingService(
    VotingDbContext dbContext,
    AuditService auditService)
{
    public async Task<MeetingResponse> CreateAsync(CreateMeetingRequest request, RequestMetadata metadata, CancellationToken cancellationToken)
    {
        var exists = await dbContext.Meetings.AnyAsync(x => x.Code == request.Code, cancellationToken);
        if (exists)
        {
            throw new AppException("MEETING_CODE_EXISTS", $"Meeting code '{request.Code}' already exists.");
        }

        var meeting = new Meeting
        {
            Code = request.Code,
            Name = request.Name,
            Description = request.Description,
            ScheduledAtUtc = request.ScheduledAtUtc,
            Timezone = request.Timezone,
            CheckinOpenAtUtc = request.CheckinOpenAtUtc,
            CheckinCloseAtUtc = request.CheckinCloseAtUtc,
            Status = MeetingStatus.Draft,
            CreatedAtUtc = DateTime.UtcNow,
            CreatedByUserId = metadata.UserId
        };

        dbContext.Meetings.Add(meeting);
        await dbContext.SaveChangesAsync(cancellationToken);

        await auditService.WriteAsync(
            AuditAction.MeetingCreated,
            nameof(Meeting),
            meeting.Id.ToString(),
            "SUCCESS",
            meeting.Id,
            metadata,
            new { meeting.Code, meeting.Name },
            cancellationToken);

        return ToResponse(meeting);
    }

    public async Task<MeetingResponse> GetAsync(long meetingId, CancellationToken cancellationToken)
    {
        var meeting = await dbContext.Meetings.AsNoTracking().SingleOrDefaultAsync(x => x.Id == meetingId, cancellationToken)
            ?? throw new AppException("MEETING_NOT_FOUND", "Meeting not found.", StatusCodes.Status404NotFound);

        return ToResponse(meeting);
    }

    public async Task<MeetingResponse> UpdateStatusAsync(long meetingId, UpdateMeetingStatusRequest request, RequestMetadata metadata, CancellationToken cancellationToken)
    {
        var meeting = await dbContext.Meetings.SingleOrDefaultAsync(x => x.Id == meetingId, cancellationToken)
            ?? throw new AppException("MEETING_NOT_FOUND", "Meeting not found.", StatusCodes.Status404NotFound);

        if (!IsTransitionAllowed(meeting.Status, request.Status))
        {
            throw new AppException("MEETING_INVALID_STATE_TRANSITION", $"Cannot move meeting from {meeting.Status} to {request.Status}.", StatusCodes.Status409Conflict);
        }

        var oldStatus = meeting.Status;
        meeting.Status = request.Status;
        meeting.UpdatedAtUtc = DateTime.UtcNow;
        meeting.UpdatedByUserId = metadata.UserId;

        if (request.Status == MeetingStatus.CheckinOpen && meeting.CheckinOpenAtUtc is null)
        {
            meeting.CheckinOpenAtUtc = DateTime.UtcNow;
        }

        if (request.Status == MeetingStatus.CheckinClosed && meeting.CheckinCloseAtUtc is null)
        {
            meeting.CheckinCloseAtUtc = DateTime.UtcNow;
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        await auditService.WriteAsync(
            AuditAction.MeetingStatusChanged,
            nameof(Meeting),
            meeting.Id.ToString(),
            "SUCCESS",
            meeting.Id,
            metadata,
            new { From = oldStatus.ToString(), To = request.Status.ToString() },
            cancellationToken);

        return ToResponse(meeting);
    }

    public static bool IsTransitionAllowed(MeetingStatus current, MeetingStatus next)
    {
        if (current == next) return true;
        return current switch
        {
            MeetingStatus.Draft => next == MeetingStatus.SnapshotFrozen || next == MeetingStatus.Cancelled,
            MeetingStatus.SnapshotFrozen => next == MeetingStatus.CheckinOpen || next == MeetingStatus.Cancelled,
            MeetingStatus.CheckinOpen => next == MeetingStatus.CheckinClosed || next == MeetingStatus.VotingInProgress || next == MeetingStatus.Cancelled,
            MeetingStatus.CheckinClosed => next == MeetingStatus.VotingInProgress || next == MeetingStatus.Cancelled,
            MeetingStatus.VotingInProgress => next == MeetingStatus.Completed || next == MeetingStatus.Cancelled,
            _ => false
        };
    }

    private static MeetingResponse ToResponse(Meeting meeting)
    {
        return new MeetingResponse(
            meeting.Id,
            meeting.Code,
            meeting.Name,
            meeting.Description,
            meeting.ScheduledAtUtc,
            meeting.Timezone,
            meeting.Status,
            meeting.CheckinOpenAtUtc,
            meeting.CheckinCloseAtUtc,
            meeting.SnapshotFrozenAtUtc,
            meeting.TotalEligibleShares,
            meeting.TotalEligibleShareholders);
    }
}
