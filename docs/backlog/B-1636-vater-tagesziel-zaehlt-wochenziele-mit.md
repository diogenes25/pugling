---
tags: [typ/story, status/abgenommen, bereich/supervisor, rolle/supervisor]
aliases: []
nachgeschaut: "2026-12-11"
status: abgenommen
prio: P2
art: Defekt
groesse: M
wo: beides
migration: nein
vertragsbruch: nein
quelle: docs/pm-sitzung-2026-12-10.md
grund: ""
ersetzt_durch: []
wartet_auf: ""
---

# B-1636 · Vater-Startseite: „Tagesziel 0 von 15“ zählt die Wochenziele mit

## User Story

**Als** Vater **möchte ich** auf meiner Startseite für heute dieselben Zielzahlen sehen wie mein Sohn in seiner App,
**damit** ich nicht rätseln muss, welche Zahl stimmt, und die Tageslast richtig einschätze.

## Ist-Stand am Code

- Vater: `VaterDashboard.tsx:187` schreibt `Tagesziel ${c.goalsMet} von ${c.goalsTotal}`; die Pille daneben sagt bei
  `goalsTotal === 0` „kein Tagesziel“ (`:156`). Die Zahl kommt aus `ChildDay.GoalsTotal`/`GoalsMet`
  (`Pugling.Contracts/Supervisor/GoalDtos.cs:43`), gefüllt aus `ComputeChildDayAsync` (`ChildrenDashboardService.cs:30-37`):
  alle Ziele aller aktiven Pläne des Tages, Tages- **und** Wochenziele.
- Sohn: `SohnHome.tsx:105` zählt im Client mit `zielZaehler(today.positions)` (`:449-455`): „heute“ = `Daily` oder
  `UntilDone` (`pfad.ts:36`), „Woche“ = `Weekly`. Der Server hat dieselbe Positionsliste (`ChildDayRollup.Positions`,
  `ChildDayRollup.cs:33`), liefert aber nur die Belohnungsziele (`RewardGoalsTotal`, B-612) und keine Aufteilung.
- An der Kopie für Friedrich: Server `goalsTotal` 15, Sohn 11 + 4, `rewardGoalsTotal` 11.

## Die echte Lücke

Vater und Sohn zählen dieselben Ziele nach zwei verschiedenen Regeln: die eine im Server, die andere im Client des Sohns.
Der Vater sieht die Summe unter dem Namen „Tagesziel“.

## Akzeptanzkriterien

1. Für ein Kind mit Tages- und Wochenzielen zeigt die Vater-Startseite „heute n/m“ und „Woche n/m“ mit denselben Zahlen,
   die die Sohn-App für denselben Tag zeigt.
2. Ein Kind nur mit Wochenzielen trägt nicht die Pille „kein Tagesziel“, sondern zeigt seine Wochenziele.
3. Ein Kind ohne jedes Ziel zeigt weiter „kein Tagesziel“.
4. Die Sohn-App zeigt „Ziele heute“ und „Ziele diese Woche“ aus den Serverfeldern; dieselben Zahlen wie vorher
   (Friedrich an der Kopie: 0 / 11 und 0 / 4).

## Offene Punkte

1. ~~**Anzeige:** „heute n/m · Woche n/m“ wie beim Sohn, oder nur die Tagesziele?~~ → Entscheidung 1
2. ~~**Wo die Regel lebt:** Liefert der Server die Aufteilung (neue Felder in `ChildDay`), und liest die Sohn-App sie
   künftig auch von dort statt `zielZaehler`? Oder bekommt nur der Vater die Felder, und der Sohn bleibt, wie er ist?~~ → Entscheidung 2
3. ~~Pille „✓ Tagesziel geschafft“ hängt an `dutyDone` (alle Ziele, auch Woche): bleibt der Name, oder heißt sie dann
   „✓ Pflicht geschafft“?~~ → Entscheidung 1

## Entscheidungen

Grill-Runde mit dem Nutzer (Vater), 2026-12-10. Alle nach Empfehlung.

1. **Der Vater sieht je Kind „heute n/m · Woche n/m“ wie die Sohn-App**; ein Kind nur mit Wochenzielen zeigt seine Woche
   statt der Pille „kein Tagesziel“, ein Kind ganz ohne Ziel weiter „kein Tagesziel“. Die Pille „✓ Tagesziel geschafft“
   behält ihren Namen. *Begründung:* dieselbe Zahl unter demselben Wort auf beiden Seiten. *Kosten:* die Zeile wird
   länger; am Handy (375 px) muss sie umbrechen dürfen.
2. **Die Regel lebt im Server, und beide Seiten lesen dort.** `ChildDayRollup` liefert die Aufteilung (heute = `Daily` oder
   `UntilDone`, Woche = `Weekly`, wie `pfad.ts:36`), additiv in `ChildDay` und `TodayResponse`; `zielZaehler`
   (`SohnHome.tsx:449-455`) entfällt. Vorbild B-612 (Belohnungsziele). *Begründung:* zwei Zählregeln für dieselbe Zahl
   sind der Ursprung dieses Defekts. *Kosten:* vier additive Vertragsfelder je DTO, `Pugling.Client`, `contract.ts`, ein
   Doku-Capture-Diff. **Zurückgestellt:** `fachStand` (`tagessicht.ts:52`) zählt je Fach weiter im Client mit
   `istTagespflicht`; eine Aufteilung je Fach im Vertrag wäre eine eigene Story.

## Schätzung

- **Größe M**, **wo** beides, **keine Migration**, **kein Vertragsbruch** (nur neue Felder).
- **Risiken:** (1) `GoalsTotal` zählt Ziele aktiver Pläne (`ComputeChildDayAsync`), die Aufteilung muss dieselbe Menge
  aufteilen: heute + Woche = `GoalsTotal`, sonst liegen Vater und Kind wieder auseinander. (2) `DocsCaptureTests`
  überschreibt `docs/api-examples`: Diff ansehen. (3) Unbekannte Felder werden abgelehnt: betrifft nur Requests, nicht
  diese Antworten.
- **Angriffsplan:** (1) Backend: Integrationstest rot (Kind mit 2 Tages-, 1 UntilDone-, 1 Wochenziel, eines erfüllt:
  `dailyGoalsTotal` 3, `weeklyGoalsTotal` 1 in `daily-overview` und `today`), dann Felder in `ChildDayRollup`
  (`DailyGoalsTotal/Met`, `WeeklyGoalsTotal/Met`) aus derselben Positionsliste, durchgereicht in `ChildDay` und
  `TodayResponse`; Client-Methode unverändert (Typen aus dem Vertrag). (2) Frontend: `gen:contract`, `VaterDashboard.tsx`
  `:156`/`:187` auf die neuen Felder, `SohnHome.tsx:105` liest den Server, `zielZaehler` und seine Tests entfallen.
  (3) Vitest je Fall aus AK 1–3 (Vater) und AK 4 (Sohn).
- **Testweg:** Integrationstest (Mutante: `UntilDone` nicht als heute zählen → rot; Wochenziel als heute → rot), Vitest
  `VaterDashboard.test.tsx` (nur Woche → keine Pille „kein Tagesziel“), `SohnHome`-Test auf Serverfelder, volle Suite,
  E2E-Specs der Vater-Startseite und der Sohn-Startseite. Rollengang: Vater- und Sohn-Startseite an der DB-Kopie für
  Friedrich nebeneinander, Zahlen gleich.

## Befund (Rollengang)

**Beobachtet** am 2026-12-10 an der DB-Kopie: Für Friedrich steht auf der Vater-Startseite „Tagesziel 0 von 15“, in
seiner Sohn-App zur selben Zeit „Ziele heute 0 / 11“ und „Ziele diese Woche 0 / 4“. Theodor: Vater „0 von 15“.

Ursache: `VaterDashboard.tsx:187` beschriftet `goalsTotal` aus `supervisor/children/daily-overview` als „Tagesziel“.
`goalsTotal` zählt aber alle Ziele des Tages, auch die Wochenziele (`student/children/3/today`: `goalsTotal` 15,
`rewardGoalsTotal` 11, `rewardCadence` Daily). Vater und Sohn sehen damit für denselben Tag verschiedene Zahlen, und
der Vater hält die Tageslast für größer, als sie ist. Dieselbe Klasse Fehler hat B-612 für die Sohn-Startseite behoben
(der Server liefert die Zahl, der Client rechnet nicht).


## Verlauf

- **2026-12-10** — angelegt (PM-Sitzung 2026-12-10, Rollengang Vater/Sohn an der DB-Kopie).
- **2026-12-10** — ausformuliert (Ist-Stand am Code, offene Punkte für den Vater).
- **2026-12-10** — gegrillt (Entscheidungen 1–2 mit dem Nutzer) und geschätzt (M, beides, keine Migration).
- **2026-12-10** — in Arbeit (Sprint 204). Gebaut: `ChildDayRollup` zählt heute (`IsDailyDuty`: täglich und „bis
  erledigt“) und Woche getrennt aus derselben Positionsliste wie `GoalsTotal`; additiv in `ChildDay`
  (`daily-overview`) und `TodayResponse` (`dailyGoalsTotal/-Met`, `weeklyGoalsTotal/-Met`). Sohn-Startseite liest die
  Felder statt `zielZaehler` (entfernt); Vater-Zeile „Ziele heute n/m · Woche n/m“ (`zieleText`), leerer Teil fällt weg,
  ohne Ziel „Ziele –“; Pille „kein Tagesziel“ hängt weiter an `goalsTotal`.
  - Tests: `ZieleHeuteUndWocheTests` (rot vor dem Bau: Felder fehlten, `KeyNotFoundException`; danach 2/2 grün),
    Vitest `tagessichtWeg` (AK 4, Serverzahlen gegen widersprechende Positionen), `VaterDashboard` (AK 1–3).
  - Mutantenprobe (`mutant-probe.py`, an 977fb82a + Arbeitsbaum):

    | Mutante | Stelle | erwartet | gemessen |
    |---|---|---|---|
    | M7 „bis erledigt“ zählt nicht als heute | PositionProgressService.cs:678 | rot | rot |
    | M8 Wochenziel zählt als heute | PositionProgressService.cs:678 | rot | rot |
    | M9 Vater-Zeile vertauscht heute und Woche | ChildrenDashboardService.cs:36 | rot | rot |
    | M10 Pille hängt an Tageszielen | VaterDashboard.tsx:168 | rot | rot |
    | M11 Vater-Zeile verschweigt die Woche | VaterDashboard.tsx:154 | rot | rot |
    | M12 Vater nennt leeres „heute 0/0“ | VaterDashboard.tsx:153 | rot | rot |
    | M13 Sohn zählt heute selbst | SohnHome.tsx:106 | rot | rot |

    Grundlinie nach dem Zurückspielen grün.
- **2026-12-10** — Reviews (`pugling-reviewer`, `frontend-reviewer`): keine Blocker. Übernommen: Woche als Gegenstück
  zu heute hergeleitet (Summe stimmt per Konstruktion), zweiter Test prüft ein erfülltes Wochenziel (0,0,1,1,1),
  `zieleText`-Doku vor `HeuteKind`, Kommentar an `fachStand` (letzte Kopie der Regel im Client). Fund Kind-Hub
  („Tagesziel heute“ aus `at-a-glance` zählt die Woche mit) als B-1640 abgelegt.
- **2026-12-10** — **abgenommen** (Rollengang an der DB-Kopie): Vater-Startseite „Ziele heute 0/11 · Woche 0/4“
  (Friedrich), „0/5 · 0/4“ (Testjunge), „1/4 · 0/11“ (Theodor); Friedrich an der Arcade „Ziele heute 0 / 11“, „Ziele
  diese Woche 0 / 4“; `today` aller drei Kinder gleich `daily-overview`. Suite 3479/3479 grün (Release, vor den
  Review-Nacharbeiten), danach gezielt 22/22; Vitest 1914/1916 – die zwei roten (`MathText`, `ExerciseEditStufe`,
  nicht berührt) allein 7/7 grün, Last durch eine parallele Sitzung.
- **2026-12-11** — Entgangen (gefunden im vollen E2E-Lauf von Sprint 205): `e2e/heute-dran-nach-antworten.spec.ts:60`
  erwartete noch „0 von 1“; die Karte sagt seit diesem Umbau „Ziele heute 0/1“. Die Nachschau vom selben Tag las den
  Diff, nicht die Specs, die den alten Text zusichern. Spec nachgezogen, grün (1/1). Eine Suche nach dem alten
  Wortlaut (`.claude/scripts/old-phrases.py`) hätte es gefunden.
