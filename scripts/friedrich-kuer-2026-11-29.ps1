#requires -Version 7
<#
.SYNOPSIS
    Einmal-Skript (2026-11-29): die neuen Übungen für Friedrichs Englisch-Test (4.12.) und sein Französisch-Contrôle
    (8.12.) als Kür an seine beiden Pläne hängen.

.DESCRIPTION
    Voraussetzung: laden.py hat die neuen Übungen geladen (Englisch Unit 1 und Französisch Unité 5, je Titel).
    Das Skript findet sie über ihren Titel und hängt sie als Kür an (keine Pflicht, kein Malus, Stufe wie die
    Übung es vorgibt):

    - Plan 15 (Französisch): Participe passé nach le, la, les · déjà oder ne … pas encore · Verben auf -dre ·
      Fehlerjagd (envoyer, plaire, Plural, Adjektiv) · Contrôle-Mix Deutsch → Französisch.
    - Plan 16 (Englisch): Simple present oder present progressive · Simple past oder past progressive ·
      Relativsätze · Participle clauses nach Wahrnehmungsverben · Redemittel · Zahlen · Aboriginal people.

    Nichts Bestehendes wird verändert. Eine Übung, die schon im Plan hängt, wird übersprungen.
    Die PIN des Vater-Kontos wird verdeckt abgefragt und nirgends gespeichert.

.PARAMETER BaseUrl
    Vorgabe ist der Heimnetz-Server. Für eine Probe gegen eine Kopie: -BaseUrl http://127.0.0.1:<port>.

.PARAMETER Pin
    Nur für die Probe gegen eine Kopie mit Test-PIN. Am echten Server weglassen – dann fragt das Skript verdeckt.
#>
param(
    [string]$BaseUrl = 'http://127.0.0.1:5200',
    [string]$Pin
)

$ErrorActionPreference = 'Stop'
$api = "$BaseUrl/api/v1"
$childId = 3

if (-not $Pin) { $Pin = Read-Host -MaskInput 'PIN des Vater-Kontos (Papa)' }

function Invoke-Api([string]$Method, [string]$Path, $Body) {
    $a = @{ Method = $Method; Uri = "$api/$Path"; Headers = $script:headers }
    if ($null -ne $Body) {
        $a.Body = [System.Text.Encoding]::UTF8.GetBytes(($Body | ConvertTo-Json -Depth 10))
        $a.ContentType = 'application/json; charset=utf-8'
    }
    try { Invoke-RestMethod @a }
    catch { throw "$Method $Path fehlgeschlagen: $($_.ErrorDetails.Message ?? $_.Exception.Message)" }
}

$script:headers = @{}
$login = Invoke-Api POST 'auth/adult' @{ adultId = 1; pin = $Pin }
$script:headers = @{ Authorization = "Bearer $($login.token)" }
Write-Host "Angemeldet als $($login.name)."

# Plan, Referenzübung (liegt in der richtigen Unit) und die Titel der neuen Übungen.
$jobs = @(
    @{ PlanId = 15; PlanTitle = 'Französisch: Unité 1 – Wörter mit Lernkarte'; ReferenceExercise = 111
       Titles = @('Unité 5 · Participe passé nach le, la, les', 'Unité 5 · déjà oder ne … pas encore',
                  'Unité 5 · Verben auf -dre: participe passé', 'Unité 5 · Fehlerjagd: envoyer, plaire, Plural, Adjektiv',
                  'Unité 5 · Contrôle-Mix Deutsch → Französisch') },
    @{ PlanId = 16; PlanTitle = 'Englisch: Unit 1 Australia – Wörter mit Lernkarte'; ReferenceExercise = 78
       Titles = @('Unit 1 · Simple present oder present progressive?', 'Unit 1 · Simple past oder past progressive?',
                  'Unit 1 · Relativsätze: who, which, where, whose', 'Unit 1 · Participle clauses nach Wahrnehmungsverben',
                  'Unit 1 · Meinung äußern, zustimmen, widersprechen', 'Unit 1 · Zahlen: -teen oder -ty?',
                  'Unit 1 · Aboriginal people: Begriffe') }
)

# Vorprüfung aller Pläne und Übungen, bevor etwas geschrieben wird.
$work = @()
foreach ($j in $jobs) {
    $plan = Invoke-Api GET "supervisor/study-plans/$($j.PlanId)" $null
    if ($plan.childId -ne $childId -or $plan.title -ne $j.PlanTitle -or -not $plan.active) {
        throw "Plan $($j.PlanId) ist nicht Friedrichs aktiver Plan '$($j.PlanTitle)' – Abbruch, nichts geändert."
    }
    $ref = Invoke-Api GET "creator/exercises/$($j.ReferenceExercise)" $null
    $unitExercises = Invoke-Api GET "creator/exercises?seriesUnitId=$($ref.seriesUnitId)&take=500" $null
    $present = @((Invoke-Api GET "supervisor/study-plans/$($j.PlanId)/positions?pageSize=200" $null).exerciseId)
    $todo = @()
    foreach ($t in $j.Titles) {
        $hit = @($unitExercises | Where-Object { $_.title -eq $t })
        if ($hit.Count -ne 1) { throw "Übung '$t' nicht eindeutig gefunden ($($hit.Count) Treffer) – erst laden.py laufen lassen." }
        $todo += @{ Id = $hit[0].id; Title = $t; Present = ($present -contains $hit[0].id) }
    }
    $work += @{ Plan = $plan; Todo = $todo }
}

# Sicherung der echten Datenbank, bevor etwas geschrieben wird (nur am Heimnetz-Server).
if ($BaseUrl -match ':5200$') {
    $db = Join-Path $PSScriptRoot '..\backend\Pugling.Api\pugling.db'
    $backup = "$db.bak-vor-kuer-20261129"
    if (-not (Test-Path $backup)) { Copy-Item $db $backup }
    Write-Host "Sicherung: $backup"
}

foreach ($w in $work) {
    Write-Host ''
    Write-Host "Plan $($w.Plan.id): $($w.Plan.title)"
    foreach ($e in $w.Todo) {
        if ($e.Present) { Write-Host "  = $($e.Title) (hängt schon an Plan $($w.Plan.id))"; continue }
        $r = Invoke-Api POST "supervisor/study-plans/$($w.Plan.id)/positions" @{
            exerciseId = $e.Id; cadence = 'None'; pointsGoalMet = 0; penaltyCoins = 0
        }
        Write-Host ("  {0,4}  Kür  {1}" -f $r.id, $r.exerciseTitle)
    }
}
Write-Host ''
Write-Host 'Fertig. Bestehende Positionen und der Lernstand sind unverändert.'
