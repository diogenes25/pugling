# Sets the tower-game minutes per day for every child the father supervises, through the API of the running home
# server (no direct database write). The father types his PIN here; it is not stored.
#
#   .\scripts\turmspiel-minuten.ps1                  # 240 minutes (4 h) on http://localhost:5200 as adult 1
#   .\scripts\turmspiel-minuten.ps1 -Minuten 20      # back to the old value
param(
    [ValidateRange(0, 240)][int]$Minuten = 240,
    [string]$Server = 'http://localhost:5200',
    [int]$AdultId = 1
)
$ErrorActionPreference = 'Stop'

$secure = Read-Host "PIN von Erwachsenem $AdultId" -AsSecureString
$pin = [System.Net.NetworkCredential]::new('', $secure).Password
$login = Invoke-RestMethod -Method Post -Uri "$Server/api/v1/auth/adult" -ContentType 'application/json' `
    -Body (@{ adultId = $AdultId; pin = $pin } | ConvertTo-Json)
$pin = $null
$headers = @{ Authorization = "Bearer $($login.token)" }

$children = Invoke-RestMethod -Uri "$Server/api/v1/supervisor/children" -Headers $headers
foreach ($child in @($children)) {
    $before = $child.towerGameMinutesPerDay
    $after = Invoke-RestMethod -Method Patch -Uri "$Server/api/v1/supervisor/children/$($child.id)" -Headers $headers `
        -ContentType 'application/json' -Body (@{ towerGameMinutesPerDay = $Minuten } | ConvertTo-Json)
    "{0,-12} Kind {1}: {2} -> {3} Minuten" -f $child.name, $child.id, ($before ?? 'Vorgabe'), $after.towerGameMinutesPerDay
}
