#requires -Version 7
<#
.SYNOPSIS
    Einmal-Skript (B-1561 Etappe 5, 2026-12-08): Erklärungen für Friedrichs Französisch-Übersetzungssätze.

.DESCRIPTION
    Seit B-1561 kann ein Übersetzungs-Satz eine Erklärung tragen; das Kind sieht sie nach der Antwort (richtig, falsch
    oder aufgelöst), nie davor. Die fünf Übersetzungs-Übungen in Plan 15 (81 Sätze) hatten keine. Die Erklärungen stehen
    in satz-erklaerungen-franzoesisch-2026-12-08.json, je Satz mit Wortlaut und Übersetzung zur Prüfung.

    1. Liest jede der fünf Übungen und prüft Typ, Unit, Anzahl sowie Satz und Übersetzung jedes Eintrags. Weicht einer
       ab oder trägt er schon eine andere Erklärung, bricht das Skript ab, bevor es etwas schreibt.
    2. Sichert die echte Datenbank (nur am Heimnetz-Server).
    3. Schreibt je Übung per PUT (Vollersatz: alle übrigen Felder kommen unverändert aus dem GET zurück). Satz,
       Übersetzung, „auch richtig“ und die Bindung an den Vokabelspeicher bleiben; eine schon gesetzte gleiche Erklärung
       wird übersprungen.
    4. Liest zurück und prüft, dass jeder Satz seine Erklärung trägt und sonst nichts anders ist.

    Gelöscht wird nichts; Lernstand und Pläne bleiben unberührt (die Sätze behalten Reihenfolge und Anzahl).
    Voraussetzung: der Heimnetz-Server läuft mit einem Stand, der das Feld kennt (ab Commit f3303ff1) – sonst lehnt der
    Server `explanation` als unbekanntes Feld ab (400 unknown_field) und das Skript bricht ohne Änderung ab.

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

if (-not $DataFile) { $DataFile = "$PSScriptRoot\satz-erklaerungen-franzoesisch-2026-12-08.json" }
$data = Get-Content -Raw -Encoding utf8 $DataFile | ConvertFrom-Json

Connect-PuglingApi $BaseUrl $Pin

# --- Vorprüfung: alles lesen und vergleichen, bevor irgendetwas geschrieben wird -------------------------------------
$loaded = @{}
foreach ($x in $data.exercises) {
    $e = Invoke-Api GET "creator/exercises/$($x.id)" $null
    if ($e.type -ne 'Translation' -or $e.seriesUnitId -ne $x.unitId) { throw "Übung $($x.id) ist nicht die Übersetzung aus Unit $($x.unitId) – nichts geändert." }
    $items = @($e.config.items)
    if ($items.Count -ne $x.items.Count) { throw "Übung $($x.id) hat $($items.Count) Sätze, erwartet $($x.items.Count) – nichts geändert." }
    for ($i = 0; $i -lt $items.Count; $i++) {
        $have = $items[$i]; $want = $x.items[$i]
        if ($have.source -cne $want.source -or $have.target -cne $want.target) {
            throw "Übung $($x.id), Satz $($i + 1) lautet anders als erwartet:`n  DB:     $($have.source) => $($have.target)`n  Skript: $($want.source) => $($want.target)`nNichts geändert."
        }
        if ($have.explanation -and $have.explanation -cne $want.explanation) {
            throw "Übung $($x.id), Satz $($i + 1) trägt schon eine andere Erklärung: $($have.explanation)`nNichts geändert."
        }
    }
    $loaded["$($x.id)"] = $e
}
Write-Host "Vorprüfung ok: $($data.exercises.Count) Übungen, $(($data.exercises | ForEach-Object { $_.items.Count } | Measure-Object -Sum).Sum) Sätze."

Backup-RealDatabase $BaseUrl ([System.IO.Path]::GetFileNameWithoutExtension($DataFile) -replace '-\d{4}-\d{2}-\d{2}$', '')

# --- Schreiben ------------------------------------------------------------------------------------------------------
foreach ($x in $data.exercises) {
    $e = $loaded["$($x.id)"]
    $items = @()
    $changed = 0
    for ($i = 0; $i -lt $e.config.items.Count; $i++) {
        $t = $e.config.items[$i]
        $text = $x.items[$i].explanation
        if ($t.explanation -cne $text) { $changed++ }
        # The store link travels along unchanged; the derived _self is response-only and stays out.
        $items += [ordered]@{ source = $t.source; target = $t.target; alternatives = $t.alternatives; vocabularyId = $t.vocabularyId; explanation = $text }
    }
    if ($changed -eq 0) { Write-Host "Übung $($x.id): alle Erklärungen schon gesetzt."; continue }

    # Vollersatz: jedes Feld des Payloads aus dem gelesenen Stand, nur die Config mit den Erklärungen.
    $body = [ordered]@{
        title = $e.title; orderIndex = $e.orderIndex; rewardPoints = $e.rewardPoints
        config = [ordered]@{ sourceLang = $e.config.sourceLang; targetLang = $e.config.targetLang; items = $items }
        suggestedBonus = $e.suggestedBonus; gradeMin = $e.gradeMin; gradeMax = $e.gradeMax; schoolTypes = $e.schoolTypes
        source = $e.source; categoryId = $e.categoryId; description = $e.description
        defaultUseLeitner = $e.defaultUseLeitner; defaultRequireTypedTest = $e.defaultRequireTypedTest
        defaultStage = $e.defaultStage; defaultItemCount = $e.defaultItemCount; executePublic = $e.executePublic
        interestTagIds = @($e.interestTagIds); grammarTopicIds = @($e.grammarTopicIds)
        bookPages = $e.bookPages; buildLevel = $e.buildLevel; buildTargetExerciseId = $e.buildTargetExerciseId
    }
    $null = Invoke-Api PUT "creator/textbook-series/$($x.seriesId ?? $data.seriesId)/units/$($x.unitId)/translation/$($x.id)" $body
    Write-Host "Übung $($x.id): $changed Erklärungen geschrieben."
}

# --- Nachprüfung ----------------------------------------------------------------------------------------------------
foreach ($x in $data.exercises) {
    $after = Invoke-Api GET "creator/exercises/$($x.id)" $null
    $before = $loaded["$($x.id)"]
    if ($after.config.items.Count -ne $before.config.items.Count) { throw "Übung $($x.id): Anzahl der Sätze hat sich verändert." }
    for ($i = 0; $i -lt $before.config.items.Count; $i++) {
        $p = $after.config.items[$i]
        $q = $before.config.items[$i]
        if ($p.source -cne $q.source -or $p.target -cne $q.target -or $p.vocabularyId -ne $q.vocabularyId -or
            (@($p.alternatives) -join '|') -cne (@($q.alternatives) -join '|')) {
            throw "Übung $($x.id), Satz $($i + 1): Satz, Übersetzung, Alternativen oder Vokabel-Bindung haben sich verändert."
        }
        if ($p.explanation -cne $x.items[$i].explanation) { throw "Übung $($x.id), Satz $($i + 1): Erklärung fehlt nach dem Schreiben." }
    }
    if ($after.title -ne $before.title -or $after.executePublic -ne $before.executePublic -or $after.bookPages -ne $before.bookPages -or
        $after.config.sourceLang -ne $before.config.sourceLang -or $after.config.targetLang -ne $before.config.targetLang) {
        throw "Übung $($x.id): Metadaten haben sich verändert."
    }
}
Write-Host "Fertig: jeder Satz der $($data.exercises.Count) Übersetzungs-Übungen trägt eine Erklärung."
