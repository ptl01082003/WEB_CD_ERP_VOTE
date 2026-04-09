using System.Net;
using System.Net.Http.Json;
using System.Net.Mail;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using ShareholderVoting.Api.Common;
using ShareholderVoting.Api.Configuration;
using ShareholderVoting.Api.Contracts;
using ShareholderVoting.Api.Data;
using ShareholderVoting.Api.Domain;

namespace ShareholderVoting.Api.Services;

public sealed class NotificationService(
    VotingDbContext dbContext,
    TicketService ticketService,
    TicketTokenService ticketTokenService,
    AuditService auditService,
    IHttpClientFactory httpClientFactory,
    IOptions<NotificationOptions> notificationOptions,
    IOptions<SmtpOptions> smtpOptions,
    IOptions<SmsOptions> smsOptions,
    IOptions<PlatformOptions> platformOptions)
{
    public async Task<SendMeetingNotificationsResponse> SendMeetingInvitesAsync(long meetingId, SendMeetingNotificationsRequest request, RequestMetadata metadata, CancellationToken cancellationToken)
    {
        if (!request.SendEmail && !request.SendSms)
        {
            throw new AppException("NOTIFICATION_CHANNEL_REQUIRED", "At least one notification channel must be enabled.");
        }

        if (request.RegenerateMissingTickets)
        {
            await ticketService.GenerateAsync(
                meetingId,
                new GenerateTicketsRequest
                {
                    IncludeRawTokensInResponse = false,
                    PortalBaseUrl = platformOptions.Value.BaseCheckinUrl
                },
                metadata,
                cancellationToken);
        }

        var tickets = await dbContext.Tickets
            .Include(x => x.Meeting)
            .Include(x => x.Snapshot)
            .Where(x => x.MeetingId == meetingId)
            .OrderBy(x => x.Id)
            .ToListAsync(cancellationToken);

        if (tickets.Count == 0)
        {
            throw new AppException("TICKETS_NOT_FOUND", "No tickets found for this meeting.", StatusCodes.Status404NotFound);
        }

        var results = new List<NotificationDispatchResult>();
        foreach (var ticket in tickets)
        {
            if (request.SendEmail)
            {
                results.Add(await SendForChannelAsync(ticket, "EMAIL", metadata, cancellationToken));
            }

            if (request.SendSms)
            {
                results.Add(await SendForChannelAsync(ticket, "SMS", metadata, cancellationToken));
            }
        }

        return new SendMeetingNotificationsResponse(
            meetingId,
            results.Count,
            results.Count(x => string.Equals(x.Status, "SENT", StringComparison.OrdinalIgnoreCase)),
            results.Count(x => string.Equals(x.Status, "FAILED", StringComparison.OrdinalIgnoreCase)),
            results);
    }

    public async Task<NotificationDispatchResult> SendSingleAsync(SendSingleNotificationRequest request, RequestMetadata metadata, CancellationToken cancellationToken)
    {
        var ticket = await dbContext.Tickets
            .Include(x => x.Meeting)
            .Include(x => x.Snapshot)
            .SingleOrDefaultAsync(x => x.Id == request.TicketId, cancellationToken)
            ?? throw new AppException("TICKET_NOT_FOUND", "Ticket not found.", StatusCodes.Status404NotFound);

        if (request.SendEmail)
        {
            return await SendForChannelAsync(ticket, "EMAIL", metadata, cancellationToken);
        }

        if (request.SendSms)
        {
            return await SendForChannelAsync(ticket, "SMS", metadata, cancellationToken);
        }

        throw new AppException("NOTIFICATION_CHANNEL_REQUIRED", "At least one notification channel must be enabled.");
    }

    public async Task<NotificationEmailPreviewResponse> PreviewEmailAsync(long ticketId, CancellationToken cancellationToken)
    {
        var ticket = await GetTicketWithDetailsAsync(ticketId, cancellationToken);
        var content = BuildEmailContent(ticket);

        return new NotificationEmailPreviewResponse(
            ticket.Id,
            ticket.MeetingId,
            ticket.Snapshot!.ShareholderCode,
            ticket.Snapshot.ShareholderName,
            ticket.Snapshot.Email ?? string.Empty,
            content.Subject,
            content.HtmlBody,
            content.TextBody,
            content.CheckinUrl);
    }

    public async Task<NotificationDispatchResult> SendTestEmailAsync(long ticketId, SendTestEmailRequest request, RequestMetadata metadata, CancellationToken cancellationToken)
    {
        var ticket = await GetTicketWithDetailsAsync(ticketId, cancellationToken);
        var recipientEmail = string.IsNullOrWhiteSpace(request.ToEmail)
            ? ticket.Snapshot!.Email
            : request.ToEmail.Trim();

        if (string.IsNullOrWhiteSpace(recipientEmail))
        {
            throw new AppException("EMAIL_REQUIRED", "Recipient email is required for test email.");
        }

        var content = BuildEmailContent(ticket);
        await SendEmailAsync(recipientEmail, content, cancellationToken);

        dbContext.NotificationLogs.Add(new NotificationLog
        {
            MeetingId = ticket.MeetingId,
            SnapshotId = ticket.SnapshotId,
            TicketId = ticket.Id,
            Channel = "EMAIL",
            RecipientMasked = MaskRecipient(recipientEmail, "EMAIL"),
            TemplateCode = "MEETING_INVITE_PREVIEW",
            Status = "SENT",
            SentAtUtc = DateTime.UtcNow,
            CreatedAtUtc = DateTime.UtcNow,
            CreatedByUserId = metadata.UserId
        });
        await dbContext.SaveChangesAsync(cancellationToken);

        await auditService.WriteAsync(
            AuditAction.NotificationSent,
            nameof(NotificationLog),
            ticket.Id.ToString(),
            "SUCCESS",
            ticket.MeetingId,
            metadata,
            new { Channel = "EMAIL", Type = "TEST", ticket.Sid, ticket.Snapshot!.ShareholderCode, Recipient = MaskRecipient(recipientEmail, "EMAIL") },
            cancellationToken,
            ticketId: ticket.Id,
            snapshotId: ticket.SnapshotId);

        return new NotificationDispatchResult(
            ticket.Id,
            ticket.Snapshot!.ShareholderCode,
            ticket.Snapshot.ShareholderName,
            "EMAIL",
            "SENT",
            MaskRecipient(recipientEmail, "EMAIL"),
            null);
    }

    private async Task<NotificationDispatchResult> SendForChannelAsync(Ticket ticket, string channel, RequestMetadata metadata, CancellationToken cancellationToken)
    {
        var snapshot = ticket.Snapshot!;

        string? recipient = channel == "EMAIL" ? snapshot.Email : snapshot.PhoneMasked;
        if (string.IsNullOrWhiteSpace(recipient))
        {
            return await LogFailureAsync(ticket, channel, "Recipient is empty.", metadata, cancellationToken);
        }

        try
        {
            if (channel == "EMAIL")
            {
                await SendEmailAsync(recipient, BuildEmailContent(ticket), cancellationToken);
            }
            else
            {
                var smsContent = BuildSmsContent(ticket);
                await SendSmsAsync(recipient, smsContent.Message, cancellationToken);
            }

            dbContext.NotificationLogs.Add(new NotificationLog
            {
                MeetingId = ticket.MeetingId,
                SnapshotId = ticket.SnapshotId,
                TicketId = ticket.Id,
                Channel = channel,
                RecipientMasked = MaskRecipient(recipient, channel),
                TemplateCode = "MEETING_INVITE",
                Status = "SENT",
                SentAtUtc = DateTime.UtcNow,
                CreatedAtUtc = DateTime.UtcNow,
                CreatedByUserId = metadata.UserId
            });
            await dbContext.SaveChangesAsync(cancellationToken);

            await auditService.WriteAsync(
                AuditAction.NotificationSent,
                nameof(NotificationLog),
                ticket.Id.ToString(),
                "SUCCESS",
                ticket.MeetingId,
                metadata,
                new { Channel = channel, ticket.Sid, snapshot.ShareholderCode },
                cancellationToken,
                ticketId: ticket.Id,
                snapshotId: ticket.SnapshotId);

            return new NotificationDispatchResult(ticket.Id, snapshot.ShareholderCode, snapshot.ShareholderName, channel, "SENT", MaskRecipient(recipient, channel), null);
        }
        catch (Exception ex)
        {
            return await LogFailureAsync(ticket, channel, ex.Message, metadata, cancellationToken);
        }
    }

    private async Task<Ticket> GetTicketWithDetailsAsync(long ticketId, CancellationToken cancellationToken)
    {
        return await dbContext.Tickets
            .Include(x => x.Meeting)
            .Include(x => x.Snapshot)
            .SingleOrDefaultAsync(x => x.Id == ticketId, cancellationToken)
            ?? throw new AppException("TICKET_NOT_FOUND", "Ticket not found.", StatusCodes.Status404NotFound);
    }

    private EmailContent BuildEmailContent(Ticket ticket)
    {
        var rawToken = ticketTokenService.Generate(ticket.MeetingId, ticket.Meeting!.Code, ticket).RawToken;
        var checkinUrl = $"{platformOptions.Value.BaseCheckinUrl.TrimEnd('/')}?t={Uri.EscapeDataString(rawToken)}";
        var snapshot = ticket.Snapshot!;
        var meetingName = ticket.Meeting.Name;
        var meetingCode = ticket.Meeting.Code;
        var shareholderName = snapshot.ShareholderName;
        var shareholderCode = snapshot.ShareholderCode;
        var shares = Math.Round(snapshot.VotingWeight, 4);
        var startAt = ticket.Meeting.ScheduledAtUtc.ToLocalTime().ToString("yyyy-MM-dd HH:mm");

        var subject = $"Thu moi tham du {meetingName}";
        var textBody = $"""
Kinh gui {shareholderName},

Quy co dong duoc moi tham gia cuoc hop {meetingName}.
Ma cuoc hop: {meetingCode}
Ma co dong: {shareholderCode}
So co phan co quyen bieu quyet: {shares}
Thoi gian du kien: {startAt}

Link check-in/vao portal:
{checkinUrl}

Luu y:
- Khong chia se link nay cho nguoi khac.
- Sau khi check-in thanh cong, quy co dong co the vao portal de bieu quyet.

Ban to chuc DHCD
""";

        var htmlBody = $$"""
<!DOCTYPE html>
<html lang="vi">
<head>
  <meta charset="utf-8" />
  <title>{{WebUtility.HtmlEncode(subject)}}</title>
</head>
<body style="margin:0;padding:0;background:#f4efe8;font-family:Segoe UI,Arial,sans-serif;color:#1f2937;">
  <div style="max-width:720px;margin:0 auto;padding:32px 20px;">
    <div style="background:linear-gradient(135deg,#0f3d3e 0%,#16606d 100%);border-radius:24px 24px 0 0;padding:28px 32px;color:#f8fafc;">
      <div style="font-size:13px;letter-spacing:0.16em;text-transform:uppercase;opacity:0.72;">Shareholder Voting</div>
      <h1 style="margin:12px 0 0;font-size:30px;line-height:1.15;">Thu moi tham du Dai hoi co dong</h1>
      <p style="margin:12px 0 0;font-size:15px;line-height:1.6;max-width:520px;">Link duoc tao rieng cho tung co dong de check-in va vao cong bieu quyet. Vui long giu bao mat va khong chia se.</p>
    </div>
    <div style="background:#ffffff;border:1px solid #d7d2cb;border-top:none;border-radius:0 0 24px 24px;padding:32px;">
      <p style="margin:0 0 18px;font-size:16px;">Kinh gui <strong>{{WebUtility.HtmlEncode(shareholderName)}}</strong>,</p>
      <p style="margin:0 0 20px;font-size:15px;line-height:1.7;">Quy co dong duoc moi tham gia <strong>{{WebUtility.HtmlEncode(meetingName)}}</strong>. Thong tin truy cap cua quy vi:</p>
      <table role="presentation" style="width:100%;border-collapse:separate;border-spacing:0 12px;margin:0 0 24px;">
        <tr>
          <td style="width:34%;font-size:13px;color:#6b7280;">Ma cuoc hop</td>
          <td style="font-size:14px;font-weight:600;">{{WebUtility.HtmlEncode(meetingCode)}}</td>
        </tr>
        <tr>
          <td style="font-size:13px;color:#6b7280;">Ma co dong</td>
          <td style="font-size:14px;font-weight:600;">{{WebUtility.HtmlEncode(shareholderCode)}}</td>
        </tr>
        <tr>
          <td style="font-size:13px;color:#6b7280;">So co phan bieu quyet</td>
          <td style="font-size:14px;font-weight:600;">{{shares}}</td>
        </tr>
        <tr>
          <td style="font-size:13px;color:#6b7280;">Thoi gian du kien</td>
          <td style="font-size:14px;font-weight:600;">{{WebUtility.HtmlEncode(startAt)}}</td>
        </tr>
      </table>
      <div style="background:#f8fafc;border:1px solid #dbe7ee;border-radius:18px;padding:20px;margin-bottom:24px;">
        <div style="font-size:13px;color:#6b7280;margin-bottom:8px;">Link check-in / vao portal</div>
        <div style="word-break:break-all;font-size:14px;line-height:1.6;color:#0f3d3e;">{{WebUtility.HtmlEncode(checkinUrl)}}</div>
      </div>
      <div style="margin:0 0 24px;">
        <a href="{{WebUtility.HtmlEncode(checkinUrl)}}" style="display:inline-block;background:#b45309;color:#ffffff;text-decoration:none;font-weight:600;padding:14px 24px;border-radius:999px;">Mo cong check-in</a>
      </div>
      <ul style="padding-left:18px;margin:0 0 24px;color:#374151;font-size:14px;line-height:1.7;">
        <li>Khong chuyen tiep email hoac link nay cho nguoi khac.</li>
        <li>Sau khi check-in, he thong se cho phep vao portal bieu quyet theo tung nghi quyet.</li>
        <li>Neu can ho tro, vui long lien he Ban To chuc.</li>
      </ul>
      <p style="margin:0;font-size:14px;color:#4b5563;">Ban To chuc DHCD</p>
    </div>
  </div>
</body>
</html>
""";

        return new EmailContent(subject, textBody, htmlBody, checkinUrl);
    }

    private SmsContent BuildSmsContent(Ticket ticket)
    {
        var rawToken = ticketTokenService.Generate(ticket.MeetingId, ticket.Meeting!.Code, ticket).RawToken;
        var checkinUrl = $"{platformOptions.Value.BaseCheckinUrl.TrimEnd('/')}?t={Uri.EscapeDataString(rawToken)}";
        var message = $"[{ticket.Meeting.Name}] {ticket.Snapshot!.ShareholderName} vui long check-in tai: {checkinUrl}";
        return new SmsContent(message, checkinUrl);
    }

    private async Task SendEmailAsync(string recipientEmail, EmailContent content, CancellationToken cancellationToken)
    {
        if (!notificationOptions.Value.EmailEnabled)
        {
            throw new AppException("EMAIL_DISABLED", "Email notification is disabled.");
        }

        using var message = new MailMessage
        {
            From = new MailAddress(notificationOptions.Value.SenderEmail, notificationOptions.Value.SenderName),
            Subject = content.Subject,
            Body = content.HtmlBody,
            IsBodyHtml = true
        };
        message.To.Add(recipientEmail);
        message.AlternateViews.Add(AlternateView.CreateAlternateViewFromString(content.TextBody, Encoding.UTF8, "text/plain"));
        message.BodyEncoding = Encoding.UTF8;
        message.SubjectEncoding = Encoding.UTF8;

        using var client = new SmtpClient(smtpOptions.Value.Host, smtpOptions.Value.Port)
        {
            EnableSsl = smtpOptions.Value.EnableSsl,
            Credentials = new NetworkCredential(smtpOptions.Value.Username, smtpOptions.Value.Password)
        };

        using var registration = cancellationToken.Register(client.SendAsyncCancel);
        await client.SendMailAsync(message, cancellationToken);
    }

    private async Task SendSmsAsync(string phoneNumber, string message, CancellationToken cancellationToken)
    {
        if (!notificationOptions.Value.SmsEnabled)
        {
            throw new AppException("SMS_DISABLED", "SMS notification is disabled.");
        }

        var endpoint = smsOptions.Value.Endpoint;
        if (string.IsNullOrWhiteSpace(endpoint))
        {
            throw new AppException("SMS_ENDPOINT_MISSING", "SMS endpoint is not configured.");
        }

        var payload = new
        {
            to = phoneNumber,
            sender = smsOptions.Value.Sender,
            message,
            apiKey = smsOptions.Value.ApiKey
        };

        var client = httpClientFactory.CreateClient(nameof(NotificationService));
        var response = await client.PostAsJsonAsync(endpoint, payload, cancellationToken);
        response.EnsureSuccessStatusCode();
    }

    private async Task<NotificationDispatchResult> LogFailureAsync(Ticket ticket, string channel, string reason, RequestMetadata metadata, CancellationToken cancellationToken)
    {
        dbContext.NotificationLogs.Add(new NotificationLog
        {
            MeetingId = ticket.MeetingId,
            SnapshotId = ticket.SnapshotId,
            TicketId = ticket.Id,
            Channel = channel,
            RecipientMasked = MaskRecipient(channel == "EMAIL" ? ticket.Snapshot?.Email : ticket.Snapshot?.PhoneMasked, channel),
            TemplateCode = "MEETING_INVITE",
            Status = "FAILED",
            FailureReason = reason,
            CreatedAtUtc = DateTime.UtcNow,
            CreatedByUserId = metadata.UserId
        });
        await dbContext.SaveChangesAsync(cancellationToken);

        await auditService.WriteAsync(
            AuditAction.NotificationFailed,
            nameof(NotificationLog),
            ticket.Id.ToString(),
            "FAILED",
            ticket.MeetingId,
            metadata,
            new { Channel = channel, Reason = reason, ticket.Sid, ticket.Snapshot?.ShareholderCode },
            cancellationToken,
            ticketId: ticket.Id,
            snapshotId: ticket.SnapshotId);

        return new NotificationDispatchResult(
            ticket.Id,
            ticket.Snapshot?.ShareholderCode ?? string.Empty,
            ticket.Snapshot?.ShareholderName ?? string.Empty,
            channel,
            "FAILED",
            MaskRecipient(channel == "EMAIL" ? ticket.Snapshot?.Email : ticket.Snapshot?.PhoneMasked, channel),
            reason);
    }

    private static string MaskRecipient(string? recipient, string channel)
    {
        if (string.IsNullOrWhiteSpace(recipient))
        {
            return string.Empty;
        }

        if (channel == "EMAIL")
        {
            var parts = recipient.Split('@');
            if (parts.Length != 2 || parts[0].Length < 2)
            {
                return "***";
            }

            return $"{parts[0][0]}***@{parts[1]}";
        }

        if (recipient.Length < 4)
        {
            return "***";
        }

        return $"{new string('*', Math.Max(0, recipient.Length - 4))}{recipient[^4..]}";
    }

    private sealed record EmailContent(string Subject, string TextBody, string HtmlBody, string CheckinUrl);

    private sealed record SmsContent(string Message, string CheckinUrl);
}
