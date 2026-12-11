---
tags: [typ/story, status/abgenommen, bereich/supervisor, rolle/supervisor]
aliases: []
nachgeschaut: "2026-12-11"
status: abgenommen
prio: P1
art: Defekt
groesse: M
wo: backend
migration: nein
vertragsbruch: nein
quelle: docs/pm-sitzung-2026-12-10.md
grund: ""
ersetzt_durch: []
wartet_auf: ""
---

# B-1635 · Vater-Startseite steht Sekunden lang auf „Lade…“ (`at-a-glance`)

## User Story

**Als** Vater **möchte ich**, dass meine Startseite je Kind Kurs, Hausaufgaben und Klassenarbeit sofort zeigt, **damit**
ich am Handy in einem Blick sehe, wie es steht, und nicht vor „Lade…“ warte.

## Ist-Stand am Code (gemessen 2026-12-10, DB-Kopie, warm, :5201)

| Abruf | allein | zwei gleichzeitig (wie der Seitenaufruf) |
|---|---|---|
| `supervisor/children/at-a-glance` | 1,8–2,5 s (kalt 5,1 s) | 10,6–19,3 s |
| `supervisor/children/daily-overview` | 0,15–0,16 s | 1,1–4,0 s |
| `supervisor/children/overview?from=…-03&to=…-09` (dieselben 7 Tage) | 1,7–2,2 s | – |
| `student/children/3/class-tests/6/readiness` | 0,03 s | – |

- `ChildrenGlanceService.BuildAsync` (`Services/Supervisor/ChildrenGlanceService.cs:18-30`) läuft je Kind nacheinander
  `DutyAsync` (`:32-43`), `HomeworkAsync` (`:45-61`), `ClassTestsAsync` (`:63-76`). Die Zeit steckt zu ~90 % in
  `DutyAsync`: Es ruft `ChildrenDashboardService.ChildDaysAsync` für sieben Tage (`ChildrenDashboardService.cs:111-140`).
  Das wiederum rechnet je Tag und Plan `PositionProgressService.ComputeDayAsync` (`PositionProgressService.cs:420-470`).
- `ComputeDayAsync` baut je Position den vollen Anzeigestand: `ItemsOfAsync` (`:448`), `DueItemIndicesAsync` (`:450`),
  `IsGoalMetInAsync` (`:451`), `OpenGoalProgressAsync` (`:452`), dazu Titel, Buchseiten und Wortringe. `ChildDaysAsync`
  braucht davon nur `GoalsTotal`, `GoalsMet`, `DutyDone` und `PointsAwarded` (`ChildrenDashboardService.cs:127-133`).
- Umfang an der Kopie: aktive oder im Fenster laufende Pläne je Kind 4/6/4, Positionen 57/120/63. Sieben Tage ergeben damit
  rund 1 700 Positionstage zu je mehreren Abfragen.
- Das Frontend lädt Tagesübersicht und Blick getrennt (`VaterDashboard.tsx:33-35`). „Lade…“ unter „Heute“ hängt an der
  Tagesübersicht (`:62`); sie wird nur langsam, weil der parallele Blick-Abruf den Server belegt. Im Dev-Betrieb
  (`StrictMode`) laufen beide Abrufe doppelt. Dieselbe Rechnung trägt auch der Verlauf (`TimelineAsync`, `:79-100`) und
  der Kind-Hub (`VaterKindUebersicht.tsx:26`).

## Die echte Lücke

Für eine Rückschau „verpasst ja/nein“ rechnet der Server den kompletten Anzeigestand jeder Position an jedem vergangenen
Tag. Die Kosten wachsen mit Tagen × Positionen × Kindern, und ein zweiter Abruf zur selben Zeit vervielfacht sie.

## Akzeptanzkriterien

1. `at-a-glance` antwortet an der DB-Kopie warm in **unter 1 s**, auch bei zwei gleichzeitigen Abrufen (Messung mit
   Befehl im Verlauf).
2. Die Zahlen bleiben gleich: Ampel, verpasste Tage und Ziele der sieben Tage sind für alle Kinder der Kopie vor und
   nach der Änderung identisch (Vergleich der JSON-Antworten).
3. Der Verlauf (`children/overview`) liefert für dieselben Tage dieselben Zahlen wie vorher.

## Offene Punkte

1. ~~**Weg:** (a) eine schlanke Tagesrechnung nur für Ziel und Pflicht, die dieselben Regeln nutzt (`CadenceOn`,
   `IsGoalMetInAsync`) und Anzeige-Felder auslässt, (b) fertige Tage zwischenspeichern (ein Nachtrag, B-1028, öffnet
   einen Tag wieder: der Speicher müsste dann verfallen), (c) nur das Frontend entlasten (Blick nachladen, Doppelabruf
   vermeiden)?~~ → Entscheidung 1
2. ~~**Ziel:** Gilt „unter 1 s warm“ als Schwelle?~~ → Entscheidung 2
3. ~~Gilt die Beschleunigung auch für den Verlauf (gleiche Funktion), oder bleibt dessen Umfang draußen?~~ → Entscheidung 2

## Entscheidungen

Grill-Runde mit dem Nutzer (Vater), 2026-12-10. Alle nach Empfehlung.

1. **Schlanke Tagesrechnung für die Rückschau.** `ChildDaysAsync` rechnet je Plan und Tag nur noch Zielzahl, erfüllte Ziele,
   Pflicht und vergebene Punkte, mit denselben Regeln wie die Tagessicht (`CadenceOn`, `IsGoalMetInAsync`, derselbe
   Positionsfilter wie `ComputeDayAsync:438`). Vorbild ist `DutyStateAsync` (`PositionProgressService.cs:737-748`), das die
   Serie schon so rechnet, aber beim ersten offenen Ziel abbricht. *Begründung:* Die Kosten stecken in den Anzeige-Feldern,
   nicht in der Regel; kein Speicher, der bei einem Nachtrag (B-1028) verfallen müsste. *Kosten:* ein zweiter Lesepfad
   neben `ComputeDayAsync`; die Gleichheit der beiden hält ein Test über dieselben Fälle (AK 2/3), nicht die Struktur.
   Verworfen: fertige Tage speichern (Verfall bei Nachtrag, ggf. Migration), nur Frontend (2 s je Abruf blieben).
2. **Schwelle unter 1 s warm an der DB-Kopie, auch bei zwei gleichzeitigen Abrufen; der Verlauf läuft über dieselbe Rechnung
   mit.** *Begründung:* gleiche Funktion, gleicher Gewinn, und die Gleichheit der Zahlen wird ohnehin für beide geprüft.
   *Kosten:* AK 3 prüft zusätzlich den Verlauf.

## Schätzung

- **Größe M**, **wo** backend, **keine Migration**, **kein Vertragsbruch** (Antworten bleiben gleich).
- **Risiken:** (1) Der schlanke Pfad weicht still von `ComputeDayAsync` ab, etwa beim Positionsfilter für beendete
  Nacharbeit (`HasDutyOn`, `:88-90`) oder bei „inaktiver Plan zählt nur, wenn genutzt“ (`ChildrenDashboardService.cs:130-132`).
  Gegenmittel: Filter als gemeinsamer Helfer, den beide rufen, und ein Gleichheitstest. (2) `PointsAwarded` ist eine eigene
  Abfrage je Plan und Tag (`:408-411`); sie bleibt nötig, kann aber für das Fenster einmal gruppiert geladen werden.
  (3) Messwerte schwanken unter Last: messen ohne parallelen Build oder Test (pm-loop Step 5).
- **Angriffsplan:** (1) Gleichheitstest zuerst: in `Pugling.Api.Tests` ein Fall mit Tages-, Wochen-, UntilDone-/beendeter
  Nacharbeit, inaktivem Plan, Sonntag und Pause, der `ChildDaysAsync` gegen die Werte aus `ComputeDayAsync` je Tag vergleicht
  (grün vor dem Umbau). (2) Positionsfilter aus `ComputeDayAsync:438` als Helfer herausziehen. (3) Schlanke Zählung
  `DayGoalsAsync(plan, positions, day, dutyDays)` neben `DutyStateAsync`; `ChildDaysAsync` nutzt sie, lädt Positionen je
  Plan einmal statt je Tag und `PointsAwarded` einmal fürs Fenster. (4) Messen an der Kopie.
- **Testweg:** Gleichheitstest (rot, wenn der Filter fehlt oder ein Ziel anders zählt: je Fall eine Mutante), bestehende
  `ChildrenGlance*`/`ChildrenOverview*`-Tests grün, volle Suite. Messung: `kopie-server.sh`, dann je dreimal
  `curl` einzeln und zu zweit parallel gegen `at-a-glance`; JSON-Vergleich von `at-a-glance` und
  `overview?from=…&to=…` vor/nach für alle Kinder der Kopie (AK 2/3). Rollengang: Vater-Startseite an der Kopie,
  Zeit bis die Blick-Zeilen stehen.

## Befund (Rollengang)

**Beobachtet** am 2026-12-10 an einer Kopie der echten DB (`kopie-server.sh`, :5201, drei Kinder): Der Block „Heute“ der
Vater-Startseite (`/vater`) zeigt nach dem Login 10–25 s lang nur „Lade…“. Gemessen mit `curl` gegen
`GET supervisor/children/at-a-glance`: warm **4,4–5,2 s**, im Server-Log beim Seitenaufruf neben den anderen
Startseiten-Abfragen **im Mittel 10,6 s** (7 Aufrufe, der erste 24,6 s). Die übrigen Abfragen derselben Seite brauchen warm
unter 0,5 s; `student/children/{id}/today` je Kind 0,13–0,21 s.

Der Vater („was er im UI nicht sieht, gibt es für ihn nicht“) öffnet die Seite am Handy und sieht nichts.


## Verlauf

- **2026-12-10** — angelegt (PM-Sitzung 2026-12-10, Rollengang Vater an der DB-Kopie).
- **2026-12-10** — ausformuliert: Zeit je Teil an der DB-Kopie gemessen (Tabelle oben); die Ursache liegt in der
  Sieben-Tage-Rückschau, nicht in Hausaufgaben oder Klassenarbeit.
- **2026-12-10** — gegrillt (Entscheidungen 1–2 mit dem Nutzer) und geschätzt (M, backend, keine Migration).
- **2026-12-10** — in Arbeit (Sprint 204). Gebaut: schlanke Tageszählung `PositionProgressService.DayGoalsAsync`
  (dieselben Regeln wie `ComputeDayAsync`: `InDayView`, `CadenceOn`, `IsGoalMetInAsync`), Positionen je Plan einmal
  geladen, Ziel-Punkte der Rückschau mit einer Abfrage (`PointsAwardedByDayAsync`); der heutige Teil des Blicks über
  `ChildrenDashboardService.GlanceDayAsync` mit demselben Planfilter (`ActiveAndRunning`) wie der Tag des Kindes.
  Tests `SchlankeTagesrechnungTests` (3 Fälle: Tagessicht je Plan×Tag×drei Kalender, Rückschau gegen Summe der
  Tagessichten, heutiger Blick gegen `ComputeChildDayAsync`).
  - **AK 2/3 an der DB-Kopie** (alter Stand fc155b13 auf :5202, neuer auf :5201, dieselbe Kopie): `at-a-glance`,
    `overview` 03.–09.12. je Tag und 01.11.–09.12. je Woche für alle Kinder **byte-gleich** (`gleich=True`, zweimal).
  - **AK 1 an der DB-Kopie, warm:** `at-a-glance` allein Median **0,81 s** (min 0,74, max 0,98; 12 Proben), zu zweit
    Median **0,86 s** (max 0,94; 5 Paare). Vorher am selben Rechner 6,2–7,8 s allein, 6,0–8,0 s zu zweit; Verlauf
    sechs Wochen 18–26 s → 1,5–1,7 s. Messungen unter fremder Last (paralleler Testlauf, Compiler) streuten bis 3 s
    und sind nicht gewertet.
  - Mutantenprobe (`mutant-probe.py`, gemessen an fc155b13 + Arbeitsbaum, 17:21):

    | Mutante | Stelle | erwartet | gemessen |
    |---|---|---|---|
    | M1 Tagessicht-Filter fehlt im schlanken Zählen | PositionProgressService.cs:778 | rot | rot (Schlanke_Zaehlung…) |
    | M2 freie Position zählt mit | PositionProgressService.cs:781 | rot | rot (Schlanke_Zaehlung…) |
    | M3 Punkte am falschen Tag | PositionProgressService.cs:798 | rot | rot (Rueckschau…) |
    | M4 Blick liest inaktive Pläne | ChildrenDashboardService.cs:59 | rot | rot (Heutiger_Blick…) |
    | M5 Blick-Pflicht schon bei einem Ziel erfüllt | ChildrenDashboardService.cs:68 | rot | rot (Heutiger_Blick…) |
    | M6 Rückschau ignoriert Punkte | ChildrenDashboardService.cs:163 | rot | rot (Rueckschau…) |

    Grundlinie nach dem Zurückspielen grün.
- **2026-12-10** — Review (`pugling-reviewer`): keine Blocker; Fund zur Serie (`DutyStateAsync` ohne `InDayView`) als
  B-1639 abgelegt. Commit 977fb82a. Nachmessung mit B-1636 an frischer Kopie ohne Fremdlast: `at-a-glance` allein
  Median **0,57 s** (max 0,69), zu zweit 0,60 s (max 0,64).
- **2026-12-10** — **abgenommen** (Rollengang Vater an der DB-Kopie, :5197 → :5201): die Startseite zeigt je Kind den
  Blick (Kurs, Hausaufgaben, Klassenarbeit) ohne sichtbares „Lade…“; Suite 3479/3479 grün (Release).
