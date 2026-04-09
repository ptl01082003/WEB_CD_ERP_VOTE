using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using ShareholderVoting.Api.Data;
using ShareholderVoting.Api.Services;
using Xunit;

namespace ShareholderVoting.Api.IntegrationTests;

public sealed class BackendFlowTests(TestWebApplicationFactory factory) : IClassFixture<TestWebApplicationFactory>
{
    [Fact]
    public async Task Health_ready_returns_ok()
    {
        var client = factory.CreateClient();
        var response = await client.GetAsync("/health/ready");

        response.EnsureSuccessStatusCode();
        var payload = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Healthy", payload.GetProperty("status").GetString());
    }

    [Fact]
    public async Task Full_flow_login_create_meeting_checkin_vote_succeeds()
    {
        using var scope = factory.Services.CreateScope();
        var meetingService = scope.ServiceProvider.GetRequiredService<MeetingService>();
        var snapshotService = scope.ServiceProvider.GetRequiredService<SnapshotService>();
        var ticketService = scope.ServiceProvider.GetRequiredService<TicketService>();
        var checkinService = scope.ServiceProvider.GetRequiredService<CheckinService>();
        var resolutionService = scope.ServiceProvider.GetRequiredService<ResolutionService>();
        var voteService = scope.ServiceProvider.GetRequiredService<VoteService>();

        var metadata = await BuildAdminMetadataAsync();
        var meetingCode = "IT-" + Guid.NewGuid().ToString("N")[..8].ToUpperInvariant();
        var meeting = await meetingService.CreateAsync(new ShareholderVoting.Api.Contracts.CreateMeetingRequest
        {
            Code = meetingCode,
            Name = "Integration Test Meeting",
            ScheduledAtUtc = DateTime.UtcNow.AddDays(1),
            Timezone = "Asia/Bangkok"
        }, metadata, CancellationToken.None);

        var import = await snapshotService.ImportAsync(meeting.Id, new ShareholderVoting.Api.Contracts.ImportShareholdersRequest
        {
            SourceFileName = "integration.json",
            Rows =
            [
                new ShareholderVoting.Api.Contracts.ImportShareholderRowRequest
                {
                    ShareholderCode = "IT001",
                    ShareholderName = "Integration Shareholder",
                    Email = "integration@example.com",
                    Phone = "0901111111",
                    ShareQuantity = 100000,
                    VotingWeight = 100000,
                    AttendanceEligible = true,
                    VotingEligible = true
                }
            ]
        }, metadata, CancellationToken.None);

        await snapshotService.FreezeAsync(meeting.Id, new ShareholderVoting.Api.Contracts.FreezeSnapshotRequest
        {
            ImportBatchId = import.ImportBatchId
        }, metadata, CancellationToken.None);

        var tickets = await ticketService.GenerateAsync(meeting.Id, new ShareholderVoting.Api.Contracts.GenerateTicketsRequest
        {
            IncludeRawTokensInResponse = true,
            PortalBaseUrl = "http://localhost/ci"
        }, metadata, CancellationToken.None);
        var rawToken = tickets.Tickets[0].RawToken;
        Assert.False(string.IsNullOrWhiteSpace(rawToken));

        await meetingService.UpdateStatusAsync(meeting.Id, new ShareholderVoting.Api.Contracts.UpdateMeetingStatusRequest
        {
            Status = ShareholderVoting.Api.Domain.MeetingStatus.CheckinOpen
        }, metadata, CancellationToken.None);

        var checkin = await checkinService.CheckinAsync(new ShareholderVoting.Api.Contracts.CheckinRequest
        {
            Token = rawToken!,
            ScannerDeviceId = "IT-SCANNER",
            IdempotencyKey = Guid.NewGuid().ToString()
        }, metadata, CancellationToken.None);
        Assert.Equal("SUCCESS", checkin.Code);

        var resolution = await resolutionService.CreateAsync(meeting.Id, new ShareholderVoting.Api.Contracts.CreateResolutionRequest
        {
            Code = "IT-R1",
            Title = "Integration Resolution",
            DisplayOrder = 1,
            VoteType = ShareholderVoting.Api.Domain.VoteType.SingleChoice,
            ThresholdPercent = 51,
            DenominatorRule = ShareholderVoting.Api.Domain.DenominatorRule.PresentShares,
            AllowRevote = false,
            Options =
            [
                new ShareholderVoting.Api.Contracts.ResolutionOptionRequest { Code = "YES", Label = "Tan thanh", DisplayOrder = 1, CountsAsAbstain = false, CountsAsAgainst = false },
                new ShareholderVoting.Api.Contracts.ResolutionOptionRequest { Code = "NO", Label = "Khong tan thanh", DisplayOrder = 2, CountsAsAbstain = false, CountsAsAgainst = true }
            ]
        }, metadata, CancellationToken.None);

        await resolutionService.UpdateStatusAsync(resolution.Id, new ShareholderVoting.Api.Contracts.UpdateResolutionStatusRequest
        {
            Status = ShareholderVoting.Api.Domain.ResolutionStatus.Open
        }, metadata, CancellationToken.None);

        var vote = await voteService.CastAsync(new ShareholderVoting.Api.Contracts.CastVoteRequest
        {
            Token = rawToken!,
            ResolutionId = resolution.Id,
            OptionIds = [resolution.Options.First().Id],
            IdempotencyKey = Guid.NewGuid().ToString()
        }, metadata, CancellationToken.None);

        var result = await resolutionService.GetResultAsync(resolution.Id, CancellationToken.None);

        Assert.Equal("SUCCESS", vote.Code);
        Assert.Equal(ShareholderVoting.Api.Domain.ResolutionStatus.Open, result.Status);
        Assert.True(result.Options.First().AggregatedWeight > 0);
    }

    private async Task<ShareholderVoting.Api.Common.RequestMetadata> BuildAdminMetadataAsync()
    {
        using var scope = factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<VotingDbContext>();
        var passwordHashService = scope.ServiceProvider.GetRequiredService<PasswordHashService>();
        var admin = await dbContext.Users.SingleOrDefaultAsync(x => x.Username == "admin");
        if (admin is null)
        {
            admin = new ShareholderVoting.Api.Domain.User
            {
                Username = "admin",
                PasswordHash = passwordHashService.HashPassword("Admin@123456"),
                DisplayName = "Integration Admin",
                Role = ShareholderVoting.Api.Domain.UserRole.SuperAdmin,
                IsActive = true,
                CreatedAtUtc = DateTime.UtcNow
            };

            dbContext.Users.Add(admin);
            await dbContext.SaveChangesAsync();
        }

        return new ShareholderVoting.Api.Common.RequestMetadata(admin.Id, "test-ip", "test-agent", Guid.NewGuid().ToString("N"));
    }
}
