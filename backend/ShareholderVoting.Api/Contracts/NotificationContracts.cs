using System.ComponentModel.DataAnnotations;

namespace ShareholderVoting.Api.Contracts;

public sealed class SendMeetingNotificationsRequest
{
    public bool SendEmail { get; set; } = true;
    public bool SendSms { get; set; }
    public bool RegenerateMissingTickets { get; set; } = true;
}

public sealed record NotificationDispatchResult(
    long TicketId,
    string ShareholderCode,
    string ShareholderName,
    string Channel,
    string Status,
    string? RecipientMasked,
    string? FailureReason);

public sealed record SendMeetingNotificationsResponse(
    long MeetingId,
    int TotalProcessed,
    int SentCount,
    int FailedCount,
    IReadOnlyCollection<NotificationDispatchResult> Results);

public sealed class SendSingleNotificationRequest
{
    [Required]
    public long TicketId { get; set; }

    public bool SendEmail { get; set; } = true;
    public bool SendSms { get; set; }
}

public sealed record NotificationEmailPreviewResponse(
    long TicketId,
    long MeetingId,
    string ShareholderCode,
    string ShareholderName,
    string RecipientEmail,
    string Subject,
    string HtmlBody,
    string TextBody,
    string CheckinUrl);

public sealed class SendTestEmailRequest
{
    [EmailAddress]
    public string? ToEmail { get; set; }
}
