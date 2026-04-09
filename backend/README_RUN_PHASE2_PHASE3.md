# AGM Backend Runbook

## 1. Bat backend

```powershell
cd D:\LONG\Project\WEB_CD_ERP_VOTE\backend\ShareholderVoting.Api
dotnet run
```

Swagger:

```text
http://localhost:5238/swagger
```

Swagger JSON:

```text
http://localhost:5238/swagger/v1/swagger.json
```

## 2. Neu muon co du lieu mau tu dong

Bat trong `appsettings.json`:

```json
"SampleData": {
  "Enabled": true
}
```

Lan dau khoi dong se seed:
- 1 meeting mau
- 3 shareholder snapshot
- ticket/token
- 2 resolution
- meeting status = `CheckinOpen`

## 3. Smoke test full flow

```powershell
cd D:\LONG\Project\WEB_CD_ERP_VOTE\backend
powershell -ExecutionPolicy Bypass -File .\scripts\smoke-test.ps1
```

Script se tu dong:
- login admin
- create meeting
- import shareholder
- freeze snapshot
- generate ticket
- check-in
- create resolution
- open resolution
- vote
- lay audit/result

## 4. Notification gui that

Can dien:
- `Notification.EmailEnabled = true`
- `Notification.SenderEmail`
- `Smtp.Host`, `Smtp.Port`, `Smtp.Username`, `Smtp.Password`

Neu co SMS provider webhook:
- `Notification.SmsEnabled = true`
- `Sms.Endpoint`
- `Sms.ApiKey`
- `Sms.Sender`

Endpoint gui:

```text
POST /api/meetings/{meetingId}/notifications/send
POST /api/tickets/send
GET /api/tickets/{ticketId}/email-preview
POST /api/tickets/{ticketId}/test-email
```

Email HTML preview tra ve:
- `subject`
- `htmlBody`
- `textBody`
- `checkinUrl`

## 5. BTC quick test

PowerShell demo:

```powershell
cd D:\LONG\Project\WEB_CD_ERP_VOTE\backend
powershell -ExecutionPolicy Bypass -File .\scripts\btc-api.ps1 -Action Demo
```

Mo Swagger:

```powershell
cd D:\LONG\Project\WEB_CD_ERP_VOTE\backend
powershell -ExecutionPolicy Bypass -File .\scripts\btc-api.ps1 -Action Swagger
```

Preview email theo ticket:

```powershell
cd D:\LONG\Project\WEB_CD_ERP_VOTE\backend
powershell -ExecutionPolicy Bypass -File .\scripts\btc-api.ps1 -Action PreviewEmail -TicketId 1
```

Postman collection:
- `backend/postman/ShareholderVoting.Api.postman_collection.json`

Thu tu chay nhanh trong Postman:
- `Auth/Login Admin`
- `Meetings/Create Meeting`
- `Meetings/Import Shareholders`
- `Meetings/Freeze Snapshot`
- `Meetings/Generate Tickets`
- `Tickets/Preview Email HTML`
- `Checkin And Vote/...`
