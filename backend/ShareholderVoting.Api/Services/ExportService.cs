using System.Text;
using Microsoft.EntityFrameworkCore;
using ShareholderVoting.Api.Common;
using ShareholderVoting.Api.Data;

namespace ShareholderVoting.Api.Services;

public sealed class ExportService(VotingDbContext dbContext)
{
    public async Task<byte[]> ExportAttendanceCsvAsync(long meetingId, CancellationToken cancellationToken)
    {
        var meeting = await dbContext.Meetings.AsNoTracking().SingleOrDefaultAsync(x => x.Id == meetingId, cancellationToken)
            ?? throw new AppException("MEETING_NOT_FOUND", "Meeting not found.", StatusCodes.Status404NotFound);

        var rows = await dbContext.ShareholderSnapshots
            .AsNoTracking()
            .Where(x => x.MeetingId == meetingId)
            .GroupJoin(
                dbContext.CheckIns.AsNoTracking().Where(x => x.MeetingId == meetingId),
                snapshot => snapshot.Id,
                checkin => checkin.SnapshotId,
                (snapshot, checkins) => new
                {
                    snapshot.ShareholderCode,
                    snapshot.ShareholderName,
                    snapshot.ShareQuantity,
                    snapshot.VotingWeight,
                    snapshot.AttendanceEligible,
                    CheckinAtUtc = checkins.Select(x => x.CheckinTimeUtc).FirstOrDefault()
                })
            .OrderBy(x => x.ShareholderCode)
            .ToListAsync(cancellationToken);

        var sb = new StringBuilder();
        sb.AppendLine("MeetingCode,ShareholderCode,ShareholderName,ShareQuantity,VotingWeight,AttendanceEligible,CheckedIn,CheckinAtUtc");

        foreach (var row in rows)
        {
            sb.AppendLine(string.Join(",",
                Csv(meeting.Code),
                Csv(row.ShareholderCode),
                Csv(row.ShareholderName),
                row.ShareQuantity.ToString(System.Globalization.CultureInfo.InvariantCulture),
                row.VotingWeight.ToString(System.Globalization.CultureInfo.InvariantCulture),
                row.AttendanceEligible ? "true" : "false",
                row.CheckinAtUtc == default ? "false" : "true",
                row.CheckinAtUtc == default ? string.Empty : row.CheckinAtUtc.ToString("O")));
        }

        return Encoding.UTF8.GetBytes(sb.ToString());
    }

    public async Task<byte[]> ExportAuditCsvAsync(long meetingId, CancellationToken cancellationToken)
    {
        var rows = await dbContext.AuditLogs
            .AsNoTracking()
            .Where(x => x.MeetingId == meetingId)
            .OrderByDescending(x => x.CreatedAtUtc)
            .ToListAsync(cancellationToken);

        var sb = new StringBuilder();
        sb.AppendLine("Id,MeetingId,UserId,EntityType,EntityId,Action,Result,CorrelationId,CreatedAtUtc,DetailsJson");

        foreach (var row in rows)
        {
            sb.AppendLine(string.Join(",",
                row.Id,
                row.MeetingId,
                row.UserId,
                Csv(row.EntityType),
                Csv(row.EntityId),
                Csv(row.Action.ToString()),
                Csv(row.Result),
                Csv(row.CorrelationId),
                row.CreatedAtUtc.ToString("O"),
                Csv(row.DetailsJson)));
        }

        return Encoding.UTF8.GetBytes(sb.ToString());
    }

    public async Task<byte[]> ExportResolutionResultCsvAsync(long resolutionId, CancellationToken cancellationToken)
    {
        var resolution = await dbContext.Resolutions
            .AsNoTracking()
            .Include(x => x.Options.OrderBy(o => o.DisplayOrder))
            .SingleOrDefaultAsync(x => x.Id == resolutionId, cancellationToken)
            ?? throw new AppException("RESOLUTION_NOT_FOUND", "Resolution not found.", StatusCodes.Status404NotFound);

        var aggregates = await dbContext.VoteAggregates
            .AsNoTracking()
            .Where(x => x.ResolutionId == resolutionId)
            .ToListAsync(cancellationToken);

        var sb = new StringBuilder();
        sb.AppendLine("ResolutionCode,ResolutionTitle,OptionCode,OptionLabel,VoteCount,AggregatedWeight,CountsAsAbstain,CountsAsAgainst,Status");

        foreach (var option in resolution.Options.OrderBy(x => x.DisplayOrder))
        {
            var aggregate = aggregates.SingleOrDefault(x => x.ResolutionOptionId == option.Id);
            sb.AppendLine(string.Join(",",
                Csv(resolution.Code),
                Csv(resolution.Title),
                Csv(option.Code),
                Csv(option.Label),
                aggregate?.VoteCount ?? 0,
                (aggregate?.AggregatedWeight ?? 0m).ToString(System.Globalization.CultureInfo.InvariantCulture),
                option.CountsAsAbstain ? "true" : "false",
                option.CountsAsAgainst ? "true" : "false",
                Csv(resolution.Status.ToString())));
        }

        return Encoding.UTF8.GetBytes(sb.ToString());
    }

    private static string Csv(string? value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return string.Empty;
        }

        return $"\"{value.Replace("\"", "\"\"")}\"";
    }
}
