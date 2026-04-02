using Microsoft.EntityFrameworkCore;
using ShareholderVoting.Api.Common;
using ShareholderVoting.Api.Contracts;
using ShareholderVoting.Api.Data;
using ShareholderVoting.Api.Domain;

namespace ShareholderVoting.Api.Services;

public sealed class SnapshotService(
    VotingDbContext dbContext,
    AuditService auditService)
{
    public async Task<ImportBatchResponse> ImportAsync(long meetingId, ImportShareholdersRequest request, RequestMetadata metadata, CancellationToken cancellationToken)
    {
        var meeting = await dbContext.Meetings.SingleOrDefaultAsync(x => x.Id == meetingId, cancellationToken)
            ?? throw new AppException("MEETING_NOT_FOUND", "Meeting not found.", StatusCodes.Status404NotFound);

        if (meeting.Status is not MeetingStatus.Draft and not MeetingStatus.SnapshotFrozen)
        {
            throw new AppException("MEETING_IMPORT_LOCKED", "Meeting is not in a state that allows import.");
        }

        var batch = new ImportBatch
        {
            MeetingId = meetingId,
            SourceType = "MANUAL_JSON",
            SourceFileName = request.SourceFileName,
            SourceChecksum = SecurityHelpers.Sha256(System.Text.Json.JsonSerializer.Serialize(request.Rows)),
            ImportedAtUtc = DateTime.UtcNow,
            ImportedBy = metadata.UserId,
            Status = ImportBatchStatus.Imported,
            TotalRows = request.Rows.Count,
            ValidRows = 0,
            InvalidRows = 0,
            CreatedByUserId = metadata.UserId
        };

        foreach (var row in request.Rows)
        {
            var isValid = !string.IsNullOrWhiteSpace(row.ShareholderCode)
                          && !string.IsNullOrWhiteSpace(row.ShareholderName)
                          && row.ShareQuantity >= 0
                          && row.VotingWeight >= 0;

            if (isValid)
            {
                batch.ValidRows++;
            }
            else
            {
                batch.InvalidRows++;
            }

            batch.Rows.Add(new ImportBatchRow
            {
                ShareholderCode = row.ShareholderCode.Trim(),
                ShareholderName = row.ShareholderName.Trim(),
                Email = row.Email,
                Phone = row.Phone,
                Address = row.Address,
                ShareQuantity = row.ShareQuantity,
                VotingWeight = row.VotingWeight == 0 ? row.ShareQuantity : row.VotingWeight,
                AttendanceEligible = row.AttendanceEligible,
                VotingEligible = row.VotingEligible,
                RepresentativeName = row.RepresentativeName,
                RepresentativeDocumentNo = row.RepresentativeDocumentNo,
                IsValid = isValid,
                ValidationErrors = isValid ? null : "Missing required shareholder fields.",
                CreatedByUserId = metadata.UserId
            });
        }

        dbContext.ImportBatches.Add(batch);
        await dbContext.SaveChangesAsync(cancellationToken);

        await auditService.WriteAsync(
            AuditAction.SnapshotImported,
            nameof(ImportBatch),
            batch.Id.ToString(),
            "SUCCESS",
            meetingId,
            metadata,
            new { batch.SourceFileName, batch.TotalRows, batch.ValidRows, batch.InvalidRows },
            cancellationToken);

        return new ImportBatchResponse(batch.Id, meetingId, batch.Status, batch.TotalRows, batch.ValidRows, batch.InvalidRows);
    }

    public async Task<FreezeSnapshotResponse> FreezeAsync(long meetingId, FreezeSnapshotRequest request, RequestMetadata metadata, CancellationToken cancellationToken)
    {
        var meeting = await dbContext.Meetings.SingleOrDefaultAsync(x => x.Id == meetingId, cancellationToken)
            ?? throw new AppException("MEETING_NOT_FOUND", "Meeting not found.", StatusCodes.Status404NotFound);

        if (meeting.SnapshotFrozenAtUtc.HasValue)
        {
            throw new AppException("SNAPSHOT_ALREADY_FROZEN", "Snapshot is already frozen for this meeting.", StatusCodes.Status409Conflict);
        }

        var batch = await dbContext.ImportBatches
            .Include(x => x.Rows)
            .SingleOrDefaultAsync(x => x.Id == request.ImportBatchId && x.MeetingId == meetingId, cancellationToken)
            ?? throw new AppException("IMPORT_BATCH_NOT_FOUND", "Import batch not found.", StatusCodes.Status404NotFound);

        var validRows = batch.Rows.Where(x => x.IsValid).ToList();

        var duplicateCodes = validRows
            .GroupBy(x => x.ShareholderCode, StringComparer.OrdinalIgnoreCase)
            .Where(x => x.Count() > 1)
            .Select(x => x.Key)
            .ToList();

        if (duplicateCodes.Count > 0)
        {
            throw new AppException("IMPORT_DUPLICATE_SHAREHOLDER_CODE", $"Duplicate shareholder codes found: {string.Join(", ", duplicateCodes)}.");
        }

        if (validRows.Count == 0)
        {
            throw new AppException("IMPORT_BATCH_EMPTY", "Import batch does not contain valid rows.");
        }

        var frozenAt = DateTime.UtcNow;
        foreach (var row in validRows)
        {
            dbContext.ShareholderSnapshots.Add(new ShareholderSnapshot
            {
                MeetingId = meetingId,
                ImportBatchId = batch.Id,
                SnapshotCode = $"{meeting.Code}-{row.ShareholderCode}",
                ShareholderCode = row.ShareholderCode,
                ShareholderName = row.ShareholderName,
                Email = row.Email,
                PhoneMasked = row.Phone,
                Address = row.Address,
                ShareQuantity = row.ShareQuantity,
                VotingWeight = row.VotingWeight,
                AttendanceEligible = row.AttendanceEligible,
                VotingEligible = row.VotingEligible,
                RepresentativeName = row.RepresentativeName,
                RepresentativeDocumentNo = row.RepresentativeDocumentNo,
                FrozenAtUtc = frozenAt,
                CreatedByUserId = metadata.UserId
            });
        }

        meeting.SnapshotFrozenAtUtc = frozenAt;
        meeting.SnapshotImportBatchId = batch.Id;
        meeting.Status = MeetingStatus.SnapshotFrozen;
        meeting.TotalEligibleShareholders = validRows.Count(x => x.AttendanceEligible);
        meeting.TotalEligibleShares = validRows.Where(x => x.AttendanceEligible).Sum(x => x.VotingWeight);
        meeting.UpdatedAtUtc = frozenAt;
        meeting.UpdatedByUserId = metadata.UserId;

        batch.Status = ImportBatchStatus.Frozen;
        batch.UpdatedAtUtc = frozenAt;
        batch.UpdatedByUserId = metadata.UserId;

        await dbContext.SaveChangesAsync(cancellationToken);

        await auditService.WriteAsync(
            AuditAction.SnapshotFrozen,
            nameof(Meeting),
            meeting.Id.ToString(),
            "SUCCESS",
            meetingId,
            metadata,
            new
            {
                ImportBatchId = batch.Id,
                meeting.TotalEligibleShareholders,
                meeting.TotalEligibleShares
            },
            cancellationToken);

        return new FreezeSnapshotResponse(
            meeting.Id,
            batch.Id,
            frozenAt,
            meeting.TotalEligibleShareholders,
            meeting.TotalEligibleShares);
    }
}
