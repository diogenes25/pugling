---
tags: [typ/protokoll, bereich/pm, bereich/tagesplaner]
---

# PM-Sitzung: Nachtlauf g – Pflicht, Malus und Tagesplan aufräumen

**Datum:** 2026-12-02 (Lauf „2026-12-03-g“, gestartet 21:45 UTC)  ·  **Moderation:** PM
**Teilnehmer:** Creator · Vater (Supervisor) · Sohn (~11, Student) · Entwickler
**Ziel:** Die vier Aufräumer und Defekte um Pflicht, Malus und Tagesplan (B-1101, B-1153, B-1242, B-1301) am Code prüfen und,
was autonom grillbar ist, in einem Sprint bauen.

Auftrag: Spur g der vier parallelen Nachtläufe (e, f, g, h) in eigenem Worktree, Branch `claude/nachtlauf-2026-12-03-g-652615`.
Freigaben 1–12 aus [nachtlauf.md](nachtlauf.md) gelten. Kein Push, kein Merge nach `main`. Neue Ids nur B-1470 bis B-1479.

## Runde 1 — Prüfung am Code (Refinement)

Jede Story wurde vor dem Ausformulieren am Code reproduziert (Memory `backlog-gegen-code-pruefen`).

| Story | Art | Befund am Code | Ausgang |
| --- | --- | --- | --- |
| B-1101 | Defekt | Den Preis eines Positions-Tags liefert `PositionStatus.PenaltyCoins`; jede Sicht, die ihn ausgibt, rechnet nur **heute** (`ChildTodayController.cs:35`, `PlanOverviewController.cs:41`, `ChildQueueController.cs:34`). Die Tage mit Datum (Zeitachse `ChildrenDashboardService.cs:108`, Verlauf `PositionProgressService.cs:1208`, Dashboard `ChildrenDashboardService.cs:31`, Tagesauswertung `DailyEvaluationService.cs:340`) tragen keinen Preis. Heute ist nie gebucht: die Abrechnung bucht nur geschlossene Perioden (`ClosedPeriods`, `PositionProgressService.cs:1067`). | `verworfen`, kein Leser |
| B-1153 | Verbesserung | Behauptung stimmt: `DutyCalendar.cs:27-39` lädt alle verbindlichen Tagespläne und alle `DailyTaskPenalties` des Kindes ohne Untergrenze. `art: Verbesserung` steht **nicht** in der geschlossenen Liste (`docs/backlog/README.md` → „`art`“, Tabelle „Was der Agent selbst grillen darf“). | **angehalten**, Frage an den Vater |
| B-1242 | Aufräumen | Stimmt: `ChildDailyTasksController.cs:36` antwortet `NotFound()` ohne `detail`; die Nachbarzweige derselben Antwort tragen `ProblemWithCode`. | baubar |
| B-1301 | Aufräumen | Stimmt: der Stichtag löscht alle Pläne und legt den heutigen sofort aus null Positionen an (`PlannerCutoffService.cs:65-85`). Neu gefunden: `DailyPlanner.SwitchedToEnforcedAsync` (`DailyPlanner.cs:35-49`) baut den heutigen Plan **ohne** 6-Uhr-Sperre. CI fährt Node 20 (`.github/workflows/e2e.yml:41`), dort fehlt `node:sqlite`. | baubar |

**Angehalten – B-1153 (Frage an den Vater):** `art: Verbesserung` ist keine der vier Arten, für die das README das autonome
Grillen regelt. Inhaltlich ist es reine Leistung („falsch rechnet dadurch nichts“, die Story selbst), also der Sache nach
`Aufräumen` – aber die Art selbst umzuschreiben, um die Story grillbar zu machen, wäre genau die Selbstfreigabe, die Freigabe 9
ausschließt. Dazu kommt, dass die Story selbst „erst messen, wenn ein Kind einige Monate verbindlich geplant wurde“ verlangt;
die echte DB hat noch keinen scharfen Planer. Gebrauchte Entscheidungen: (1) Ist B-1153 `Aufräumen`? (2) Jetzt oder erst nach
Messung an echten Monaten? (3) Falls jetzt: welches Fenster je Aufrufer – Abrechnung 14 Tage (`MaxSettleLookbackDays`),
Serie 45 Tage (`MaxStreakLookbackDays`) bzw. unbegrenzt in der Planübersicht (`PlanOverviewController.cs:42`), Zeitachse bis
92 Tage (`ChildrenDashboardService.MaxRangeDays`), Verlauf über die ganze Planlaufzeit.

## Sprint 1 — Ziel & Umfang

**Sprint-Ziel:** Der Vater kann eine Aufgabe des scharfen Tagesplans streichen und der Sohn sieht danach seinen Pfad ohne
diese Pflicht – und das ist ein wiederholbarer Browser-Gang, kein Gang an einer per SQL präparierten DB-Kopie.

**Umfang:** B-1301, B-1242 (beide `geschaetzt` in diesem Lauf). B-1101 verworfen, B-1153 angehalten (siehe oben).

**Entwickler-Brief:**

- **Ziel:** Eine Test-Naht, die beim Start einer frischen E2E-DB eine eigene Familie mit scharfem Planer und einem heutigen
  Plan mit Aufgaben herstellt; dazu `tagesplan-eingriff.spec.ts` (Rollengang B-1203/B-1206 wiederholbar). Daneben der
  404 mit Code und `detail` beim Streichen einer unbekannten Aufgabe.
- **Quelle der Wahrheit:** Der heutige Plan entsteht über den echten Planer (`DailyPlanner.SwitchedToEnforcedAsync`), nicht
  aus handgeschriebenen Aufgaben – Begründungen, Reihenfolge und Wortbudget sind die des Produkts.
- **Schalter:** `Seed:PlannerChild` (Standard `false`), gelesen nur beim Start und nur, wenn der Seed läuft. Gesetzt allein in
  `frontend/playwright.config.ts`. Heimnetz (`Seed__Enabled=false`, Production) und Kopie-Server (`Seed__Enabled=false`)
  erreichen ihn nie.
- **Nachbarn der neuen Senke (pm-loop Step 4):** weitere Schreiber von `Child.PlannerMode`/`PlannerSince`: nur der Stichtag
  (`PlannerCutoffService.cs:59`) und `PATCH children` (Aus/Schatten). Weitere Schreiber eines `DailyPlan`:
  `ComposeTodayAsync` und `SaveOrLoadAsync` – die Naht schreibt keinen Plan selbst. Regel am selben Ausgang, die etwas
  zurückhält: die 6-Uhr-Sperre (`ReadyHour`) und `IsDutyDay` (Sonntag/Pause) – die Naht umgeht nur die erste, genau wie der
  Stichtag (B-1039); E2E läuft mit `LearningDay__SundayFree=false`, also ist auch Sonntag ein Lerntag.
- **Wächter-Checkliste:** keine neue Route (EndpointCoverage-Ratsche unverändert), kein neuer Fehlercode
  (`not_found` besteht, kein `GERMAN_PROBLEM_TEXT`-Eintrag), kein neuer Routenparameter-Typ, kein Datum in einer Meldung,
  keine neue Beziehung (keine `SchemaGuardTests`-Zeile), **keine Migration**.
- **Vorhergesagte Bestandstests:** keiner fällt. `TagesplanEingriffeTests.cs:327` und `:329` prüfen beim 404 nur den Status.
  Specs, die Papas Kinderliste zählen, bleiben unberührt, weil die Naht eine **eigene** Familie anlegt.
- **Reihenfolge:** B-1242 (XS, Backend) → B-1301 Backend-Naht + Integrationstest → Playwright-Konfiguration + Spec → volle
  E2E-Suite (die Naht ändert den Startzustand jeder Spec).
- **Revier-Grenzen:** `Lektion.tsx` (Spur f), Vokabel-Anlage (Spur e), `Pugling.Client`/Agent (Spur h) werden nicht berührt;
  `SohnHome.tsx` wird nur gelesen.
