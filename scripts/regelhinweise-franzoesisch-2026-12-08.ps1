#requires -Version 7
<#
.SYNOPSIS
    Einmal-Skript (B-1561 Etappe 5, 2026-12-08): Regelhinweise für Friedrichs Französisch-Regelaufgaben ohne Hinweis.

.DESCRIPTION
    Seit B-1561 lässt sich jede Regelaufgabe leichter schalten und auflösen; der erklärende Text dazu ist der Regelhinweis
    (Tipp vor der Antwort, Erklärung nach einer falschen). In Plan 15 trugen ihn 102 von 235 Aufgaben nicht. Die Hinweise
    stehen in regelhinweise-franzoesisch-2026-12-08.json, je Aufgabe mit ihrem Wortlaut zur Prüfung.

    1. Liest jede der zwölf Übungen und prüft Typ, Unit, Anzahl und den Wortlaut jeder betroffenen Aufgabe. Weicht eine
       ab oder trägt sie schon einen anderen Hinweis, bricht das Skript ab, bevor es etwas schreibt.
    2. Sichert die echte Datenbank (nur am Heimnetz-Server).
    3. Schreibt je Übung per PUT (Vollersatz: alle übrigen Felder kommen unverändert aus dem GET zurück). Aufgabe und
       Lösung bleiben, vorhandene Hinweise bleiben; ein schon gesetzter gleicher Hinweis wird übersprungen.
    4. Liest zurück und prüft, dass jede Aufgabe der zwölf Übungen einen Hinweis trägt und sonst nichts anders ist.

    Gelöscht wird nichts; Lernstand und Pläne bleiben unberührt (die Aufgaben behalten Reihenfolge und Anzahl).
    Das Feld ist alt – das Skript braucht keinen Heimnetz-Neustart.

.PARAMETER BaseUrl
    Vorgabe ist der Heimnetz-Server. Für eine Probe gegen eine Kopie: -BaseUrl http://127.0.0.1:<port>.

.PARAMETER DataFile
    Andere Datendatei gleicher Form (Vorgabe: die Französisch-Datei neben dem Skript). Die Sicherung trägt ihren Namen.

.PARAMETER Pin
    Nur für die Probe gegen eine Kopie mit Test-PIN. Am echten Server weglassen – dann fragt das Skript verdeckt.
#>
param(
    [string]$BaseUrl = 'http://127.0.0.1:5200',
    [string]$Pin,
    [string]$DataFile
)

$ErrorActionPreference = 'Stop'
. "$PSScriptRoot\_plan-api.ps1"

if (-not $DataFile) { $DataFile = "$PSScriptRoot\regelhinweise-franzoesisch-2026-12-08.json" }
$data = Get-Content -Raw -Encoding utf8 $DataFile | ConvertFrom-Json

Connect-PuglingApi $BaseUrl $Pin

# --- Vorprüfung: alles lesen und vergleichen, bevor irgendetwas geschrieben wird -------------------------------------
$loaded = @{}
foreach ($x in $data.exercises) {
    $e = Invoke-Api GET "creator/exercises/$($x.id)" $null
    if ($e.type -ne 'Grammar' -or $e.seriesUnitId -ne $x.unitId) { throw "Übung $($x.id) ist nicht die Regelaufgabe aus Unit $($x.unitId) – nichts geändert." }
    $tasks = @($e.config.tasks)
    if ($tasks.Count -ne $x.taskCount) { throw "Übung $($x.id) hat $($tasks.Count) Aufgaben, erwartet $($x.taskCount) – nichts geändert." }
    foreach ($h in $x.hints) {
        $t = $tasks[$h.index]
        if ($t.prompt -cne $h.prompt) {
            throw "Übung $($x.id), Aufgabe $($h.index + 1) lautet anders als erwartet:`n  DB:     $($t.prompt)`n  Skript: $($h.prompt)`nNichts geändert."
        }
        if ($t.ruleHint -and $t.ruleHint -cne $h.ruleHint) {
            throw "Übung $($x.id), Aufgabe $($h.index + 1) trägt schon einen anderen Hinweis: $($t.ruleHint)`nNichts geändert."
        }
    }
    $loaded["$($x.id)"] = $e
}
Write-Host "Vorprüfung ok: $($data.exercises.Count) Übungen, $(($data.exercises | ForEach-Object { $_.hints.Count } | Measure-Object -Sum).Sum) Hinweise."

Backup-RealDatabase $BaseUrl ([System.IO.Path]::GetFileNameWithoutExtension($DataFile) -replace '-\d{4}-\d{2}-\d{2}$', '')

# --- Schreiben ------------------------------------------------------------------------------------------------------
foreach ($x in $data.exercises) {
    $e = $loaded["$($x.id)"]
    $new = @{}
    foreach ($h in $x.hints) { $new[[int]$h.index] = $h.ruleHint }
    $tasks = @()
    $changed = 0
    for ($i = 0; $i -lt $e.config.tasks.Count; $i++) {
        $t = $e.config.tasks[$i]
        $hint = $t.ruleHint
        if ($new.ContainsKey($i) -and $hint -cne $new[$i]) { $hint = $new[$i]; $changed++ }
        $tasks += [ordered]@{ prompt = $t.prompt; answer = $t.answer; ruleHint = $hint }
    }
    if ($changed -eq 0) { Write-Host "Übung $($x.id): alle Hinweise schon gesetzt."; continue }

    # Vollersatz: jedes Feld des Payloads aus dem gelesenen Stand, nur die Config mit den Hinweisen.
    $body = [ordered]@{
        title = $e.title; orderIndex = $e.orderIndex; rewardPoints = $e.rewardPoints
        config = [ordered]@{ instruction = $e.config.instruction; tasks = $tasks }
        suggestedBonus = $e.suggestedBonus; gradeMin = $e.gradeMin; gradeMax = $e.gradeMax; schoolTypes = $e.schoolTypes
        source = $e.source; categoryId = $e.categoryId; description = $e.description
        defaultUseLeitner = $e.defaultUseLeitner; defaultRequireTypedTest = $e.defaultRequireTypedTest
        defaultStage = $e.defaultStage; defaultItemCount = $e.defaultItemCount; executePublic = $e.executePublic
        interestTagIds = @($e.interestTagIds); grammarTopicIds = @($e.grammarTopicIds)
        bookPages = $e.bookPages; buildLevel = $e.buildLevel; buildTargetExerciseId = $e.buildTargetExerciseId
    }
    $null = Invoke-Api PUT "creator/textbook-series/$($x.seriesId ?? $data.seriesId)/units/$($x.unitId)/grammar/$($x.id)" $body
    Write-Host "Übung $($x.id): $changed Hinweise geschrieben."
}

# --- Nachprüfung ----------------------------------------------------------------------------------------------------
foreach ($x in $data.exercises) {
    $after = Invoke-Api GET "creator/exercises/$($x.id)" $null
    $before = $loaded["$($x.id)"]
    $new = @{}
    foreach ($h in $x.hints) { $new[[int]$h.index] = $h.ruleHint }
    if ($after.config.tasks.Count -ne $before.config.tasks.Count) { throw "Übung $($x.id): Anzahl der Aufgaben hat sich verändert." }
    for ($i = 0; $i -lt $before.config.tasks.Count; $i++) {
        $p = $after.config.tasks[$i]
        $q = $before.config.tasks[$i]
        if ($p.prompt -cne $q.prompt -or $p.answer -cne $q.answer) { throw "Übung $($x.id), Aufgabe $($i + 1): Aufgabe oder Lösung hat sich verändert." }
        $expected = if ($new.ContainsKey($i)) { $new[$i] } else { $q.ruleHint }
        if (-not $p.ruleHint -or $p.ruleHint -cne $expected) { throw "Übung $($x.id), Aufgabe $($i + 1): Hinweis fehlt oder ist anders nach dem Schreiben." }
    }
    if ($after.title -ne $before.title -or $after.executePublic -ne $before.executePublic -or $after.bookPages -ne $before.bookPages -or
        $after.config.instruction -cne $before.config.instruction) {
        throw "Übung $($x.id): Metadaten haben sich verändert."
    }
}
Write-Host "Fertig: jede Aufgabe der $($data.exercises.Count) Regelübungen trägt einen Hinweis."
