# PM-Sitzung: Nachtlauf j – Lern-Level mit XP-Balken (B-1156)

**Datum:** 2026-12-13  ·  **Moderation:** PM
**Teilnehmer:** Creator · Vater (Supervisor) · Sohn (~11, Student) · Entwickler
**Ziel:** Genau eine Story, B-1156, nach `pm-loop` unter den Freigaben 1–13 aus `docs/nachtlauf.md` bauen.

Spur j von vier parallelen Spuren g–j. Branch `claude/nachtlauf-2026-12-13-j-dd90d8`; der Worktree stand beim Start auf
1c6f01fe statt auf main und wurde per `git merge --ff-only main` auf 901b3c7a vorgespult (Hinweis von Spur c).
Revier: XP-Rechnung mit Endpunkten, `SohnApp`-Kopfzeile, Kind-Hub (`VaterKindUebersicht`), die zugehörigen Tests.
Nicht angefasst: `ChildrenGlanceService`, `VaterDashboard`/`HeuteKind` (g), Positions-Vertrag/`ClassTestPrepService`/
`PlanPositions.tsx` (h), Ledger/`end`/Submit/Sohn-Rundenbildschirme (i), `game/`.

## Sprint 300 — Ziel & Umfang

**Sprint-Ziel (Sohn):** „Oben auf jeder Seite sehe ich mein Lern-Level mit Balken. Nach einer Runde mit richtigen Antworten
ist der Balken weiter, und wenn ich eine Stufe schaffe, gibt es einmal eine Feier – ohne dass mir Münzen versprochen werden.“
Widerlegbar im Rollengang: Balken bewegt sich nach einer gewerteten Runde nicht, Feier beim Laden, Feier zweimal, Münzbuchung.

**Umfang:** B-1156 (M, beides, keine Migration, kein Vertragsbruch).

**Entwickler-Brief:**

- **Quelle der Wahrheit:** eine Stelle `LearnLevel` (Kurve + Gewichte, rein, statisch) und ein `LearnLevelService`, der die
  drei Zähler liest. Die Wertung kommt **aus derselben Stelle wie Missionen/Leiter**: `MetricsService.ValueAsync`
  (`CorrectReviews` = `ReviewEvent.WasCorrect`, das der Übungs-Controller nur bei `scored` setzt, `PositionPracticeController.cs:931`;
  `TestsPassed` = `TestAttempt.CountsAsPassed`). Erfüllte Pflicht = Zeilen `PositionGoalReward` des Kindes. Keine zweite Fassung
  der Wertungsregel.
- **Kurve (Entscheidung 4):** Level n beginnt bei 50·n·(n−1) XP (2 → 100, 3 → 300, 4 → 600). Gewichte 1/10/25 (Entscheidung 2).
- **Endpunkte (AK 1):** `GET student/me/level` (Student) und `GET supervisor/children/{childId}/level` (Supervisor, Besitz über
  `ChildOwnershipFilter`). Antwort `LearnLevelResponse(childId, xp, level, xpIntoLevel, xpForNextLevel, correctAnswers,
  goalsMet, testsPassed)`. Rein lesend, keine Buchung (Entscheidung 5).
- **Drei Nachbarn je neuem Leser (Retro 2026-12-03):**
  - *Schreiber* von `ReviewEvent`: `PositionPracticeController.cs:929` (gewertet über `scored`) und `:1166` (Aufgeben, immer
    `WasCorrect=false`). `PositionGoalReward`: wird bei Ziel-Erfüllung einmal je Position und Zeitraum geschrieben (Unique-Index).
    `TestAttempt.PassedAfterCorrection`: die Korrektur (B-768).
  - *Zurückhalter* an derselben Ausgabe: die Ansicht als Kind (B-1442) liegt hinter einem globalen Abfragefilter – sie zählt
    nicht; Löschen gespielter Pläne/Positionen ist gesperrt (`plan_has_data`, `position_has_data`), die Summe sinkt darüber nicht.
  - *Lazy-Vorbedingung:* keine – reine Zählung beim Lesen.
- **Wächter-Checkliste (Pflichtzeilen, Freigabe 12):**
  - zwei neue Routen → `EndpointCoverageGuard.FullRunTouchedActions` **371 → 373** (`backend/Pugling.Api.Tests/EndpointCoverageGuard.cs:30`).
  - kein neuer Fehlercode → kein Eintrag in `GERMAN_PROBLEM_TEXT`/`ProblemTextGuardTests.Exceptions`.
  - kein neuer Routen-Parametertyp (`childId` ist bekannt) → keine Zeile in `OwnershipMatrixTests.RouteWerte`.
  - kein neuer Request-Rumpf → keine Zeile in den `unknown_field`-Wächtern (`UnknownFieldTests.cs` u. a.).
  - kein Lösungsfeld in der Antwort → `ConventionGuardTests.Actions_Mit_Loesungsfeld_…` unberührt.
- **Bestandstests, die die Story kippen darf (Freigabe 13):** keine vorhergesagt. Der Kopfzeilen-Abruf fängt Fehler wie
  `api.wallet()` („Beiwerk“), darum bleiben die Sohn-Tests mit Teil-Mocks grün; `VaterKindUebersicht.test.tsx` prüft nur
  innerhalb der Karte „Pflicht“. Kippt doch einer, zählt er nach Freigabe 11.
- **Frontend:** `LevelChip` nach dem Avatar in `.sohn-hud` mit `ready`-Muster; der Abruf hängt an `refreshWallet`, damit jede
  Stelle, die nach einer Runde den Kontostand auffrischt, auch das Level auffrischt (keine Rundenbildschirme anfassen).
  Level-Up-Feier einmal je Level und Gerät (`localStorage`, erste Ladung still geseedet, Muster `seenIds`). Kind-Hub: Karte
  „⭐ Lern-Level“.
- **Migration:** keine. **Testweg:** `LernLevelTests` (Integration + Kurven-Unit), Client-Methoden, Vitest für Chip/Feier und
  Kind-Hub, E2E Sohn.

## Iteration 1 — umgesetzt

## Runde 2 — Re-Review / Abnahme

## Retrospektive

## Abschlussbericht
