#requires -Version 7
<#
.SYNOPSIS
    Einmal-Skript: Theodors Englisch-Text (Notting Hill Carnival Parade, Pos. 103) wird Tagespflicht, Part A (Pos. 99) Kür.

.DESCRIPTION
    Anlass: WebUntis vom 26.11. – Hausaufgabe zum 30.11. „WB p. 20, ex 7, and vocab (p. 232)“. Die Vokabeln von
    p. 232 gehören vermutlich zum Text (Annahme, kein Beleg). Es bleiben vier Tagespflichten. Gelöscht wird nichts.
    Die PIN des Vater-Kontos wird verdeckt abgefragt und nirgends gespeichert.
#>
param(
    [string]$BaseUrl = 'http://127.0.0.1:5200',
    [string]$Pin
)
$ErrorActionPreference = 'Stop'
$api = "$BaseUrl/api/v1"
$repo = Join-Path $PSScriptRoot '..'
if (-not $Pin) { $Pin = Read-Host -MaskInput 'PIN des Vater-Kontos (Papa)' }

function Invoke-Api([string]$Method, [string]$Path, $Body) {
    $a = @{ Method = $Method; Uri = "$api/$Path"; Headers = $script:headers }
    if ($null -ne $Body) {
        $a.Body = [System.Text.Encoding]::UTF8.GetBytes(($Body | ConvertTo-Json -Depth 8))
        $a.ContentType = 'application/json; charset=utf-8'
    }
    try { $r = Invoke-RestMethod @a; $r }
    catch { throw "$Method $Path fehlgeschlagen: $($_.ErrorDetails.Message ?? $_.Exception.Message)" }
}

$script:headers = @{}
$login = Invoke-Api POST 'auth/adult' @{ adultId = 1; pin = $Pin }
$script:headers = @{ Authorization = "Bearer $($login.token)" }
Write-Host "Angemeldet als $($login.name)."

# Pre-check: right plan, right child, positions still in the expected state.
$p = Invoke-Api GET 'supervisor/study-plans/13' $null
if ($p.childId -ne 1 -or -not $p.active) { throw 'Plan 13 ist nicht Theodors aktiver Plan – Abbruch, nichts geändert.' }
$pos = @(Invoke-Api GET 'supervisor/study-plans/13/positions' $null)
$a = @($pos | Where-Object { $_.id -eq 99 })
$t = @($pos | Where-Object { $_.id -eq 103 })
if ($a.Count -ne 1 -or $a[0].exerciseTitle -notlike '*Part A*') { throw 'Pos. 99 ist nicht Part A – Abbruch, nichts geändert.' }
if ($t.Count -ne 1 -or $t[0].exerciseTitle -notlike '*Notting Hill*') { throw 'Pos. 103 ist nicht der Text – Abbruch, nichts geändert.' }
if ($t[0].cadence -ne 'None' -or $a[0].cadence -ne 'Daily') { throw 'Plan 13 ist schon umgestellt – Abbruch, nichts geändert.' }

if ($BaseUrl -match ':5200$') {
    $db = Join-Path $repo 'backend\Pugling.Api\pugling.db'
    $backup = "$db.bak-vor-theodor-text-$((Get-Date).ToString('yyyyMMdd'))"
    if (-not (Test-Path $backup)) { Copy-Item $db $backup }
    Write-Host "Sicherung: $backup"
}

function Show($r) {
    $kind = if ($r.cadence -eq 'None') { 'Kür' } else { "Pflicht $($r.cadence)" }
    Write-Host ("  {0,4}  {1,-15} Dosis {2,2}  {3}" -f $r.id, $kind, $r.newItemsPerDay, $r.exerciseTitle)
}
Show (Invoke-Api PATCH 'supervisor/study-plans/13/positions/103' @{ cadence = 'Daily'; stage = 4; newItemsPerDay = 4
    goalThreshold = 80; requireTypedTest = $true; useLeitner = $true; pointsGoalMet = 20; penaltyCoins = 2 })
Show (Invoke-Api PATCH 'supervisor/study-plans/13/positions/99' @{ cadence = 'None'; pointsGoalMet = 0; penaltyCoins = 0 })

Write-Host ''
Write-Host 'Pflichten Plan 13 danach:'
Invoke-Api GET 'supervisor/study-plans/13/positions' $null | Where-Object { $_.cadence -ne 'None' } | ForEach-Object { Show $_ }
