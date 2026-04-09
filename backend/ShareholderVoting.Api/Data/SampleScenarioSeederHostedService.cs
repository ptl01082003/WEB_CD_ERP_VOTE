using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using ShareholderVoting.Api.Configuration;
using ShareholderVoting.Api.Contracts;
using ShareholderVoting.Api.Domain;
using ShareholderVoting.Api.Services;

namespace ShareholderVoting.Api.Data;

public sealed class SampleScenarioSeederHostedService(
    IServiceProvider serviceProvider,
    IOptions<SampleDataOptions> options) : IHostedService
{
    public async Task StartAsync(CancellationToken cancellationToken)
    {
        var config = options.Value;
        if (!config.Enabled)
        {
            return;
        }

        await using var scope = serviceProvider.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<VotingDbContext>();
        var meetingService = scope.ServiceProvider.GetRequiredService<MeetingService>();
        var snapshotService = scope.ServiceProvider.GetRequiredService<SnapshotService>();
        var ticketService = scope.ServiceProvider.GetRequiredService<TicketService>();
        var resolutionService = scope.ServiceProvider.GetRequiredService<ResolutionService>();

        var existingMeeting = await dbContext.Meetings.FirstOrDefaultAsync(x => x.Code == config.MeetingCode, cancellationToken);
        if (existingMeeting is not null)
        {
            return;
        }

        var metadata = new Common.RequestMetadata(null, "seed", "seed", "sample-seed");
        var meeting = await meetingService.CreateAsync(new CreateMeetingRequest
        {
            Code = config.MeetingCode,
            Name = config.MeetingName,
            ScheduledAtUtc = DateTime.UtcNow.AddDays(7),
            Timezone = "Asia/Bangkok"
        }, metadata, cancellationToken);

        var importBatch = await snapshotService.ImportAsync(meeting.Id, new ImportShareholdersRequest
        {
            SourceFileName = "sample-seed.json",
            Rows =
            [
                new()
                {
                    ShareholderCode = "CD001",
                    ShareholderName = "Nguyen Van A",
                    Email = "cd001@example.com",
                    Phone = "0901000001",
                    ShareQuantity = 100000,
                    VotingWeight = 100000,
                    AttendanceEligible = true,
                    VotingEligible = true
                },
                new()
                {
                    ShareholderCode = "CD002",
                    ShareholderName = "Tran Thi B",
                    Email = "cd002@example.com",
                    Phone = "0901000002",
                    ShareQuantity = 75000,
                    VotingWeight = 75000,
                    AttendanceEligible = true,
                    VotingEligible = true
                },
                new()
                {
                    ShareholderCode = "CD003",
                    ShareholderName = "Le Van C",
                    Email = "cd003@example.com",
                    Phone = "0901000003",
                    ShareQuantity = 50000,
                    VotingWeight = 50000,
                    AttendanceEligible = true,
                    VotingEligible = true
                }
            ]
        }, metadata, cancellationToken);

        await snapshotService.FreezeAsync(meeting.Id, new FreezeSnapshotRequest
        {
            ImportBatchId = importBatch.ImportBatchId
        }, metadata, cancellationToken);

        await ticketService.GenerateAsync(meeting.Id, new GenerateTicketsRequest
        {
            IncludeRawTokensInResponse = true,
            PortalBaseUrl = config.PortalBaseUrl
        }, metadata, cancellationToken);

        await resolutionService.CreateAsync(meeting.Id, new CreateResolutionRequest
        {
            Code = "R1",
            Title = "Thong qua bao cao nam",
            VoteType = VoteType.SingleChoice,
            ThresholdPercent = 51,
            DenominatorRule = DenominatorRule.PresentShares,
            Options =
            [
                new() { Code = "YES", Label = "Tan thanh", DisplayOrder = 1 },
                new() { Code = "NO", Label = "Khong tan thanh", DisplayOrder = 2, CountsAsAgainst = true },
                new() { Code = "ABS", Label = "Khong y kien", DisplayOrder = 3, CountsAsAbstain = true }
            ]
        }, metadata, cancellationToken);

        await resolutionService.CreateAsync(meeting.Id, new CreateResolutionRequest
        {
            Code = "R2",
            Title = "Bau thanh vien HDQT",
            VoteType = VoteType.MultipleChoice,
            MinSelections = 1,
            MaxSelections = 2,
            ThresholdPercent = 65,
            DenominatorRule = DenominatorRule.PresentShares,
            Options =
            [
                new() { Code = "A", Label = "Ung vien A", DisplayOrder = 1 },
                new() { Code = "B", Label = "Ung vien B", DisplayOrder = 2 },
                new() { Code = "C", Label = "Ung vien C", DisplayOrder = 3 }
            ]
        }, metadata, cancellationToken);

        await meetingService.UpdateStatusAsync(meeting.Id, new UpdateMeetingStatusRequest
        {
            Status = MeetingStatus.CheckinOpen
        }, metadata, cancellationToken);
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
