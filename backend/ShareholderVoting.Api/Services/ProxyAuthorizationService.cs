using Microsoft.EntityFrameworkCore;
using ShareholderVoting.Api.Common;
using ShareholderVoting.Api.Contracts;
using ShareholderVoting.Api.Data;
using ShareholderVoting.Api.Domain;

namespace ShareholderVoting.Api.Services;

public sealed class ProxyAuthorizationService(
    VotingDbContext dbContext,
    AuditService auditService)
{
    public async Task<ProxyUsageDto?> GetActiveUsageAsync(long meetingId, long snapshotId, CancellationToken cancellationToken)
    {
        var utcNow = DateTime.UtcNow;
        var proxy = await dbContext.ProxyAuthorizations
            .AsNoTracking()
            .Where(x => x.MeetingId == meetingId
                        && x.GrantorSnapshotId == snapshotId
                        && x.Status == ProxyAuthorizationStatus.Active
                        && x.EffectiveFromUtc <= utcNow
                        && (!x.EffectiveToUtc.HasValue || x.EffectiveToUtc >= utcNow))
            .OrderByDescending(x => x.ApprovedAtUtc)
            .FirstOrDefaultAsync(cancellationToken);

        return proxy is null ? null : ToUsage(proxy);
    }

    public async Task EnsureAttendanceAllowedAsync(long meetingId, long snapshotId, CancellationToken cancellationToken)
    {
        var proxy = await GetActiveUsageAsync(meetingId, snapshotId, cancellationToken);
        if (proxy is null)
        {
            return;
        }

        if (proxy.Scope == ProxyScope.VoteOnly)
        {
            throw new AppException("PROXY_SCOPE_ATTENDANCE_DENIED", "Active proxy authorization does not allow attendance check-in.", StatusCodes.Status409Conflict);
        }
    }

    public async Task<ProxyUsageDto?> EnsureVoteAllowedAsync(long meetingId, long snapshotId, CancellationToken cancellationToken)
    {
        var proxy = await GetActiveUsageAsync(meetingId, snapshotId, cancellationToken);
        if (proxy is null)
        {
            return null;
        }

        if (proxy.Scope == ProxyScope.AttendanceOnly)
        {
            throw new AppException("PROXY_SCOPE_VOTE_DENIED", "Active proxy authorization does not allow voting.", StatusCodes.Status409Conflict);
        }

        return proxy;
    }

    public async Task<IReadOnlyCollection<ProxyAuthorizationResponse>> ListByMeetingAsync(long meetingId, CancellationToken cancellationToken)
    {
        var proxies = await dbContext.ProxyAuthorizations
            .AsNoTracking()
            .Include(x => x.GrantorSnapshot)
            .Where(x => x.MeetingId == meetingId)
            .OrderByDescending(x => x.ApprovedAtUtc)
            .ToListAsync(cancellationToken);

        return proxies.Select(ToResponse).ToList();
    }

    public async Task<IReadOnlyCollection<ShareholderProxySummaryDto>> ListShareholdersAsync(long meetingId, CancellationToken cancellationToken)
    {
        var snapshots = await dbContext.ShareholderSnapshots
            .AsNoTracking()
            .Where(x => x.MeetingId == meetingId)
            .OrderBy(x => x.ShareholderCode)
            .ToListAsync(cancellationToken);

        var activeProxySnapshotIds = await dbContext.ProxyAuthorizations
            .AsNoTracking()
            .Where(x => x.MeetingId == meetingId && x.Status == ProxyAuthorizationStatus.Active)
            .Select(x => x.GrantorSnapshotId)
            .ToListAsync(cancellationToken);

        var activeProxyLookup = activeProxySnapshotIds.ToHashSet();

        return snapshots.Select(snapshot => new ShareholderProxySummaryDto(
            snapshot.Id,
            snapshot.ShareholderCode,
            snapshot.ShareholderName,
            snapshot.VotingWeight,
            snapshot.AttendanceEligible,
            snapshot.VotingEligible,
            activeProxyLookup.Contains(snapshot.Id)))
            .ToList();
    }

    public async Task<ProxyAuthorizationResponse> CreateAsync(long meetingId, CreateProxyAuthorizationRequest request, RequestMetadata metadata, CancellationToken cancellationToken)
    {
        var meeting = await dbContext.Meetings.SingleOrDefaultAsync(x => x.Id == meetingId, cancellationToken)
            ?? throw new AppException("MEETING_NOT_FOUND", "Meeting not found.", StatusCodes.Status404NotFound);

        if (meeting.Status is MeetingStatus.Completed or MeetingStatus.Cancelled)
        {
            throw new AppException("MEETING_CLOSED_FOR_PROXY", "Meeting no longer accepts proxy authorization changes.", StatusCodes.Status409Conflict);
        }

        var snapshot = await dbContext.ShareholderSnapshots
            .SingleOrDefaultAsync(x => x.Id == request.GrantorSnapshotId && x.MeetingId == meetingId, cancellationToken)
            ?? throw new AppException("SNAPSHOT_NOT_FOUND", "Shareholder snapshot not found for this meeting.", StatusCodes.Status404NotFound);

        var effectiveFrom = request.EffectiveFromUtc ?? DateTime.UtcNow;
        if (request.EffectiveToUtc.HasValue && request.EffectiveToUtc <= effectiveFrom)
        {
            throw new AppException("PROXY_EFFECTIVE_WINDOW_INVALID", "EffectiveToUtc must be greater than EffectiveFromUtc.");
        }

        var activeProxy = await dbContext.ProxyAuthorizations
            .SingleOrDefaultAsync(
                x => x.MeetingId == meetingId
                     && x.GrantorSnapshotId == snapshot.Id
                     && x.Status == ProxyAuthorizationStatus.Active,
                cancellationToken);

        if (activeProxy is not null)
        {
            throw new AppException("PROXY_ALREADY_ACTIVE", "Shareholder already has an active proxy authorization.", StatusCodes.Status409Conflict);
        }

        var proxy = new ProxyAuthorization
        {
            MeetingId = meetingId,
            GrantorSnapshotId = snapshot.Id,
            DelegateName = request.DelegateName.Trim(),
            DelegateNationalIdMasked = request.DelegateNationalIdMasked?.Trim(),
            DelegateEmail = request.DelegateEmail?.Trim(),
            DelegatePhoneMasked = request.DelegatePhoneMasked?.Trim(),
            Scope = request.Scope,
            Status = ProxyAuthorizationStatus.Active,
            EffectiveFromUtc = effectiveFrom,
            EffectiveToUtc = request.EffectiveToUtc,
            ApprovedAtUtc = DateTime.UtcNow,
            ApprovedByUserId = metadata.UserId,
            Notes = request.Notes?.Trim(),
            CreatedAtUtc = DateTime.UtcNow,
            CreatedByUserId = metadata.UserId
        };

        dbContext.ProxyAuthorizations.Add(proxy);
        await dbContext.SaveChangesAsync(cancellationToken);

        proxy.GrantorSnapshot = snapshot;

        await auditService.WriteAsync(
            AuditAction.ProxyGranted,
            nameof(ProxyAuthorization),
            proxy.Id.ToString(),
            "SUCCESS",
            meetingId,
            metadata,
            new
            {
                snapshot.ShareholderCode,
                snapshot.ShareholderName,
                proxy.DelegateName,
                proxy.Scope,
                proxy.EffectiveFromUtc,
                proxy.EffectiveToUtc
            },
            cancellationToken,
            snapshotId: snapshot.Id);

        return ToResponse(proxy);
    }

    public async Task<ProxyAuthorizationResponse> RevokeAsync(long proxyAuthorizationId, RevokeProxyAuthorizationRequest request, RequestMetadata metadata, CancellationToken cancellationToken)
    {
        var proxy = await dbContext.ProxyAuthorizations
            .Include(x => x.GrantorSnapshot)
            .SingleOrDefaultAsync(x => x.Id == proxyAuthorizationId, cancellationToken)
            ?? throw new AppException("PROXY_NOT_FOUND", "Proxy authorization not found.", StatusCodes.Status404NotFound);

        if (proxy.Status != ProxyAuthorizationStatus.Active)
        {
            throw new AppException("PROXY_NOT_ACTIVE", "Only active proxy authorizations can be revoked.", StatusCodes.Status409Conflict);
        }

        proxy.Status = ProxyAuthorizationStatus.Revoked;
        proxy.RevokedAtUtc = DateTime.UtcNow;
        proxy.RevokedByUserId = metadata.UserId;
        proxy.RevokedReason = request.Reason.Trim();
        proxy.UpdatedAtUtc = DateTime.UtcNow;
        proxy.UpdatedByUserId = metadata.UserId;

        await dbContext.SaveChangesAsync(cancellationToken);

        await auditService.WriteAsync(
            AuditAction.ProxyRevoked,
            nameof(ProxyAuthorization),
            proxy.Id.ToString(),
            "SUCCESS",
            proxy.MeetingId,
            metadata,
            new
            {
                proxy.GrantorSnapshot?.ShareholderCode,
                proxy.DelegateName,
                proxy.RevokedReason
            },
            cancellationToken,
            snapshotId: proxy.GrantorSnapshotId);

        return ToResponse(proxy);
    }

    private static ProxyAuthorizationResponse ToResponse(ProxyAuthorization proxy)
    {
        return new ProxyAuthorizationResponse(
            proxy.Id,
            proxy.MeetingId,
            proxy.GrantorSnapshotId,
            proxy.GrantorSnapshot?.ShareholderCode ?? string.Empty,
            proxy.GrantorSnapshot?.ShareholderName ?? string.Empty,
            proxy.DelegateName,
            proxy.DelegateNationalIdMasked,
            proxy.DelegateEmail,
            proxy.DelegatePhoneMasked,
            proxy.Scope,
            proxy.Status,
            proxy.EffectiveFromUtc,
            proxy.EffectiveToUtc,
            proxy.ApprovedAtUtc,
            proxy.Notes,
            proxy.RevokedAtUtc,
            proxy.RevokedReason);
    }

    private static ProxyUsageDto ToUsage(ProxyAuthorization proxy)
    {
        return new ProxyUsageDto(
            proxy.Id,
            proxy.DelegateName,
            proxy.Scope,
            proxy.Status,
            proxy.EffectiveFromUtc,
            proxy.EffectiveToUtc);
    }
}
