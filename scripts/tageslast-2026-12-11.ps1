#requires -Version 7
<#
.SYNOPSIS
    Vater-Entscheidung vom 2026-12-11: Tageslast kleiner (B-1638). Die Umbenennung Mathe → Mathematik (B-1444)
    geschah direkt in der DB: Fach 2 ist Grundbestand, die API lässt es niemanden umbenennen.

.DESCRIPTION
    1. Sichert die echte pugling.db (nur wenn das Ziel der Heimnetz-Server ist).
    2. Beendet die Vorbereitungs-Pflichten der vergangenen Klassenarbeiten (Taktung → None, die Pflichtphase bis gestern
       bleibt erhalten, B-659):
       - Friedrich, Contrôle 8.12.: die sechs „Leicht“-Positionen (Tagesziel) und Atelier A / Découvertes (Wochenziel).
       - Theodor, Englischarbeit 7.12.: zehn Wochenziele der Unit 1.
    Jede Position wird vor dem Ändern gegen Plan, Übungstitel und Taktung geprüft; passt eine nicht, bricht das Skript ab,
    bevor irgendetwas geändert ist. Ein zweiter Lauf überspringt, was schon erledigt ist.

.EXAMPLE
    pwsh scripts/tageslast-2026-12-11.ps1                                  # Heimnetz (:5200), fragt nach der PIN
    pwsh scripts/tageslast-2026-12-11.ps1 -BaseUrl http://127.0.0.1:5201 -Pin 4711   # Probe an der DB-Kopie
#>
param(
    [string]$BaseUrl = 'http://127.0.0.1:5200',
    [string]$Pin
)
$ErrorActionPreference = 'Stop'
. "$PSScriptRoot\_plan-api.ps1"

# planId, positionId, erwarteter Anfang des Übungstitels
$ende = @(
    # Friedrich – Contrôle 8.12. (Plan 15)
    @(15, 264, 'Unité 5 · Leicht'), @(15, 265, 'Unité 5 · Leicht'), @(15, 266, 'Unité 5 · Leicht'),
    @(15, 267, 'Unité 5 · Leicht'), @(15, 268, 'Unité 5 · Leicht'), @(15, 269, 'Unité 5 · Leicht'),
    @(15, 167, 'Unité 5 · Wörter Découvertes'), @(15, 168, 'Unité 5 · Wörter Atelier A'),
    # Theodor – Englischarbeit 7.12. (Plan 13)
    @(13, 104, 'Unit 1 · Question tags'), @(13, 105, 'Unit 1 · Past progressive'), @(13, 106, 'Unit 1 · Simple present'),
    @(13, 107, 'Unit 1 · Unregelmäßige Verben'), @(13, 256, 'Unit 1 · Small Talk'), @(13, 257, 'Unit 1 · Present Progressive'),
    @(13, 258, 'Unit 1 · Wörter Part A'), @(13, 259, 'Unit 1 · Wörter Part B'), @(13, 260, 'Unit 1 · Wörter Part C'),
    @(13, 261, 'Unit 1 · Wörter Text')
)

Connect-PuglingApi $BaseUrl $Pin

# --- Prüfen, bevor irgendetwas geändert wird ---------------------------------------------------------------------------
$offen = foreach ($e in $ende) {
    $planId, $posId, $titel = $e
    $p = Invoke-Api GET "supervisor/study-plans/$planId/positions/$posId" $null
    $uebung = $p.exerciseTitle
    if (-not "$uebung".StartsWith($titel)) { throw "Position $posId in Plan ${planId}: erwartet '$titel…', gefunden '$uebung'. Nichts geändert." }
    if ($p.cadence -eq 'None') { Write-Host "Position $posId schon ohne Taktung – übersprungen."; continue }
    if ($p.cadence -notin 'Daily', 'Weekly') { throw "Position $posId hat Taktung '$($p.cadence)'. Nichts geändert." }
    [pscustomobject]@{ PlanId = $planId; PosId = $posId; Titel = $uebung; Cadence = $p.cadence }
}

# --- Ändern ------------------------------------------------------------------------------------------------------------
Backup-RealDatabase $BaseUrl 'tageslast-20261211'


foreach ($o in $offen) {
    $null = Invoke-Api PATCH "supervisor/study-plans/$($o.PlanId)/positions/$($o.PosId)" @{ cadence = 'None' }
    Write-Host "Position $($o.PosId) ($($o.Cadence) → None): $($o.Titel)"
}

# --- Ergebnis ----------------------------------------------------------------------------------------------------------
# Über den Vater-Blick, nicht über student/…/today: dessen erster Abruf des Tages bucht die Malusse der verpassten Tage.
# Das soll der Sohn beim Öffnen auslösen, nicht dieses Skript.
foreach ($c in (Invoke-Api GET 'supervisor/children/at-a-glance' $null).children) {
    Write-Host ("{0}: heute {1} Tagesziele, {2} Wochenziele" -f $c.name, $c.duty.dailyGoalsTotalToday, $c.duty.weeklyGoalsTotalToday)
}
