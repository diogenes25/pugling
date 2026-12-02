---
tags: [typ/story, status/verworfen, bereich/lehrplan, rolle/supervisor]
aliases: [Positions-Malus Preis vergangener Tag]
status: verworfen
prio: P3
art: Defekt
wo: backend
quelle: B-1041
grund: >
  Kein Leser (Nachtlauf g, 2026-12-02): jede Sicht, die PositionStatus.PenaltyCoins ausgibt, rechnet nur den heutigen
  Lerntag – ChildTodayController.cs:35, PlanOverviewController.cs:41 (todayOverview), ChildQueueController.cs:34 – und
  die Periode, in der heute liegt, ist nie gebucht, weil SettleClosedPeriodsAsync nur geschlossene Perioden bucht
  (ClosedPeriods, PositionProgressService.cs:1067). Die Sichten mit vergangenen Tagen tragen keinen Preis: Zeitachse
  (ChildrenDashboardService.cs:108 → ChildPeriod), Planverlauf (PositionProgressService.cs:1208 → ProgressDay),
  Dashboard mit Datum (ChildrenDashboardService.cs:31 → ChildDay), Tagesauswertung (DailyEvaluationService.cs:340
  liest nur OwesDuty/GoalMet). Gemessen sind diese sieben Aufrufer von ComputeDayAsync/ComputeChildDayAsync; ein
  neuer Aufrufer, der einen vergangenen Tag mit Preis zeigt, macht den Fund wieder wahr.
ersetzt_durch: []
entgangen_bei: []
---

# B-1101 · Ein abgerechneter Positions-Tag zeigt den heutigen Malus der Position, nicht den gebuchten

Gefunden vom `pugling-reviewer` im Review von [B-1041](B-1041-restpunkte-review-b-1037.md) (Lauf Q, 2026-11-28), außerhalb ihres Umfangs:
B-1041 zeigt an einer **Tagesaufgabe** den gebuchten Betrag (`DailyTaskPenalty.Points`). Für die alte Abrechnung **je Position** gilt das
nicht: `PositionProgressService.ComputeDayAsync` zeigt an einem Tag ohne Aufgabe `pos.PenaltyCoins` von jetzt, auch wenn für die Periode schon
`PositionGoalPenalty.Points` mit einem anderen Betrag gebucht ist.

Unverifiziert: ob eine Oberfläche den Preis eines **vergangenen** Tages überhaupt zeigt. Am 2026-11-28 fand Lauf Q keine – die Kind-Sicht
liest nur heute, Verlauf und Zeitachse tragen keinen Preis. Ohne Leser ist das kein sichtbarer Fehler; dann `verworfen` mit diesem Grund.

## Ist-Stand am Code

Nachgemessen im Nachtlauf g (2026-12-02), alle Aufrufer von `ComputeDayAsync`/`ComputeChildDayAsync` per `grep`:

| Aufrufer | Tag | Preis sichtbar? |
| --- | --- | --- |
| `ChildTodayController.cs:35` | heute | ja – aber heute nie gebucht |
| `PlanOverviewController.cs:41` | heute | ja – dito |
| `ChildQueueService.cs:37` (über `ChildQueueController.cs:34`) | heute | ja – dito |
| `ChildrenDashboardService.cs:31` | beliebig | nein (`ChildDay` ohne Preis) |
| `ChildrenDashboardService.cs:108` | Bereich | nein (`ChildPeriod` ohne Preis) |
| `PositionProgressService.cs:1208` | Planlaufzeit | nein (`ProgressDay` ohne Preis) |
| `DailyEvaluationService.cs:340` | vergangene Tage | nein (liest `OwesDuty`, `GoalMet`) |

Die übrigen Aufrufer (`DailyBoxService`, `ExtraTrainingService`, `MixedReviewService`) lesen nur Freigaben, keinen Preis.

## Verlauf

- **2026-11-28** — angelegt aus dem Review von B-1041 (Lauf Q).
- **2026-12-02** — Nachtlauf g ([Protokoll](../pm-sitzung-2026-12-03-g.md)): am Code geprüft, kein Leser eines vergangenen
  Preises → `verworfen` mit dem in der Story vorgesehenen Grund. Gemessene Formen im Feld `grund`.
