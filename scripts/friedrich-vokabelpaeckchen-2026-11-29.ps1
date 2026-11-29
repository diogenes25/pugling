#requires -Version 7
<#
.SYNOPSIS
    Einmal-Skript (2026-11-29): Friedrichs lange Unité-5-Wortlisten in Päckchen zu höchstens 10 Wörtern teilen.

.DESCRIPTION
    Friedrich fand 52 Wörter in einer Aufgabe zu viel; lieber fünf Aufgaben zu je zehn. Dieses Skript legt aus
    „Atelier A“ (29 Wörter) samt „Nachtrag“ (1 Wort) drei Päckchen zu je 10 und aus „Atelier B“ (20 Wörter) zwei
    Päckchen zu je 10 als neue Übungen an. „Découvertes“ hat schon genau 10 und bleibt, wie sie ist.

    Nichts Bestehendes wird verändert oder gelöscht:
    - Die großen Übungen (111, 112, 130, 131) und ihre Positionen in Plan 15 bleiben mitsamt dem Lernstand.
    - Die Päckchen übernehmen die Wörter samt `vocabularyId` aus den großen Übungen. Der Lernstand je Vokabel
      (Kasten, gesehen, richtig) hängt am Wort, nicht an der Übung, und geht also in den Päckchen weiter.
    - Die Päckchen kommen als Kür (keine Pflicht, kein Malus) an Plan 15. Friedrich kann sie wählen, wenn ihm die
      große Liste zu viel ist. Ob die großen Pflichten durch die Päckchen ersetzt werden, entscheidet der Vater.

    Idempotent: Eine Übung gleichen Titels in der Unit wird nicht noch einmal angelegt, eine Position nicht doppelt.
    Jede Päckchen-Übung läuft danach durch den Testmodus mit ihren eigenen Lösungen.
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
$planId = 15
$planTitle = 'Französisch: Unité 1 – Wörter mit Lernkarte'
$seriesId = 6   # Découvertes Série bleue 2
$unitNr = 5
$packSize = 10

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

# Der richtige Plan, und er läuft.
$plan = Invoke-Api GET "supervisor/study-plans/$planId" $null
if ($plan.childId -ne $childId -or $plan.title -ne $planTitle -or -not $plan.active) {
    throw "Plan $planId ist nicht Friedrichs aktiver Plan '$planTitle' – Abbruch, nichts geändert."
}

# Die großen Übungen der Unité 5 über ihre Titel finden.
$units = Invoke-Api GET "creator/textbook-series/$seriesId/units" $null
$unit = $units | Where-Object { $_.orderIndex -eq $unitNr } | Select-Object -First 1
if (-not $unit) { throw "Unité $unitNr nicht in der Reihe gefunden." }
$exercises = Invoke-Api GET "creator/exercises?seriesUnitId=$($unit.id)&take=500" $null
function Find-Exercise([string]$title) {
    $hit = @($exercises | Where-Object { $_.title -eq $title })
    if ($hit.Count -ne 1) { throw "Übung '$title' nicht eindeutig gefunden ($($hit.Count) Treffer)." }
    $hit[0]
}
function Get-Items($exercise) {
    # Invoke-RestMethod may hand a JSON array over as one nested element; flatten before sorting.
    $raw = Invoke-Api GET "creator/textbook-series/$seriesId/units/$($unit.id)/vocabulary/$($exercise.id)/items" $null
    $flat = foreach ($x in $raw) { foreach ($y in $x) { $y } }
    $flat | Sort-Object orderIndex
}

$atelierA = Find-Exercise 'Unité 5 · Wörter Atelier A – Die Fahrt nach Arcachon'
$nachtrag = Find-Exercise 'Unité 5 · Wörter Atelier A – Nachtrag'
$atelierB = Find-Exercise 'Unité 5 · Wörter Atelier B'

# Wörter der Quelle in ihrer Buchreihenfolge; der Nachtrag hängt hinter Atelier A.
$sources = @(
    @{ Label = 'Atelier A'; Items = @((Get-Items $atelierA) + (Get-Items $nachtrag)) },
    @{ Label = 'Atelier B'; Items = @(Get-Items $atelierB) }
)

# Päckchen schneiden: gleichmäßig, also 30 Wörter = 3 × 10 und 20 Wörter = 2 × 10; bei 29 wären es 10/10/9.
$packs = @()
foreach ($s in $sources) {
    $n = $s.Items.Count
    $count = [math]::Ceiling($n / $packSize)
    for ($i = 0; $i -lt $count; $i++) {
        $chunk = @($s.Items | Select-Object -Skip ($i * $packSize) -First $packSize)
        $packs += @{
            Title = "Unité $unitNr · Wörter $($s.Label) · Päckchen $($i + 1) von $count"
            Items = $chunk
            Description = "Päckchen $($i + 1) von $count aus der Wortliste $($s.Label), Unité $unitNr ($($chunk.Count) Wörter)."
        }
    }
}

# Nicht zweimal anlegen.
$have = @{}
foreach ($e in $exercises) { $have[$e.title] = $e }
$present = @((Invoke-Api GET "supervisor/study-plans/$planId/positions?pageSize=200" $null).exerciseId)

# Sicherung der echten Datenbank, bevor etwas geschrieben wird (nur am Heimnetz-Server).
if ($BaseUrl -match ':5200$') {
    $db = Join-Path $PSScriptRoot '..\backend\Pugling.Api\pugling.db'
    $backup = "$db.bak-vor-paeckchen-20261129"
    if (-not (Test-Path $backup)) { Copy-Item $db $backup }
    Write-Host "Sicherung: $backup"
}

$route = "creator/textbook-series/$seriesId/units/$($unit.id)/vocabulary"
$order = ($exercises | Measure-Object -Property orderIndex -Maximum).Maximum
$created = @()
Write-Host ''
Write-Host 'Päckchen:'
foreach ($p in $packs) {
    $order++
    if ($have.ContainsKey($p.Title)) {
        $ex = $have[$p.Title]
        Write-Host "  = $($p.Title) (schon da, Übung $($ex.id))"
    } else {
        $items = @($p.Items | ForEach-Object {
            @{ front = $_.front; back = $_.back; hint = $_.hint; vocabularyId = $_.vocabularyId; explanation = $_.explanation }
        })
        $body = @{
            title = $p.Title; orderIndex = $order; rewardPoints = $atelierA.rewardPoints
            description = $p.Description; grammarTopicIds = @()
            source = $atelierA.source; gradeMin = $atelierA.gradeMin; gradeMax = $atelierA.gradeMax
            schoolTypes = $atelierA.schoolTypes
            config = @{ direction = 'both'; sourceLang = 'fr'; targetLang = 'de'; items = $items }
        }
        $ex = Invoke-Api POST $route $body
        Write-Host "  + $($p.Title) -> Übung $($ex.id)  ($($items.Count) Wörter)"
    }
    $created += @{ Id = $ex.id; Title = $p.Title; Size = $p.Items.Count }
}

# Selbsttest: jede Päckchen-Übung im nebenwirkungsfreien Testmodus mit ihren eigenen Lösungen.
Write-Host ''
Write-Host 'Selbsttest (Testmodus):'
$failed = 0
foreach ($c in $created) {
    $pre = Invoke-Api GET "creator/exercises/$($c.Id)/preview" $null
    $stage = if ($pre.typed) { $pre.stage } else {
        ($pre.stages | Where-Object { (Invoke-Api GET "creator/exercises/$($c.Id)/preview?stage=$($_.value)" $null).typed } | Select-Object -First 1).value
    }
    $typed = $null -ne $stage
    $first = Invoke-Api POST "creator/exercises/$($c.Id)/preview/check" @{ answers = @(); stage = $stage }
    $answers = @($first.items | ForEach-Object {
        @{ itemIndex = $_.itemIndex; givenAnswer = $_.expected; wasKnown = $(if ($typed) { $null } else { $true }) }
    })
    $res = Invoke-Api POST "creator/exercises/$($c.Id)/preview/check" @{ answers = $answers; stage = $stage }
    if ($res.correct -ne $res.total) { $failed++ }
    Write-Host ("  {0,3} %  {1}/{2}  {3}" -f $res.scorePercent, $res.correct, $res.total, $c.Title)
}
if ($failed) { throw "$failed Päckchen bestehen den Selbsttest nicht – an Plan 15 wurde nichts gehängt." }

# Als Kür an Plan 15 hängen (keine Pflicht, kein Malus).
Write-Host ''
Write-Host "Plan ${planId}: $($plan.title)"
foreach ($c in $created) {
    if ($present -contains $c.Id) { Write-Host "  = $($c.Title) (hängt schon an Plan $planId)"; continue }
    $r = Invoke-Api POST "supervisor/study-plans/$planId/positions" @{
        exerciseId = $c.Id; cadence = 'None'; pointsGoalMet = 0; penaltyCoins = 0
    }
    Write-Host ("  {0,4}  Kür  Stufe {1}  {2}" -f $r.id, $r.stage, $r.exerciseTitle)
}
Write-Host ''
Write-Host 'Fertig. Bestehende Übungen, Positionen und der Lernstand sind unverändert.'
