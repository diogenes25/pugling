#requires -Version 7
<#
.SYNOPSIS
    Einmal-Skript (B-1551, 2026-12-06): Rechenwege für die Mathe-Übungen 142–145 (Lambacher Schweizer 9, Kapitel III).

.DESCRIPTION
    Friedrich gab am 4.12. auf der ersten Rechenaufgabe auf, weil sie ohne Einführung startete (B-1548). Seit B-1551 kann
    jede Rechenaufgabe einen Rechenweg tragen: das Kind sieht ihn beim ersten Kontakt auf einer Einführungskarte und nach
    einer falschen Antwort, im Test nie. Entscheidung 3 (Vater, 2026-12-06): Kapitel III wird nachgerüstet.

    1. Sichert die echte Datenbank (nur am Heimnetz-Server).
    2. Liest jede der vier Übungen und prüft, dass Typ, Anzahl und Wortlaut jeder Aufgabe genau dem Stand entsprechen, für
       den die Rechenwege geschrieben sind. Weicht eine ab, bricht das Skript ab, bevor es etwas schreibt.
    3. Schreibt je Aufgabe den Rechenweg per PUT (Vollersatz: alle übrigen Felder kommen unverändert aus dem GET zurück).
       Aufgabe, Lösung und Toleranz bleiben, wie sie sind; ein schon gesetzter gleicher Rechenweg wird übersprungen.
    4. Liest zurück und prüft, dass jede Aufgabe ihren Rechenweg trägt (AK 8).

    Gelöscht wird nichts; Lernstand und Pläne bleiben unberührt (die Aufgaben behalten Reihenfolge und Anzahl).
    Voraussetzung: der Heimnetz-Server läuft mit einem Stand, der B-1551 enthält – sonst lehnt der Server `steps` als
    unbekanntes Feld ab (400 unknown_field) und das Skript bricht ohne Änderung ab.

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

$seriesId = 9
$unitId = 31

# Je Übung: Aufgabe (zur Prüfung, wortgleich mit der DB) und Rechenweg, ein Schritt je Zeile. Alle Ergebnisse von Hand
# nachgerechnet; die letzte Zeile endet jeweils mit der Lösung, die in der Übung steht.
$steps = [ordered]@{
    '142' = @(
        ,@('f(x) = 3x². Berechne f(2).', 'x = 2 einsetzen: f(2) = 3 · 2²', 'Erst das Quadrat: 2² = 4', '3 · 4 = 12')
        ,@('f(x) = 3x². Berechne f(−2).', 'x = −2 einsetzen: f(−2) = 3 · (−2)²', 'Das Quadrat einer negativen Zahl ist positiv: (−2)² = 4', '3 · 4 = 12')
        ,@('f(x) = −2x². Berechne f(3).', 'x = 3 einsetzen: f(3) = −2 · 3²', '3² = 9', '−2 · 9 = −18')
        ,@('f(x) = 0,5x². Berechne f(4).', 'x = 4 einsetzen: f(4) = 0,5 · 4²', '4² = 16', '0,5 · 16 = 8')
        ,@('f(x) = 0,25x². Berechne f(−6).', 'x = −6 einsetzen: f(−6) = 0,25 · (−6)²', '(−6)² = 36', '0,25 · 36 = 9')
        ,@('f(x) = −x². Berechne f(5).', 'x = 5 einsetzen: f(5) = −5²', 'Das Minus steht vor dem Quadrat: −(5²) = −(25)', 'f(5) = −25')
        ,@('f(x) = −3x². Berechne f(−2).', 'x = −2 einsetzen: f(−2) = −3 · (−2)²', '(−2)² = 4', '−3 · 4 = −12')
        ,@('Bei f(x) = ax² wird der x-Wert verdreifacht. Mit welcher Zahl wird der Funktionswert multipliziert?', 'Statt x steht 3x: f(3x) = a · (3x)²', '(3x)² = 3² · x² = 9x²', 'f(3x) = 9 · ax² = 9 · f(x), also mal 9')
        ,@('Bei f(x) = ax² wird der x-Wert verfünffacht. Mit welcher Zahl wird der Funktionswert multipliziert?', 'Statt x steht 5x: f(5x) = a · (5x)²', '(5x)² = 5² · x² = 25x²', 'f(5x) = 25 · ax² = 25 · f(x), also mal 25')
        ,@('Die Parabel von f(x) = ax² geht durch P(2|20). Wie groß ist a?', 'P einsetzen (x = 2, y = 20): 20 = a · 2²', '20 = 4a', 'a = 20 : 4 = 5')
        ,@('Die Parabel von f(x) = ax² geht durch P(3|−18). Wie groß ist a?', 'P einsetzen (x = 3, y = −18): −18 = a · 3²', '−18 = 9a', 'a = −18 : 9 = −2')
        ,@('f(x) = 2x². Für welches positive x ist f(x) = 50?', '2x² = 50', 'Durch 2 teilen: x² = 25', 'Wurzel ziehen: x = 5 (oder −5, gefragt ist das positive)')
    )
    '143' = @(
        ,@('f(x) = (x − 3)² + 5. Wie lautet die x-Koordinate des Scheitelpunkts?', 'Scheitelpunktform f(x) = (x − d)² + e hat den Scheitelpunkt S(d|e)', 'Hier: d = 3 und e = 5, also S(3|5)', 'x-Koordinate: 3')
        ,@('f(x) = (x − 3)² + 5. Wie lautet die y-Koordinate des Scheitelpunkts?', 'Scheitelpunktform f(x) = (x − d)² + e hat den Scheitelpunkt S(d|e)', 'Hier: d = 3 und e = 5, also S(3|5)', 'y-Koordinate: 5')
        ,@('f(x) = (x + 4)² − 1. Wie lautet die x-Koordinate des Scheitelpunkts?', 'Plus in der Klammer heißt: (x + 4) = (x − (−4)), also d = −4', 'e = −1, also S(−4|−1)', 'x-Koordinate: −4')
        ,@('f(x) = (x + 4)² − 1. Wie lautet die y-Koordinate des Scheitelpunkts?', '(x + 4) = (x − (−4)), also d = −4', 'Die Zahl hinter der Klammer ist e = −1, also S(−4|−1)', 'y-Koordinate: −1')
        ,@('f(x) = −2(x − 1)² + 7. Wie groß ist der Streckfaktor a?', 'Form: f(x) = a(x − d)² + e', 'a ist die Zahl vor der Klammer', 'a = −2')
        ,@('f(x) = x² − 6. Wie lautet die y-Koordinate des Scheitelpunkts?', 'Ohne Klammer ist d = 0: f(x) = (x − 0)² − 6', 'Also S(0|−6)', 'y-Koordinate: −6')
        ,@('Die Normalparabel wird um 5 nach rechts verschoben: f(x) = (x − d)². Wie groß ist d?', 'Nach rechts um 5 heißt: der Scheitelpunkt wandert von (0|0) nach (5|0)', 'Dann ist f(x) = (x − 5)²', 'd = 5')
        ,@('Die Normalparabel wird um 2 nach links und um 3 nach oben verschoben: f(x) = (x − d)² + e. Wie groß ist d?', 'Nach links um 2: Scheitelpunkt bei x = −2', 'f(x) = (x − (−2))² + 3 = (x + 2)² + 3', 'd = −2')
        ,@('Die Normalparabel wird um 2 nach links und um 3 nach oben verschoben: f(x) = (x − d)² + e. Wie groß ist e?', 'Nach oben um 3: Scheitelpunkt bei y = 3', 'f(x) = (x + 2)² + 3', 'e = 3')
        ,@('Eine verschobene Normalparabel hat den Scheitelpunkt S(1|5). Wie lautet die y-Koordinate von P(3|?)', 'Mit S(1|5): f(x) = (x − 1)² + 5', 'x = 3 einsetzen: f(3) = (3 − 1)² + 5', '2² + 5 = 4 + 5 = 9')
        ,@('Eine verschobene Normalparabel hat den Scheitelpunkt S(−2|−4). Wie lautet die y-Koordinate von P(1|?)', 'Mit S(−2|−4): f(x) = (x + 2)² − 4', 'x = 1 einsetzen: f(1) = (1 + 2)² − 4', '3² − 4 = 9 − 4 = 5')
        ,@('f(x) = 2(x − 1)² − 3. Berechne f(3).', 'x = 3 einsetzen: f(3) = 2 · (3 − 1)² − 3', 'Erst die Klammer: 3 − 1 = 2, dann 2² = 4', '2 · 4 − 3 = 8 − 3 = 5')
        ,@('f(x) = −(x + 2)² + 6. Berechne f(1).', 'x = 1 einsetzen: f(1) = −(1 + 2)² + 6', 'Erst die Klammer: 1 + 2 = 3, dann 3² = 9', '−9 + 6 = −3')
    )
    '144' = @(
        ,@('Schreibe f(x) = (x − 3)² + 1 in Normalform f(x) = x² + bx + c. Wie groß ist b?', '2. binomische Formel: (x − 3)² = x² − 6x + 9', 'f(x) = x² − 6x + 9 + 1 = x² − 6x + 10', 'b = −6')
        ,@('Schreibe f(x) = (x − 3)² + 1 in Normalform f(x) = x² + bx + c. Wie groß ist c?', '2. binomische Formel: (x − 3)² = x² − 6x + 9', 'f(x) = x² − 6x + 9 + 1 = x² − 6x + 10', 'c = 10')
        ,@('Schreibe f(x) = 2(x + 1)² − 5 in Normalform f(x) = ax² + bx + c. Wie groß ist b?', '1. binomische Formel: (x + 1)² = x² + 2x + 1', 'Mal 2: 2x² + 4x + 2', 'Minus 5: f(x) = 2x² + 4x − 3, also b = 4')
        ,@('Schreibe f(x) = 2(x + 1)² − 5 in Normalform f(x) = ax² + bx + c. Wie groß ist c?', '1. binomische Formel: (x + 1)² = x² + 2x + 1', 'Mal 2: 2x² + 4x + 2', 'Minus 5: f(x) = 2x² + 4x − 3, also c = −3')
        ,@('f(x) = 3x² − 2x + 7. Bei welchem y-Wert schneidet der Graph die y-Achse?', 'Auf der y-Achse ist x = 0', 'f(0) = 3 · 0² − 2 · 0 + 7', 'f(0) = 7')
        ,@('Welche Zahl ergänzt x² − 10x + ☐ zu einer binomischen Formel?', 'Die Zahl vor x halbieren: 10 : 2 = 5', 'Quadrieren: 5² = 25', 'x² − 10x + 25 = (x − 5)², also 25')
        ,@('Welche Zahl ergänzt x² + 12x + ☐ zu einer binomischen Formel?', 'Die Zahl vor x halbieren: 12 : 2 = 6', 'Quadrieren: 6² = 36', 'x² + 12x + 36 = (x + 6)², also 36')
        ,@('f(x) = x² − 6x + 11. Wie lautet die x-Koordinate des Scheitelpunkts?', 'Quadratisch ergänzen: 6 : 2 = 3, 3² = 9', 'f(x) = x² − 6x + 9 − 9 + 11 = (x − 3)² + 2', 'S(3|2), x-Koordinate: 3')
        ,@('f(x) = x² − 6x + 11. Wie lautet die y-Koordinate des Scheitelpunkts?', 'Quadratisch ergänzen: 6 : 2 = 3, 3² = 9', 'f(x) = x² − 6x + 9 − 9 + 11 = (x − 3)² + 2', 'S(3|2), y-Koordinate: 2')
        ,@('f(x) = x² + 8x + 10. Wie lautet die x-Koordinate des Scheitelpunkts?', 'Quadratisch ergänzen: 8 : 2 = 4, 4² = 16', 'f(x) = x² + 8x + 16 − 16 + 10 = (x + 4)² − 6', 'S(−4|−6), x-Koordinate: −4')
        ,@('f(x) = x² + 8x + 10. Wie lautet die y-Koordinate des Scheitelpunkts?', 'Quadratisch ergänzen: 8 : 2 = 4, 4² = 16', 'f(x) = x² + 8x + 16 − 16 + 10 = (x + 4)² − 6', 'S(−4|−6), y-Koordinate: −6')
        ,@('f(x) = 2x² − 8x + 3. Wie lautet die y-Koordinate des Scheitelpunkts?', 'Die 2 ausklammern: f(x) = 2(x² − 4x) + 3', 'Ergänzen: 2(x² − 4x + 4 − 4) + 3 = 2(x − 2)² − 8 + 3', 'f(x) = 2(x − 2)² − 5, also S(2|−5), y-Koordinate: −5')
        ,@('f(x) = −x² + 4x + 1. Wie groß ist der größte Funktionswert?', 'Das Minus ausklammern: f(x) = −(x² − 4x) + 1', 'Ergänzen: −(x² − 4x + 4 − 4) + 1 = −(x − 2)² + 4 + 1', 'f(x) = −(x − 2)² + 5: nach unten geöffnet, der Scheitelpunkt S(2|5) ist der höchste Punkt, also 5')
    )
    '145' = @(
        ,@('Eine Parabel hat den Scheitelpunkt S(2|−4) und geht durch P(4|4): f(x) = a(x − 2)² − 4. Wie groß ist a?', 'P einsetzen (x = 4, y = 4): 4 = a · (4 − 2)² − 4', '4 = 4a − 4, plus 4: 8 = 4a', 'a = 8 : 4 = 2')
        ,@('Eine Parabel hat den Scheitelpunkt S(0|5) und geht durch P(2|−3): f(x) = ax² + 5. Wie groß ist a?', 'P einsetzen (x = 2, y = −3): −3 = a · 2² + 5', '−3 = 4a + 5, minus 5: −8 = 4a', 'a = −8 : 4 = −2')
        ,@('Eine Parabel hat den Scheitelpunkt S(−1|3) und geht durch P(1|15). Wie groß ist der Streckfaktor a?', 'Mit S(−1|3): f(x) = a(x + 1)² + 3', 'P einsetzen: 15 = a · (1 + 1)² + 3 = 4a + 3', 'Minus 3: 12 = 4a, also a = 3')
        ,@('Eine Parabel hat den Scheitelpunkt S(3|1) und geht durch P(5|−7). Wie groß ist der Streckfaktor a?', 'Mit S(3|1): f(x) = a(x − 3)² + 1', 'P einsetzen: −7 = a · (5 − 3)² + 1 = 4a + 1', 'Minus 1: −8 = 4a, also a = −2')
        ,@('Eine verschobene Normalparabel hat den Scheitelpunkt S(4|−2). In Normalform f(x) = x² + bx + c: Wie groß ist b?', 'Scheitelpunktform: f(x) = (x − 4)² − 2', '(x − 4)² = x² − 8x + 16, also f(x) = x² − 8x + 16 − 2 = x² − 8x + 14', 'b = −8')
        ,@('Eine verschobene Normalparabel hat den Scheitelpunkt S(4|−2). In Normalform f(x) = x² + bx + c: Wie groß ist c?', 'Scheitelpunktform: f(x) = (x − 4)² − 2', '(x − 4)² = x² − 8x + 16, also f(x) = x² − 8x + 16 − 2 = x² − 8x + 14', 'c = 14')
        ,@('f(x) = ax² + bx + c schneidet die y-Achse bei 2 und geht durch P(1|5) und Q(−1|3). Wie groß ist c?', 'Auf der y-Achse ist x = 0: f(0) = a · 0 + b · 0 + c = c', 'Der Graph schneidet die y-Achse bei 2', 'c = 2')
        ,@('f(x) = ax² + bx + c schneidet die y-Achse bei 2 und geht durch P(1|5) und Q(−1|3). Wie groß ist a?', 'c = 2 (y-Achsenabschnitt)', 'P einsetzen: a + b + 2 = 5, also a + b = 3; Q einsetzen: a − b + 2 = 3, also a − b = 1', 'Beide Gleichungen addieren: 2a = 4, also a = 2')
        ,@('f(x) = ax² + bx + c schneidet die y-Achse bei 2 und geht durch P(1|5) und Q(−1|3). Wie groß ist b?', 'c = 2 (y-Achsenabschnitt)', 'P einsetzen: a + b = 3; Q einsetzen: a − b = 1; addiert: 2a = 4, a = 2', 'b = 3 − a = 3 − 2 = 1')
        ,@('Eine Parabel f(x) = ax² + bx + c geht durch (0|−1), (1|2) und (2|9). Wie groß ist a?', '(0|−1) einsetzen: c = −1', '(1|2): a + b − 1 = 2, also a + b = 3; (2|9): 4a + 2b − 1 = 9, also 2a + b = 5', 'Erste Gleichung von der zweiten abziehen: a = 5 − 3 = 2')
        ,@('Eine Parabel f(x) = ax² + bx + c geht durch (0|−1), (1|2) und (2|9). Wie groß ist b?', '(0|−1) einsetzen: c = −1', '(1|2): a + b = 3; (2|9): 2a + b = 5; abgezogen: a = 2', 'b = 3 − a = 3 − 2 = 1')
        ,@('Ein parabelförmiger Bogen ist 4 m hoch und am Boden 4 m breit. Mit S(0|4) gilt f(x) = ax² + 4. Wie groß ist a?', '4 m breit, Mitte bei x = 0: die Fußpunkte liegen bei x = −2 und x = 2, also f(2) = 0', 'Einsetzen: 0 = a · 2² + 4 = 4a + 4', 'Minus 4: −4 = 4a, also a = −1')
    )
}

Connect-PuglingApi $BaseUrl $Pin

# --- Vorprüfung: alles lesen und vergleichen, bevor irgendetwas geschrieben wird -------------------------------------
$loaded = @{}
foreach ($id in $steps.Keys) {
    $e = Invoke-Api GET "creator/exercises/$id" $null
    if ($e.type -ne 'Arithmetic' -or $e.seriesUnitId -ne $unitId) { throw "Übung $id ist nicht die Rechenaufgabe aus Unit $unitId – nichts geändert." }
    $problems = @($e.config.problems)
    $wanted = $steps[$id]
    if ($problems.Count -ne $wanted.Count) { throw "Übung $id hat $($problems.Count) Aufgaben, erwartet $($wanted.Count) – nichts geändert." }
    for ($i = 0; $i -lt $wanted.Count; $i++) {
        if ($problems[$i].prompt -cne $wanted[$i][0]) {
            throw "Übung $id, Aufgabe $($i + 1) lautet anders als erwartet:`n  DB:     $($problems[$i].prompt)`n  Skript: $($wanted[$i][0])`nNichts geändert."
        }
        if ($wanted[$i].Count -lt 2) { throw "Übung $id, Aufgabe $($i + 1): kein Rechenweg im Skript." }
    }
    $loaded[$id] = $e
}
Write-Host "Vorprüfung ok: $($steps.Count) Übungen, $(($steps.Values | ForEach-Object { $_.Count } | Measure-Object -Sum).Sum) Aufgaben."

Backup-RealDatabase $BaseUrl 'rechenweg-kapitel3'

# --- Schreiben ------------------------------------------------------------------------------------------------------
foreach ($id in $steps.Keys) {
    $e = $loaded[$id]
    $wanted = $steps[$id]
    $problems = @()
    $changed = 0
    for ($i = 0; $i -lt $wanted.Count; $i++) {
        $p = $e.config.problems[$i]
        $text = ($wanted[$i] | Select-Object -Skip 1) -join "`n"
        if ($p.steps -cne $text) { $changed++ }
        $problems += [ordered]@{ prompt = $p.prompt; answer = $p.answer; tolerance = $p.tolerance; steps = $text }
    }
    if ($changed -eq 0) { Write-Host "Übung ${id}: alle Rechenwege schon gesetzt."; continue }

    # Vollersatz: jedes Feld des Payloads aus dem gelesenen Stand, nur die Config mit Rechenwegen.
    $body = [ordered]@{
        title = $e.title; orderIndex = $e.orderIndex; rewardPoints = $e.rewardPoints
        config = @{ problems = $problems }
        suggestedBonus = $e.suggestedBonus; gradeMin = $e.gradeMin; gradeMax = $e.gradeMax; schoolTypes = $e.schoolTypes
        source = $e.source; categoryId = $e.categoryId; description = $e.description
        defaultUseLeitner = $e.defaultUseLeitner; defaultRequireTypedTest = $e.defaultRequireTypedTest
        defaultStage = $e.defaultStage; defaultItemCount = $e.defaultItemCount; executePublic = $e.executePublic
        interestTagIds = @($e.interestTagIds); grammarTopicIds = @($e.grammarTopicIds)
        bookPages = $e.bookPages; buildLevel = $e.buildLevel; buildTargetExerciseId = $e.buildTargetExerciseId
    }
    $null = Invoke-Api PUT "creator/textbook-series/$seriesId/units/$unitId/arithmetic/$id" $body
    Write-Host "Übung ${id}: $changed Rechenwege geschrieben."
}

# --- Nachprüfung (AK 8) ---------------------------------------------------------------------------------------------
foreach ($id in $steps.Keys) {
    $after = Invoke-Api GET "creator/exercises/$id" $null
    $before = $loaded[$id]
    for ($i = 0; $i -lt $steps[$id].Count; $i++) {
        $p = $after.config.problems[$i]
        $q = $before.config.problems[$i]
        $text = ($steps[$id][$i] | Select-Object -Skip 1) -join "`n"
        if ($p.steps -cne $text) { throw "Übung $id, Aufgabe $($i + 1): Rechenweg fehlt nach dem Schreiben." }
        if ($p.prompt -cne $q.prompt -or $p.answer -ne $q.answer -or $p.tolerance -ne $q.tolerance) {
            throw "Übung $id, Aufgabe $($i + 1): Aufgabe oder Lösung hat sich verändert."
        }
    }
    if ($after.title -ne $before.title -or $after.executePublic -ne $before.executePublic -or $after.bookPages -ne $before.bookPages) {
        throw "Übung ${id}: Metadaten haben sich verändert."
    }
}
Write-Host 'Fertig: Kapitel III trägt je Aufgabe einen Rechenweg.'
