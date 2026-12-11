#requires -Version 7
<#
.SYNOPSIS
    Einmal-Skript (B-1312, 2026-12-11): die sechs Landeskunde-Zuordnungen fragen Vokabeln der Unit ab statt Sachwissen.

.DESCRIPTION
    Die Übungen #17, #18, #40, #95, #104 und #162 ordneten Sachwissen zu (Tube-Farben, Hauptstädte, Jahreszahlen). Nach
    Entscheidung 1 der Story (Vater, 2026-12-01) wird jedes Paar zu Wort ↔ erste Bedeutung aus der Wortliste derselben
    Unit. Die neuen Paare stehen in landeskunde-vokabeln-2026-12-11.json, je Übung mit dem erwarteten Altstand.

    1. Vorprüfung: liest jede Übung und vergleicht Typ, Unit, Paaranzahl und – solange sie noch nicht umgeschrieben ist –
       Titel und erste linke Seite mit dem Altstand. Jedes neue Paar muss im Vokabelspeicher stehen (Wort in der
       Lernsprache, erste Bedeutung der Übersetzung = rechte Seite). Weicht etwas ab, bricht das Skript ab, bevor es
       etwas schreibt.
    2. Sichert die echte Datenbank (nur am Heimnetz-Server).
    3. Schreibt je Übung per PUT (Vollersatz: alle übrigen Felder kommen unverändert aus dem GET zurück). Eine Übung,
       die schon den neuen Stand trägt, wird übersprungen – ein zweiter Lauf schreibt nichts.
    4. Nachprüfung: liest zurück und vergleicht Titel, Anweisung, Beschreibung und jedes Paar.

    Gelöscht wird nichts. Paaranzahl, Übungs-Id, Unit, Positionen und Lernstand bleiben; der Lernstand hängt am Index
    (gemessen 2026-12-11: 6 Zeilen an einer inaktiven Position, alle ohne Wiederholung). Kein Heimnetz-Neustart nötig.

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
. "$PSScriptRoot\_plan-api.ps1"

$data = Get-Content -Raw -Encoding utf8 "$PSScriptRoot\landeskunde-vokabeln-2026-12-11.json" | ConvertFrom-Json

Connect-PuglingApi $BaseUrl $Pin

function Test-Rewritten($e, $x) {
    $pairs = @($e.config.pairs)
    if ($e.title -cne $x.title -or $e.config.instruction -cne $x.instruction -or $e.description -cne $x.description) { return $false }
    if ($pairs.Count -ne $x.pairs.Count) { return $false }
    for ($i = 0; $i -lt $pairs.Count; $i++) {
        if ($pairs[$i].left -cne $x.pairs[$i].left -or $pairs[$i].right -cne $x.pairs[$i].right) { return $false }
    }
    $true
}

# --- Vorprüfung: alles lesen und vergleichen, bevor irgendetwas geschrieben wird -------------------------------------
$loaded = @{}
foreach ($x in $data.exercises) {
    $e = Invoke-Api GET "creator/exercises/$($x.id)" $null
    if ($e.type -ne 'Matching' -or $e.seriesUnitId -ne $x.unitId -or $e.seriesId -ne $x.seriesId) {
        throw "Übung $($x.id) ist nicht die Zuordnung aus Reihe $($x.seriesId), Unit $($x.unitId) – nichts geändert."
    }
    if (-not $e.isOwn) { throw "Übung $($x.id) darf das Konto nicht schreiben – nichts geändert." }
    $pairs = @($e.config.pairs)
    if ($pairs.Count -ne $x.before.pairCount -or $x.pairs.Count -ne $x.before.pairCount) {
        throw "Übung $($x.id) hat $($pairs.Count) Paare, erwartet $($x.before.pairCount) – nichts geändert."
    }
    if (-not (Test-Rewritten $e $x) -and ($e.title -cne $x.before.title -or $pairs[0].left -cne $x.before.firstLeft)) {
        throw "Übung $($x.id) trägt weder den Altstand noch den neuen Stand:`n  Titel: $($e.title)`n  erstes Paar: $($pairs[0].left)`nNichts geändert."
    }
    $lookup = Invoke-Api POST 'creator/vocabulary/lookup' @{ sourceLanguage = $x.sourceLanguage; targetLanguage = 'de'; words = @($x.pairs.left) }
    foreach ($p in $x.pairs) {
        $hit = @($lookup.words | Where-Object { $_.word -ceq $p.left }) | Select-Object -First 1
        $match = @($hit.matches) | Where-Object { $_.word -ceq $p.left -and (($_.translation -split '[,;]')[0].Trim()) -ceq $p.right }
        if (-not $match) { throw "Übung $($x.id): '$($p.left)' → '$($p.right)' steht so nicht im Vokabelspeicher – nichts geändert." }
    }
    $loaded["$($x.id)"] = $e
}
Write-Host "Vorprüfung ok: $($data.exercises.Count) Übungen, $(($data.exercises | ForEach-Object { $_.pairs.Count } | Measure-Object -Sum).Sum) Paare."

Backup-RealDatabase $BaseUrl 'landeskunde-vokabeln'

# --- Schreiben ------------------------------------------------------------------------------------------------------
foreach ($x in $data.exercises) {
    $e = $loaded["$($x.id)"]
    if (Test-Rewritten $e $x) { Write-Host "Übung $($x.id): schon umgeschrieben."; continue }

    # Vollersatz: jedes Feld des Payloads aus dem gelesenen Stand, nur Titel, Beschreibung und Config neu.
    $body = [ordered]@{
        title = $x.title; orderIndex = $e.orderIndex; rewardPoints = $e.rewardPoints
        config = [ordered]@{ instruction = $x.instruction; pairs = @($x.pairs | ForEach-Object { [ordered]@{ left = $_.left; right = $_.right } }) }
        suggestedBonus = $e.suggestedBonus; gradeMin = $e.gradeMin; gradeMax = $e.gradeMax; schoolTypes = $e.schoolTypes
        source = $e.source; categoryId = $e.categoryId; description = $x.description
        defaultUseLeitner = $e.defaultUseLeitner; defaultRequireTypedTest = $e.defaultRequireTypedTest
        defaultStage = $e.defaultStage; defaultItemCount = $e.defaultItemCount; executePublic = $e.executePublic
        interestTagIds = @($e.interestTagIds); grammarTopicIds = @($e.grammarTopicIds)
        bookPages = $e.bookPages; buildLevel = $e.buildLevel; buildTargetExerciseId = $e.buildTargetExerciseId
    }
    $null = Invoke-Api PUT "creator/textbook-series/$($x.seriesId)/units/$($x.unitId)/matching/$($x.id)" $body
    Write-Host "Übung $($x.id): $($x.pairs.Count) Paare geschrieben ($($x.title))."
}

# --- Nachprüfung ----------------------------------------------------------------------------------------------------
foreach ($x in $data.exercises) {
    $after = Invoke-Api GET "creator/exercises/$($x.id)" $null
    $before = $loaded["$($x.id)"]
    if (-not (Test-Rewritten $after $x)) { throw "Übung $($x.id): Titel, Anweisung, Beschreibung oder ein Paar weicht nach dem Schreiben ab." }
    if ($after.seriesUnitId -ne $before.seriesUnitId -or $after.executePublic -ne $before.executePublic -or
        $after.source -cne $before.source -or $after.orderIndex -ne $before.orderIndex) {
        throw "Übung $($x.id): Metadaten haben sich verändert."
    }
}
Write-Host "Fertig: die $($data.exercises.Count) Zuordnungen fragen Wörter der Unit ab."
