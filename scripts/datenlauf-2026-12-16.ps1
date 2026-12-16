#requires -Version 7
<#
.SYNOPSIS
    Runbook (2026-12-16): die vom Vater freigegebenen Datenläufe gegen die echte DB, der Reihe nach.

.DESCRIPTION
    Freigegeben am 2026-12-16 (Chat): B-1444 (Mathe -> Mathematik), B-1312 + B-649, B-1561 (Hilfetexte), B-1551 (Rechenweg
    Kapitel III). Nicht dabei: B-648 (Zählung auf der Kopie fehlt) und B-1220 (Stichprobe fehlt).

    Voraussetzung: Der Heimnetz-Server läuft mit dem aktuellen Stand (`./scripts/heimnetz.ps1`, spielt offene Migrationen
    ein und sichert vorher), und dein Rechner hat nichts anderes auf Port 5200.

    Jeder Schritt ist ein Einmal-Skript mit eigener Vorprüfung und eigener Sicherung (`pugling.db.bak-vor-<tag>`); es bricht
    ab, bevor es schreibt, wenn der Altstand nicht passt. Ein Abbruch stoppt dieses Runbook. Die PIN wird einmal abgefragt.
    Mit -Steps lässt sich eine Auswahl fahren, mit -DryRun werden nur die Schritte aufgelistet.

.EXAMPLE
    ./scripts/datenlauf-2026-12-16.ps1
    ./scripts/datenlauf-2026-12-16.ps1 -Steps mathematik,landeskunde
#>
param(
    [string]$BaseUrl = 'http://127.0.0.1:5200',
    [ValidateSet('mathematik', 'landeskunde', 'saetze', 'regelhinweise', 'erklaerungen', 'rechenweg')]
    [string[]]$Steps = @('mathematik', 'landeskunde', 'saetze', 'regelhinweise', 'erklaerungen', 'rechenweg'),
    [switch]$DryRun
)

$ErrorActionPreference = 'Stop'
. "$PSScriptRoot\_plan-api.ps1"

$pin = Read-Host -MaskInput 'PIN des Vater-Kontos (Papa)'

function Invoke-Step([string]$Name, [scriptblock]$Body) {
    if ($Name -notin $Steps) { return }
    Write-Host "`n=== $Name ===" -ForegroundColor Cyan
    if ($DryRun) { Write-Host '(DryRun: nicht ausgeführt)'; return }
    & $Body
    if ($LASTEXITCODE -ne 0 -and $null -ne $LASTEXITCODE) { throw "Schritt $Name endete mit Code $LASTEXITCODE." }
}

# B-1444: Fach 2 heißt künftig "Mathematik" (WebUntis trifft es dann über den Langnamen). Davor Sicherung, danach lesen.
Invoke-Step 'mathematik' {
    Connect-PuglingApi $BaseUrl $pin
    $subject = Invoke-Api GET 'creator/subjects/2' $null
    if ($subject.name -eq 'Mathematik') { Write-Host 'Fach 2 heißt schon Mathematik.'; return }
    if ($subject.name -ne 'Mathe') { throw "Fach 2 heißt '$($subject.name)', erwartet 'Mathe' – nichts geändert." }
    Backup-RealDatabase $BaseUrl 'mathematik'
    $changed = Invoke-Api PATCH 'creator/subjects/2' @{ name = 'Mathematik' }
    Write-Host "Fach 2 heißt jetzt: $($changed.name)"
}

Invoke-Step 'landeskunde'    { & "$PSScriptRoot\landeskunde-vokabeln-2026-12-11.ps1" -BaseUrl $BaseUrl -Pin $pin }
Invoke-Step 'saetze'         { & "$PSScriptRoot\uebersetzungssaetze-aus-dem-speicher-2026-12-11.ps1" -BaseUrl $BaseUrl -Pin $pin }

# B-1561 Etappe 5: je Fach eine Datendatei, dasselbe Skript.
Invoke-Step 'regelhinweise'  {
    & "$PSScriptRoot\regelhinweise-franzoesisch-2026-12-08.ps1" -BaseUrl $BaseUrl -Pin $pin
    & "$PSScriptRoot\regelhinweise-franzoesisch-2026-12-08.ps1" -BaseUrl $BaseUrl -Pin $pin -DataFile "$PSScriptRoot\regelhinweise-latein-englisch-2026-12-08.json"
}
Invoke-Step 'erklaerungen'   {
    & "$PSScriptRoot\satz-erklaerungen-franzoesisch-2026-12-08.ps1" -BaseUrl $BaseUrl -Pin $pin
    & "$PSScriptRoot\satz-erklaerungen-franzoesisch-2026-12-08.ps1" -BaseUrl $BaseUrl -Pin $pin -DataFile "$PSScriptRoot\satz-erklaerungen-englisch-2026-12-08.json"
}

Invoke-Step 'rechenweg'      { & "$PSScriptRoot\rechenweg-kapitel3-2026-12-06.ps1" -BaseUrl $BaseUrl -Pin $pin }

Write-Host "`nFertig. Sicherungen liegen als backend/Pugling.Api/pugling.db.bak-vor-<tag> neben der DB." -ForegroundColor Green
