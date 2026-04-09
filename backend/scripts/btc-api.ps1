param(
  [ValidateSet('Demo','Swagger','PreviewEmail')]
  [string]$Action = 'Demo',
  [string]$BaseUrl = 'http://localhost:5238',
  [string]$Username = 'admin',
  [string]$Password = 'Admin@123456',
  [string]$MeetingCode = ('BTC-' + (Get-Date -Format 'yyyyMMddHHmmss')),
  [string]$TestEmail = 'btc@example.com',
  [long]$TicketId = 0
)

$ErrorActionPreference = 'Stop'

function Invoke-ApiJson {
  param(
    [string]$Method,
    [string]$Url,
    [object]$Body,
    [hashtable]$Headers = @{}
  )

  if ($null -ne $Body) {
    return Invoke-RestMethod -Method $Method -Uri $Url -Headers $Headers -Body ($Body | ConvertTo-Json -Depth 20) -ContentType 'application/json'
  }

  return Invoke-RestMethod -Method $Method -Uri $Url -Headers $Headers
}

function Get-AuthHeaders {
  $login = Invoke-ApiJson -Method Post -Url "$BaseUrl/api/auth/login" -Body @{
    username = $Username
    password = $Password
  }

  return @{
    Authorization = "Bearer $($login.accessToken)"
  }
}

function Run-DemoFlow {
  $authHeaders = Get-AuthHeaders

  Write-Host '1. Create meeting'
  $meeting = Invoke-ApiJson -Method Post -Url "$BaseUrl/api/meetings" -Headers $authHeaders -Body @{
    code = $MeetingCode
    name = "BTC Demo $MeetingCode"
    scheduledAtUtc = (Get-Date).ToUniversalTime().AddDays(1).ToString('o')
    timezone = 'Asia/Bangkok'
  }

  Write-Host '2. Import shareholders'
  $import = Invoke-ApiJson -Method Post -Url "$BaseUrl/api/meetings/$($meeting.id)/shareholders/import" -Headers $authHeaders -Body @{
    sourceFileName = 'btc-api.json'
    rows = @(
      @{
        shareholderCode = 'BTC001'
        shareholderName = 'BTC User 1'
        email = 'btc001@example.com'
        phone = '0901111111'
        shareQuantity = 90000
        votingWeight = 90000
        attendanceEligible = $true
        votingEligible = $true
      },
      @{
        shareholderCode = 'BTC002'
        shareholderName = 'BTC User 2'
        email = 'btc002@example.com'
        phone = '0902222222'
        shareQuantity = 110000
        votingWeight = 110000
        attendanceEligible = $true
        votingEligible = $true
      }
    )
  }

  Write-Host '3. Freeze snapshot'
  Invoke-ApiJson -Method Post -Url "$BaseUrl/api/meetings/$($meeting.id)/shareholders/freeze" -Headers $authHeaders -Body @{
    importBatchId = $import.importBatchId
  } | Out-Null

  Write-Host '4. Generate tickets'
  $tickets = Invoke-ApiJson -Method Post -Url "$BaseUrl/api/meetings/$($meeting.id)/tickets/generate" -Headers $authHeaders -Body @{
    includeRawTokensInResponse = $true
    portalBaseUrl = "$BaseUrl/ci"
  }
  $ticket = $tickets.tickets[0]

  Write-Host '5. Preview HTML email'
  $preview = Invoke-ApiJson -Method Get -Url "$BaseUrl/api/tickets/$($ticket.ticketId)/email-preview" -Headers $authHeaders -Body $null

  Write-Host '6. Send test email'
  try {
    Invoke-ApiJson -Method Post -Url "$BaseUrl/api/tickets/$($ticket.ticketId)/test-email" -Headers $authHeaders -Body @{
      toEmail = $TestEmail
    } | Out-Null
    $emailStatus = 'SENT'
  }
  catch {
    $emailStatus = "SKIPPED: $($_.Exception.Message)"
  }

  Write-Host '7. Open checkin'
  Invoke-ApiJson -Method Put -Url "$BaseUrl/api/meetings/$($meeting.id)/status" -Headers $authHeaders -Body @{
    status = 'CheckinOpen'
  } | Out-Null

  Write-Host '8. Checkin'
  $checkin = Invoke-ApiJson -Method Post -Url "$BaseUrl/api/checkin" -Headers $authHeaders -Body @{
    token = $ticket.rawToken
    scannerDeviceId = 'BTC-SCANNER'
    idempotencyKey = [guid]::NewGuid().ToString()
  }

  Write-Host '9. Create resolution'
  $resolution = Invoke-ApiJson -Method Post -Url "$BaseUrl/api/meetings/$($meeting.id)/resolutions" -Headers $authHeaders -Body @{
    code = 'BTC-R1'
    title = 'BTC demo resolution'
    displayOrder = 1
    voteType = 'SingleChoice'
    thresholdPercent = 51
    denominatorRule = 'PresentShares'
    allowRevote = $false
    options = @(
      @{ code = 'YES'; label = 'Tan thanh'; displayOrder = 1; countsAsAbstain = $false; countsAsAgainst = $false },
      @{ code = 'NO'; label = 'Khong tan thanh'; displayOrder = 2; countsAsAbstain = $false; countsAsAgainst = $true },
      @{ code = 'ABS'; label = 'Khong y kien'; displayOrder = 3; countsAsAbstain = $true; countsAsAgainst = $false }
    )
  }

  Write-Host '10. Open resolution'
  Invoke-ApiJson -Method Put -Url "$BaseUrl/api/resolutions/$($resolution.id)/status" -Headers $authHeaders -Body @{
    status = 'Open'
  } | Out-Null

  Write-Host '11. Vote'
  $vote = Invoke-ApiJson -Method Post -Url "$BaseUrl/api/voting/vote" -Body @{
    token = $ticket.rawToken
    resolutionId = $resolution.id
    optionIds = @($resolution.options[0].id)
    idempotencyKey = [guid]::NewGuid().ToString()
  }

  Write-Host '12. Audit'
  $audit = Invoke-ApiJson -Method Get -Url "$BaseUrl/api/audit/$($meeting.id)?take=20" -Headers $authHeaders -Body $null

  [pscustomobject]@{
    Swagger = "$BaseUrl/swagger"
    MeetingId = $meeting.id
    TicketId = $ticket.ticketId
    TicketPreview = $ticket.checkinUrl
    EmailSubject = $preview.subject
    EmailStatus = $emailStatus
    CheckinCode = $checkin.code
    VoteCode = $vote.code
    AuditCount = $audit.Count
  } | Format-List
}

switch ($Action) {
  'Swagger' {
    Start-Process "$BaseUrl/swagger"
  }
  'PreviewEmail' {
    if ($TicketId -le 0) {
      throw 'TicketId phai > 0 khi dung Action PreviewEmail.'
    }

    $authHeaders = Get-AuthHeaders
    Invoke-ApiJson -Method Get -Url "$BaseUrl/api/tickets/$TicketId/email-preview" -Headers $authHeaders -Body $null | ConvertTo-Json -Depth 10
  }
  default {
    Run-DemoFlow
  }
}
