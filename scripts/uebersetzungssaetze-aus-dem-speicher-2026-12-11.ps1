#requires -Version 7
<#
.SYNOPSIS
    Einmal-Skript (B-649, 2026-12-11): deutsche Übersetzungssätze verlassen den Vokabelspeicher.

.DESCRIPTION
    Bis B-649 legte jede Übersetzungsübung ihre Satzpaare im Vokabelspeicher an, auch bei sourceLang "de". Dann steht ein
    deutscher Satz als "Wort der Lernsprache" im Speicher (gemessen an der Kopie vom 2026-12-11: 113 Einträge aus 11
    Übungen, kein Lernstand, keine Vokabelübung, kein Tag, keine Grundform). Seit B-649 bleibt ein solches Paar in der
    Übung; dieses Skript räumt den Bestand nach.

    1. Prüft, dass der Server B-649 kennt: Er muss nach dem ersten Schreiben ein deutsches Paar ohne vocabularyId
       zurückgeben. Ein Server ohne B-649 legte das Paar sofort neu an – dann bricht das Skript ab. Geschadet hat das
       nicht: der Speicher findet den vorhandenen Eintrag und verknüpft ihn wieder.
    2. Sichert die echte Datenbank (nur am Heimnetz-Server).
    3. Löst je Übersetzungsübung mit sourceLang "de" die vocabularyId jedes Paars (PUT, Vollersatz; Satz, Lösung,
       Alternativen und Erklärung bleiben, Reihenfolge und Anzahl auch – der Lernstand hängt am Index).
    4. Löscht jeden Eintrag mit Quellsprache "de", der Wort für Wort ein Satzpaar einer dieser Übersetzungen ist, kein
       Tag trägt und nichts mehr verwendet (Löschsperre des Servers: Verwendung, Grundform) – auch einen, dessen Bindung
       ein früherer, abgebrochener Lauf schon gelöst hat. Vorher wird nur lesend in der Datenbank nachgesehen, ob noch
       irgendeine Zeile auf den Eintrag zeigt (Kind-Tags, Bildverknüpfung, Bildwahl eines Kindes, Rückmeldungen,
       Lernstand …): das Löschen nähme sie per Cascade mit, und die Löschsperre des Servers zählt sie nicht. Ein solcher
       Eintrag bleibt stehen. Alles andere, was bleibt, wird ebenfalls gemeldet.
    5. Nachprüfung: kein Übersetzungspaar mit sourceLang "de" trägt mehr eine vocabularyId; gemeldet wird, wie viele
       Einträge mit Quellsprache "de" der Speicher danach noch hat (Ziel: 0).

    Ein zweiter Lauf schreibt nichts mehr. Kein Heimnetz-Neustart durch das Skript – aber der Server muss den Code mit
    B-649 bereits laufen haben (siehe 1).

.PARAMETER BaseUrl
    Vorgabe ist der Heimnetz-Server. Für eine Probe gegen eine Kopie: -BaseUrl http://127.0.0.1:<port>.

.PARAMETER Pin
    Nur für die Probe gegen eine Kopie mit Test-PIN. Am echten Server weglassen – dann fragt das Skript verdeckt.

.PARAMETER DbPath
    Die Datenbank, gegen die der Server läuft – nur gelesen, für die Prüfung in Schritt 4. Am Heimnetz-Server weglassen
    (dieselbe Datei, die die Sicherung nimmt); für eine Probe gegen eine Kopie die Datei der Kopie angeben. Braucht Python.
#>
param(
    [string]$BaseUrl = 'http://127.0.0.1:5200',
    [string]$Pin,
    [string]$DbPath
)

$ErrorActionPreference = 'Stop'
. "$PSScriptRoot\_plan-api.ps1"

if (-not $DbPath) {
    if (-not (Test-HeimnetzTarget $BaseUrl)) { throw "Gegen eine Kopie bitte -DbPath angeben (die Datei der Kopie) – nichts geändert." }
    $DbPath = Join-Path $PSScriptRoot '..\backend\Pugling.Api\pugling.db'
}
if (-not (Test-Path $DbPath)) { throw "Datenbank nicht gefunden: $DbPath – nichts geändert." }
$null = Get-Command python -ErrorAction Stop

# Zählt je Kandidat jede Zeile irgendeiner Tabelle mit einer Spalte VocabularyId, die auf ihn zeigt – nur lesend
# (mode=ro). Die Tabellen werden aus dem Schema gelesen statt aufgezählt: eine später hinzugekommene Beziehung fällt so
# nicht durch. Ergebnis: Id -> "Tabelle: Anzahl, …" (nur Ids mit mindestens einer Zeile).
function Get-VocabularyReferences([int[]]$Ids) {
    if ($Ids.Count -eq 0) { return @{} }
    $py = @'
import json, sqlite3, sys
db, ids = sys.argv[1], [int(i) for i in sys.argv[2:]]
con = sqlite3.connect("file:" + db.replace("\\", "/") + "?mode=ro", uri=True)
tables = [r[0] for r in con.execute("SELECT name FROM sqlite_master WHERE type = 'table'")
          if any(c[1] == "VocabularyId" for c in con.execute(f'PRAGMA table_info("{r[0]}")'))]
out = {}
for i in ids:
    hits = [f"{t}: {n}" for t in tables for (n,) in con.execute(f'SELECT COUNT(*) FROM "{t}" WHERE VocabularyId = ?', (i,)) if n]
    if hits: out[str(i)] = ", ".join(hits)
print(json.dumps(out))
'@
    $json = & python -I -c $py (Resolve-Path $DbPath).Path @Ids
    if ($LASTEXITCODE -ne 0) { throw "Die Prüfung der Datenbank ist gescheitert – nichts gelöscht." }
    $refs = @{}
    ($json | ConvertFrom-Json).PSObject.Properties | ForEach-Object { $refs[[int]$_.Name] = $_.Value }
    return $refs
}

Connect-PuglingApi $BaseUrl $Pin

function Get-GermanStoreCount {
    @(Get-ApiList 'creator/vocabulary?sourceLanguage=de').Count
}

# --- Lesen ----------------------------------------------------------------------------------------------------------
$translations = @(Get-ApiList 'creator/exercises?type=Translation' | ForEach-Object { Invoke-Api GET "creator/exercises/$($_.id)" $null } |
    Where-Object { $_.config.sourceLang -eq 'de' })
$linked = @($translations | Where-Object { @($_.config.items | Where-Object { $null -ne $_.vocabularyId }).Count -gt 0 })
$vocabIds = @($linked | ForEach-Object { $_.config.items } | Where-Object { $null -ne $_.vocabularyId } | ForEach-Object { [int]$_.vocabularyId } |
    Sort-Object -Unique)
$germanBefore = Get-GermanStoreCount
Write-Host "Übersetzungen aus dem Deutschen: $($translations.Count), davon mit Speicher-Bindung: $($linked.Count); gebundene Einträge: $($vocabIds.Count)."
Write-Host "Einträge mit Quellsprache de im Speicher: $germanBefore."

$foreign = @($linked | Where-Object { -not $_.isOwn })
if ($foreign.Count -gt 0) { throw "Diese Übungen darf das Konto nicht schreiben: $(@($foreign.id) -join ', ') – nichts geändert." }

# Satzpaare (Satz + Zielsprache) aller Übersetzungen aus dem Deutschen: nur Einträge, die genau so ein Paar sind, kommen
# zum Löschen in Frage. Ein von Hand angelegter deutscher Eintrag bleibt also stehen, auch wenn er unbenutzt ist.
$sentences = [System.Collections.Generic.HashSet[string]]::new()
foreach ($e in $translations) { foreach ($i in $e.config.items) { $null = $sentences.Add("$($e.config.targetLang)|$($i.source)") } }

if ($linked.Count -gt 0 -or $germanBefore -gt 0) { Backup-RealDatabase $BaseUrl 'uebersetzungssaetze' }

# --- Bindungen lösen ------------------------------------------------------------------------------------------------
foreach ($e in $linked) {
    $items = @($e.config.items | ForEach-Object {
        [ordered]@{ source = $_.source; target = $_.target; alternatives = $_.alternatives; vocabularyId = $null; explanation = $_.explanation }
    })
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
    $saved = Invoke-Api PUT "creator/textbook-series/$($e.seriesId)/units/$($e.seriesUnitId)/translation/$($e.id)" $body
    if (@($saved.config.items | Where-Object { $null -ne $_.vocabularyId }).Count -gt 0) {
        throw "Übung $($e.id): der Server hat die Sätze wieder im Speicher verankert – er läuft ohne B-649. Erst den Heimnetz-Server mit dem neuen Stand starten."
    }
    if ($saved.config.items.Count -ne $e.config.items.Count) { throw "Übung $($e.id): Anzahl der Paare hat sich verändert." }
    for ($i = 0; $i -lt $e.config.items.Count; $i++) {
        if ($saved.config.items[$i].source -cne $e.config.items[$i].source -or $saved.config.items[$i].target -cne $e.config.items[$i].target) {
            throw "Übung $($e.id), Paar $($i + 1): Satz oder Lösung hat sich verändert."
        }
    }
    Write-Host "Übung $($e.id) ($($e.title)): $($e.config.items.Count) Paare ohne Speicher-Bindung."
}

# --- Einträge löschen -----------------------------------------------------------------------------------------------
# Kandidaten sind die Einträge mit Quellsprache de, die einem Satzpaar einer Übersetzung entsprechen – nicht nur die eben
# gelösten Ids: hat ein früherer Lauf die Bindungen schon gelöst und ist dann abgebrochen, kennt dieser Lauf sie sonst
# nicht mehr. Ein Eintrag mit globalem Tag oder mit irgendeiner Zeile, die auf ihn zeigt (Kind-Tags, Bildverknüpfung,
# Bildwahl, …), bleibt: das Löschen nähme sie per Cascade mit, und die Löschsperre des Servers zählt nur die Verwendung.
$deleted = 0
$kept = @()
$candidates = @(Get-ApiList 'creator/vocabulary?sourceLanguage=de')
$refs = Get-VocabularyReferences @($candidates | Where-Object { $sentences.Contains("$($_.targetLanguage)|$($_.word)") } | ForEach-Object { [int]$_.id })
foreach ($v in $candidates) {
    $id = $v.id
    if (-not $sentences.Contains("$($v.targetLanguage)|$($v.word)")) { $kept += "$id ($($v.word)): kein Satz einer Übersetzung"; continue }
    if (@($v.tags | ForEach-Object { $_ }).Count -gt 0) { $kept += "$id ($($v.word)): trägt Tags ($(@($v.tags) -join ', '))"; continue }
    if ($refs.ContainsKey([int]$id)) { $kept += "$id ($($v.word)): daran hängt noch $($refs[[int]$id])"; continue }
    # Invoke-RestMethod reicht ein JSON-Array als EIN Objekt weiter; erst die Pipe zählt es auf (leere Liste = 0).
    $usage = @(Invoke-Api GET "creator/vocabulary/$id/usage" $null | ForEach-Object { $_ })
    if ($usage.Count -gt 0) { $kept += "$id ($($v.word)): noch verwendet von Übung $(@($usage.exerciseId) -join ', ')"; continue }
    $null = Invoke-Api DELETE "creator/vocabulary/$id" $null
    $deleted++
}
Write-Host "Gelöscht: $deleted Einträge."
foreach ($k in $kept) { Write-Host "  bleibt: $k" }

# --- Nachprüfung ----------------------------------------------------------------------------------------------------
foreach ($e in $translations) {
    $after = Invoke-Api GET "creator/exercises/$($e.id)" $null
    if (@($after.config.items | Where-Object { $null -ne $_.vocabularyId }).Count -gt 0) { throw "Übung $($e.id): ein Paar trägt noch eine vocabularyId." }
}
$germanAfter = Get-GermanStoreCount
Write-Host "Fertig: Einträge mit Quellsprache de im Speicher vorher $germanBefore, jetzt $germanAfter."
if ($germanAfter -gt 0) { Write-Host "Die übrigen stehen oben unter 'bleibt' – bitte ansehen." }
