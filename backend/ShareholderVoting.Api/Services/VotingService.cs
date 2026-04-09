using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.Options;
using ShareholderVoting.Api.Contracts.Legacy;
using ShareholderVoting.Api.Data;
using ShareholderVoting.Api.Hubs;
using ShareholderVoting.Api.Models;
using ApiVoteCommand = ShareholderVoting.Api.Contracts.VoteCommand;

namespace ShareholderVoting.Api.Services;

public sealed class VotingService
{
    private readonly IHubContext<DashboardHub> _hubContext;
    private readonly IAdminUserRepository _adminUserRepository;
    private readonly ISnapshotRepository _snapshotRepository;
    private readonly SqlVotingWorkflowRepository _workflowRepository;
    private readonly DataSourceOptions _dataSourceOptions;
    private readonly Dictionary<string, AdminSessionState> _adminSessions = new(StringComparer.OrdinalIgnoreCase);

    public VotingService(
        IHubContext<DashboardHub> hubContext,
        IAdminUserRepository adminUserRepository,
        ISnapshotRepository snapshotRepository,
        SqlVotingWorkflowRepository workflowRepository,
        IOptions<DataSourceOptions> dataSourceOptions)
    {
        _hubContext = hubContext;
        _adminUserRepository = adminUserRepository;
        _snapshotRepository = snapshotRepository;
        _workflowRepository = workflowRepository;
        _dataSourceOptions = dataSourceOptions.Value;
    }

    public AdminLoginResponse? AdminLogin(AdminLoginCommand command)
    {
        var adminUser = _adminUserRepository.FindByUsername(command.Username);
        if (adminUser is null || !adminUser.IsActive)
        {
            return null;
        }

        var passwordHash = BuildHash(command.Password);
        if (!string.Equals(adminUser.PasswordHash, passwordHash, StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        var token = Convert.ToHexString(RandomNumberGenerator.GetBytes(24)).ToLowerInvariant();
        _adminSessions[token] = new AdminSessionState
        {
            DisplayName = adminUser.DisplayName,
            RoleCode = adminUser.RoleCode,
            Username = adminUser.Username
        };
        return new AdminLoginResponse(token, adminUser.DisplayName, adminUser.RoleCode);
    }

    public bool IsAdminTokenValid(string? token)
    {
        return !string.IsNullOrWhiteSpace(token)
            && _adminSessions.TryGetValue(token, out var session)
            && IsStaffRole(session.RoleCode);
    }

    public bool CanManageUsers(string? token)
    {
        return TryGetSession(token, out var session)
            && string.Equals(session.RoleCode, "ADMIN", StringComparison.OrdinalIgnoreCase);
    }

    public bool CanOperateMeeting(string? token)
    {
        return TryGetSession(token, out var session)
            && string.Equals(session.RoleCode, "ADMIN", StringComparison.OrdinalIgnoreCase);
    }

    public bool CanCastAdminVote(string? token)
    {
        return TryGetSession(token, out var session)
            && string.Equals(session.RoleCode, "ADMIN", StringComparison.OrdinalIgnoreCase);
    }

    public IReadOnlyList<AdminUserDto> GetAdminUsers()
    {
        return _adminUserRepository.GetAll()
            .Select(item => new AdminUserDto(item.AdminUserId, item.Username, item.DisplayName, item.RoleCode, item.IsActive))
            .ToList();
    }

    public IReadOnlyList<AdminUserDto> UpsertAdminUser(UpsertAdminUserCommand command)
    {
        var normalizedRole = command.RoleCode.Trim().ToUpperInvariant();
        if (!IsStaffRole(normalizedRole))
        {
            throw new InvalidOperationException("Role khong hop le.");
        }

        if (string.IsNullOrWhiteSpace(command.Username) || string.IsNullOrWhiteSpace(command.Password))
        {
            throw new InvalidOperationException("Username va password khong duoc de trong.");
        }

        _adminUserRepository.Upsert(new AdminUser
        {
            AdminUserId = Guid.NewGuid(),
            Username = command.Username.Trim(),
            PasswordHash = BuildHash(command.Password),
            DisplayName = string.IsNullOrWhiteSpace(command.DisplayName) ? command.Username.Trim() : command.DisplayName.Trim(),
            RoleCode = normalizedRole,
            IsActive = command.IsActive
        });

        return GetAdminUsers();
    }

    public DashboardDto BuildDashboard()
    {
        // Luon dong bo snapshot ERP + QR truoc khi lay dashboard de quyen va link trong DB/FE khop nhau.
        _workflowRepository.EnsureWorkflowData(_dataSourceOptions.MeetingCode, _dataSourceOptions.BaseShareholderUrl);

        var shareholders = _snapshotRepository.GetShareholders(_dataSourceOptions.MeetingCode).ToList();
        var resolutions = _snapshotRepository.GetResolutions(_dataSourceOptions.MeetingCode).ToList();
        var workflowData = _workflowRepository.GetDashboardData(_dataSourceOptions.MeetingCode);

        var totalShares = shareholders.Sum(item => item.Shares);
        var checkedInShares = shareholders.Where(item => item.Status == "Da check-in").Sum(item => item.Shares);
        var checkedInCount = shareholders.Count(item => item.Status == "Da check-in");
        var quorumPercent = totalShares == 0 ? 0 : decimal.Round((decimal)checkedInShares / totalShares * 100m, 2);

        var metrics = new List<MetricDto>
        {
            new("Tong co dong hop le", shareholders.Count.ToString(), "Du lieu chot tu snapshot VSD"),
            new("Tong co phan", totalShares.ToString("N0"), "Co phan co quyen bieu quyet"),
            new("Da check-in", checkedInCount.ToString(), "Trang thai cap nhat boi admin"),
            new("Quorum", $"{quorumPercent}%", "Ty le tham du tinh theo co phan"),
            new("Nghi quyet", resolutions.Count.ToString(), "Single, multiple, weighted")
        };

        return new DashboardDto(
            workflowData.Meeting,
            metrics,
            workflowData.ImportStatus,
            workflowData.Notifications,
            workflowData.Reports,
            shareholders.Select(item =>
            {
                var hasAccess = !string.Equals(item.Status, "Khong hop le", StringComparison.OrdinalIgnoreCase) && item.Shares > 0;
                var accessTicket = hasAccess ? BuildShareholderAccessTicket(item) : string.Empty;
                return new ShareholderDto(
                    item.Id,
                    item.Code,
                    item.FullName,
                    item.TaxCode,
                    item.Shares,
                    item.VotingPercent,
                    item.ProxyStatus,
                    item.Status,
                    accessTicket,
                    hasAccess ? BuildShareholderAccessLink(item) : string.Empty);
            }).ToList(),
            BuildResolutionDtos(resolutions),
            workflowData.ShareholderQr,
            workflowData.AuditLogs,
            workflowData.Timeline);
    }

    public ShareholderAccessDto? BuildShareholderAccess(string meetingCode, string ticket, string meetingToken)
    {
        _workflowRepository.EnsureWorkflowData(_dataSourceOptions.MeetingCode, _dataSourceOptions.BaseShareholderUrl);

        var ticketState = _workflowRepository.GetTicketState(meetingCode, ticket, meetingToken);
        if (ticketState is null)
        {
            return null;
        }

        var shareholders = _snapshotRepository.GetShareholders(meetingCode);
        var resolutions = _snapshotRepository.GetResolutions(meetingCode);
        var shareholder = shareholders.First(item => item.Code == ticketState.ShareholderCode);
        var accessState = ticketState.CanVote
            ? "OPEN_FOR_VOTE"
            : ticketState.IsApproved
                ? "APPROVED_WAITING"
                : ticketState.IsCheckedIn
                    ? "CHECKED_IN"
                    : "WAITING_ADMIN";
        var note = ticketState.CanVote
            ? "Co dong da duoc mo quyen bieu quyet. Co the vao app/web bang chinh QR nay."
            : ticketState.IsApproved
                ? "Ban to chuc da xac thuc thanh cong. Quyen dang duoc cap cho co dong."
                : "Dang cho ban to chuc quet QR va xac thuc quyen tham du.";

        return new ShareholderAccessDto(
            meetingCode,
            "Dai hoi dong co dong thuong nien",
            ticket,
            meetingToken,
            shareholder.Code,
            shareholder.FullName,
            shareholder.TaxCode,
            shareholder.Shares,
            shareholder.VotingPercent,
            ticketState.IsCheckedIn,
            ticketState.IsApproved,
            ticketState.CanVote,
            accessState,
            note,
            BuildResolutionDtos(resolutions));
    }

    public ShareholderAccessDto? ApproveShareholderAccess(string meetingCode, string ticket, string meetingToken)
    {
        _workflowRepository.EnsureWorkflowData(meetingCode, _dataSourceOptions.BaseShareholderUrl);
        _workflowRepository.ApproveTicket(meetingCode, ticket, meetingToken, "admin");
        return BuildShareholderAccess(meetingCode, ticket, meetingToken);
    }

    public DashboardDto CheckIn(string shareholderCode)
    {
        _workflowRepository.CheckInByShareholder(
            _dataSourceOptions.MeetingCode,
            shareholderCode,
            "admin",
            _dataSourceOptions.BaseShareholderUrl);
        return BuildDashboard();
    }

    public DashboardDto CastVote(ApiVoteCommand command)
    {
        _workflowRepository.SaveVote(
            _dataSourceOptions.MeetingCode,
            command.ShareholderCode,
            command.ResolutionId,
            command.SelectedOptions,
            "ADMIN",
            requireActiveSession: false);
        return BuildDashboard();
    }

    public ShareholderAccessDto? CastShareholderVote(ShareholderVoteCommand command)
    {
        var entry = BuildShareholderAccess(command.MeetingCode, command.Ticket, command.MeetingToken);
        if (entry is null || !entry.CanVote)
        {
            return null;
        }

        _workflowRepository.SaveVote(
            _dataSourceOptions.MeetingCode,
            entry.ShareholderCode,
            command.ResolutionId,
            command.SelectedOptions,
            "SHAREHOLDER",
            requireActiveSession: true);
        return BuildShareholderAccess(command.MeetingCode, command.Ticket, command.MeetingToken);
    }

    public Task NotifyDashboardUpdatedAsync()
    {
        return _hubContext.Clients.All.SendAsync("dashboard-updated");
    }

    private static List<ResolutionDto> BuildResolutionDtos(IReadOnlyList<Resolution> resolutions)
    {
        return resolutions.Select(item =>
            new ResolutionDto(item.Id, item.Code, item.Title, item.Category, item.Description, item.ApprovalThreshold, item.VoteType, item.Options)).ToList();
    }

    private string BuildShareholderAccessTicket(Shareholder shareholder)
    {
        // QR dung 1 ticket co dinh cho moi co dong trong suot mot ky hop de ban to chuc truy vet nhanh.
        return $"{_dataSourceOptions.MeetingCode.ToLowerInvariant()}-{shareholder.Code.ToLowerInvariant()}";
    }

    private string BuildShareholderAccessLink(Shareholder shareholder)
    {
        var ticket = BuildShareholderAccessTicket(shareholder);
        var meetingToken = BuildMeetingToken(_dataSourceOptions.MeetingCode, shareholder.Code, shareholder.TaxCode);
        return $"{_dataSourceOptions.BaseShareholderUrl.TrimEnd('/')}/?ticket={ticket}&meeting={_dataSourceOptions.MeetingCode}&token={meetingToken}";
    }

    private static string BuildMeetingToken(string meetingCode, string shareholderCode, string taxCode)
    {
        return Convert.ToHexString(SHA1.HashData(Encoding.UTF8.GetBytes($"{meetingCode}|{shareholderCode}|{taxCode}"))).ToLowerInvariant();
    }

    private static string BuildHash(string value)
    {
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value))).ToLowerInvariant();
    }

    private bool TryGetSession(string? token, out AdminSessionState session)
    {
        if (!string.IsNullOrWhiteSpace(token) && _adminSessions.TryGetValue(token, out session!))
        {
            return true;
        }

        session = new AdminSessionState();
        return false;
    }

    private static bool IsStaffRole(string? roleCode)
    {
        return string.Equals(roleCode, "ADMIN", StringComparison.OrdinalIgnoreCase)
            || string.Equals(roleCode, "AUDITOR", StringComparison.OrdinalIgnoreCase);
    }
}

public sealed class AdminSessionState
{
    public string Username { get; init; } = string.Empty;
    public string DisplayName { get; init; } = string.Empty;
    public string RoleCode { get; init; } = string.Empty;
}
