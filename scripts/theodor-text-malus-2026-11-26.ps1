#requires -Version 7
<#
.SYNOPSIS
    Korrektur zu theodor-englisch-text-2026-11-26.ps1: Pos. 103 bekam 2 statt 20 Münzen Malus (Anhebung vom 25.11.).
.DESCRIPTION
    Setzt nur penaltyCoins der Position 103 in Plan 13 auf 20. PIN wird verdeckt abgefragt.
#>
param([string]$BaseUrl = 'http://127.0.0.1:5200', [string]$Pin)
$ErrorActionPreference = 'Stop'
$api = "$BaseUrl/api/v1"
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
$pos = @(Invoke-Api GET 'supervisor/study-plans/13/positions' $null | Where-Object { $_.id -eq 103 })
if ($pos.Count -ne 1 -or $pos[0].cadence -ne 'Daily' -or $pos[0].exerciseTitle -notlike '*Notting Hill*') { throw 'Pos. 103 nicht wie erwartet – Abbruch, nichts geändert.' }
$p = Invoke-Api PATCH 'supervisor/study-plans/13/positions/103' @{ penaltyCoins = 20 }
Write-Host ("Pos. {0}: Malus {1} – {2}" -f $p.id, $p.penaltyCoins, $p.exerciseTitle)
