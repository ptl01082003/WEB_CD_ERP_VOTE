param(
  [string]$BaseUrl = 'http://localhost:5238',
  [string]$Username = 'admin',
  [string]$Password = 'Admin@123456',
  [string]$MeetingCode = ('DHCD-' + (Get-Date -Format 'yyyyMMddHHmmss'))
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
    return Invoke-RestMethod -Method $Method -Uri $Url -Headers $Headers -Body ($Body | ConvertTo-Json -Depth 10) -ContentType 'application/json'
  }

  return Invoke-RestMethod -Method $Method -Uri $Url -Headers $Headers
}

Write-Host '1. Login admin'
$login = Invoke-ApiJson -Method Post -Url "$BaseUrl/api/auth/login" -Body @{
  username = $Username
  password = $Password
}
$token = $login.accessToken
$authHeaders = @{ Authorization = "Bearer $token" }

Write-Host '2. Create meeting'
$meeting = Invoke-ApiJson -Method Post -Url "$BaseUrl/api/meetings" -Headers $authHeaders -Body @{
  code = $MeetingCode
  name = "Smoke Test $MeetingCode"
  scheduledAtUtc = (Get-Date).ToUniversalTime().AddDays(1).ToString('o')
  timezone = 'Asia/Bangkok'
}

Write-Host '3. Import shareholders'
$import = Invoke-ApiJson -Method Post -Url "$BaseUrl/api/meetings/$($meeting.id)/shareholders/import" -Headers $authHeaders -Body @{
  sourceFileName = 'smoke-test.json'
  rows = @(
    @{
      shareholderCode = 'ST001'
      shareholderName = 'Smoke Tester 1'
      email = 'st001@example.com'
      phone = '0901111111'
      shareQuantity = 120000
      votingWeight = 120000
      attendanceEligible = $true
      votingEligible = $true
    },
    @{
      shareholderCode = 'ST002'
      shareholderName = 'Smoke Tester 2'
      email = 'st002@example.com'
      phone = '0902222222'
      shareQuantity = 80000
      votingWeight = 80000
      attendanceEligible = $true
      votingEligible = $true
    }
  )
}

Write-Host '4. Freeze snapshot'
Invoke-ApiJson -Method Post -Url "$BaseUrl/api/meetings/$($meeting.id)/shareholders/freeze" -Headers $authHeaders -Body @{
  importBatchId = $import.importBatchId
} | Out-Null

Write-Host '5. Generate tickets'
$tickets = Invoke-ApiJson -Method Post -Url "$BaseUrl/api/meetings/$($meeting.id)/tickets/generate" -Headers $authHeaders -Body @{
  includeRawTokensInResponse = $true
  portalBaseUrl = "$BaseUrl/ci"
}
$rawToken = $tickets.tickets[0].rawToken

Write-Host '6. Open check-in'
Invoke-ApiJson -Method Put -Url "$BaseUrl/api/meetings/$($meeting.id)/status" -Headers $authHeaders -Body @{
  status = 'CheckinOpen'
} | Out-Null

Write-Host '7. Check-in ticket'
$checkin = Invoke-ApiJson -Method Post -Url "$BaseUrl/api/checkin" -Headers $authHeaders -Body @{
  token = $rawToken
  scannerDeviceId = 'SMOKE-SCANNER'
  idempotencyKey = [guid]::NewGuid().ToString()
}

Write-Host '8. Create resolution'
$resolution = Invoke-ApiJson -Method Post -Url "$BaseUrl/api/meetings/$($meeting.id)/resolutions" -Headers $authHeaders -Body @{
  code = 'SMOKE-R1'
  title = 'Smoke resolution'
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

Write-Host '9. Open resolution'
Invoke-ApiJson -Method Put -Url "$BaseUrl/api/resolutions/$($resolution.id)/status" -Headers $authHeaders -Body @{
  status = 'Open'
} | Out-Null

Write-Host '10. Cast vote'
$vote = Invoke-ApiJson -Method Post -Url "$BaseUrl/api/voting/vote" -Body @{
  token = $rawToken
  resolutionId = $resolution.id
  optionIds = @($resolution.options[0].id)
  idempotencyKey = [guid]::NewGuid().ToString()
}

Write-Host '11. Fetch result and audit'
$result = Invoke-ApiJson -Method Get -Url "$BaseUrl/api/resolutions/$($resolution.id)/results" -Headers $authHeaders -Body $null
$audit = Invoke-ApiJson -Method Get -Url "$BaseUrl/api/audit/$($meeting.id)?take=20" -Headers $authHeaders -Body $null

[pscustomobject]@{
  MeetingId = $meeting.id
  MeetingCode = $meeting.code
  CheckinCode = $checkin.code
  VoteCode = $vote.code
  Passed = $result.passed
  AuditCount = $audit.Count
  TicketPreview = $tickets.tickets[0].checkinUrl
} | Format-List
