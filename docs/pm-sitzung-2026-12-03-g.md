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

## Sprint 1 — Iteration

1. **B-1242:** zuerst der rote Integrationstest `TagesplanEingriffeTests.Streichen_einer_unbekannten_Aufgabe_nennt_den_Grund`
   (Geschwisterkind und `int.MaxValue`). Danach der Zweig in `ChildDailyTasksController.cs:36` auf
   `ProblemWithCode(ApiErrors.NotFound, "Daily task not found.")` umgestellt und der 404 ins `<summary>` geschrieben.
2. **B-1301 Backend:** `Data/PlannerChildSeed.cs` legt hinter `Seed:PlannerChild` eine eigene Familie an: Planer-Vater #4
   (PIN 0002), Planer-Kind (PIN 3333) mit eigener Reihe „Tagesplan-Naht (E2E)“, zwei Vokabelübungen und einem Plan mit zwei
   täglichen Positionen. Danach schaltet sie über den echten `DailyPlanner.SwitchedToEnforcedAsync` scharf. Der Aufruf
   steht in `Program.cs:769`, nur im `Seed:Enabled`-Block. Gedeckt von `PlanerKindSeedTests` (Uhr 04:00 UTC, vor der
   6-Uhr-Sperre; Wiederholstart; Schalter aus).
   - Beim Bauen: der Planer vergab mit dem Standard-Wortbudget nur **eine** Aufgabe. `DailyNewWords` 6..8 behebt das;
     der Kommentar an der Stelle nennt die Rangfolge.
3. **B-1301 Frontend:** `Seed__PlannerChild: "true"` in `playwright.config.ts`, dazu die neue Spec
   `e2e/tagesplan-eingriff.spec.ts`. Ablauf: Sohn liest beide Begründungen je Pfadzeile → Vater streicht im Kind-Hub →
   Server hält `struckAt` → der Pfad des Sohns zeigt nur noch eine Begründung, der gestrichene Knoten steht sichtbar im
   aufgeklappten Zusatz-Teil ohne Begründung.

## Sprint 1 — Review & Fünfer-Zähler

| # | Quelle | Fund | Stufe | Grund zu zählen | gezählt |
|---|---|---|---|---|---|
| 1 | volle Suite, Lauf 1 (3167/3168) | `Tage_Entstehen_Nur_Im_Lerntag`: die Naht bildete einen Zeitpunkt per `today.ToDateTime(…)` | 🟡 | Code geändert (`learningDay.StartUtc(today)`) | ja |
| 2 | `frontend-reviewer` | Begründungen nur als Seitentext geprüft, nicht je Pfadzeile | 🟡 | Spec geändert | ja |
| 3 | volle E2E, Lauf 1 | `reihe-anlegen-scheitert-fokus.spec.ts:35` (`/Probe/`) traf die neue, versteckte Option „Tagesplan-Probe (E2E)“ – im Brief **nicht** vorhergesagt | 🟡 | Namen geändert (Tagesplan-Naht, Planer-Farben/-Tiere, Planer-Plan) | ja |
| 4 | E2E-Mutante E1 | blieb grün: der gestrichene Knoten steht im zugeklappten Zusatz-Teil, „keine Begründung“ konnte nie fallen | 🟡 | Spec geändert (aufklappen, Titel sichtbar) | ja |
| – | `pugling-reviewer` | Owner-Grant, `PointsGoalMet` über `GoalPointsPolicy`, 404 im `<summary>`, Testtext | 🟢 | behoben, zählt nicht | nein |
| – | `pugling-reviewer` | Log-Warnung bei fehlendem Fach; Transaktion um die Naht | 🟢 | nicht übernommen: Seed-Muster der Nachbarn, Wegwerf-DB | nein |
| – | `frontend-reviewer` | Tabellen-Locator, verschiedene Begründungen, Zahlen aus `tasks.length`, API-Fehlertexte, `try/finally`, Status-Scope | 🟢 | behoben | nein |

**Zähler 4 ≤ 5.**

**Mutanten (Rot je Fall am richtigen Ort):**

| Id | Stelle | Änderung | rot bei |
|---|---|---|---|
| M1 | `ChildDailyTasksController.cs:36` | Zweig → `NotFound()` | `Streichen_einer_unbekannten_Aufgabe_nennt_den_Grund` |
| M2 | `Program.cs:769` | Schalter-Vorgabe `true` | `Ohne_Schalter_entsteht_keine_Planer_Familie` |
| M3 | `PlannerChildSeed.cs:121` | `SwitchedToEnforcedAsync` → `EnsureTodayAsync` | `Planer_Kind_hat_heute_einen_scharfen_Plan_mit_Aufgaben` |
| M4 | `PlannerChildSeed.cs:75` | `Enforced` → `Shadow` | `Planer_Kind_hat_heute_einen_scharfen_Plan_mit_Aufgaben` |
| M5 | `PlannerChildSeed.cs:41` | Anker-E-Mail verfälscht | `Zweiter_Start_legt_nichts_doppelt_an` |
| E1 | `DailyPlanner.cs:98` | Filter `StruckAt == null` entfernt | `tagesplan-eingriff.spec.ts:87` (Expected 0, Received 1) |

M1–M5 in Debug, 2026-12-02 23:34; E1 mit eigenen Ports, 23:55. Grundlinie nach dem Zurückspielen jeweils grün.

## Sprint 1 — Rollengang

- **Vater und Sohn – gegangen**, als wiederholbarer Browser-Gang: `tagesplan-eingriff.spec.ts` (grün in E2E-Lauf 3).
  Der Sohn liest auf seinem Pfad an beiden Pflichtaufgaben je ihre Begründung (B-1206). Der Vater streicht eine im
  Kind-Hub unter „Lerntage“ mit Rückfrage und sieht „von dir gestrichen“, die andere Aufgabe bleibt streichbar (B-1203).
  Nach dem Neuladen trägt der Pfad des Sohns die Begründung nur noch an der gebliebenen Übung; die gestrichene steht als
  Zusatz ohne Begründung.
- **Creator – Regressionszeuge:** kein Creator-Pfad im Diff; volle Suite und E2E-Suite ohne Creator-Ausfall.

## Retrospektive

**Nachschau:** B-1203 und B-1206 (beide `abgenommen`, nachgeschaut am 2026-12-01) wurden mit dieser Spec zum ersten Mal im
Browser statt an einer per SQL vorbereiteten Kopie gegangen. Dabei kam **kein** Defekt heraus; ihr `nachgeschaut` bleibt.
Index laut `backlog-index.sh`: **Nachgeschaut 620 von 702**. Die erzeugte `INDEX.md` committe ich nicht, sie kollidiert
sonst mit den parallelen Spuren.

**Was die eigenen Tore durchgelassen haben:**

- **Fund 3:** Die Naht ändert den Startzustand **jeder** Spec. Der Brief sagte „keine Spec berührt“ voraus und prüfte das
  nur an Kinderlisten, nicht an Namen in Auswahllisten. Eine neue Seed-Zeile trifft jedes Regex, das nur ein Wortstück
  sucht.
- **Fund 4:** Die Zusicherung „keine Begründung“ war am Ausgangszustand schon wahr, weil der Knoten zugeklappt war. Genau
  das beschreibt die Regel im Root-`CLAUDE.md`. Erst die E2E-Mutante hat es gezeigt, die Lektüre nicht.

**Vorschlag (nur vorgeschlagen, Freigabe 3):** Der Entwickler-Brief einer Seed-Erweiterung bekommt eine Pflichtzeile „Namen
der neuen Zeilen gegen `e2e/**` gegrept“. Gesucht wird jedes neue Wort, das als Regex oder `hasText` ein Stück eines
bestehenden Treffers sein könnte. Das wäre billiger als ein E2E-Volllauf, der erst nach 13 Minuten rot meldet.
Mechanisch geht es nicht ohne Weiteres, weil Specs ihre Regexe zur Laufzeit bauen. Darum bleibt es eine Brief-Zeile, kein Tor.

**Bewusst ungedeckt:**

- **Mitternacht (Entscheidung 4):** Die Naht baut den Plan nur für den Starttag. Ein E2E-Lauf über deutsche Mitternacht
  lässt `tagesplan-eingriff` mit genanntem Grund scheitern (Lauf 2).
- **UTC-Specs (B-1470):** Unabhängig von diesem Sprint zählen mehrere Specs „heute“ in UTC und scheitern zwischen 0 und
  1 Uhr deutscher Zeit (Lauf 3). Neu angelegt als **B-1470** (`idee`, `Defekt`, entgangen bei B-730).

## Abschlussbericht

| Story | Ergebnis |
|---|---|
| B-1242 | **abgenommen**: 404 `not_found` mit `detail` beim Streichen einer fremden oder unbekannten Tagesaufgabe |
| B-1301 | **abgenommen**: Seed-Naht `Seed:PlannerChild` und `tagesplan-eingriff.spec.ts` (Rollengang B-1203/B-1206 wiederholbar) |
| B-1101 | **verworfen**: kein Leser zeigt einen vergangenen Preis, „heute“ wird nie gebucht |
| B-1153 | **angehalten**: `art: Verbesserung` ist nicht autonom grillbar, Fragen an den Vater siehe Runde 1 |
| B-1470 | **neu** (`idee`): E2E-Specs zählen den Tag in UTC |

- **Branch:** `claude/nachtlauf-2026-12-03-g-652615`. Nicht gepusht, nicht nach main gemergt.
- **Testzahlen:**
  - Backend-Suite (Release) 3168/3168 grün.
  - Vitest: 149 Dateien, 1676 Tests grün.
  - E2E Lauf 3: 214 grün, 3 rot (UTC-Fenster, B-1470), 1 übersprungen (vor 6 Uhr). Nach 1 Uhr die drei roten plus
    `tagesplan-eingriff` 4/4 grün.
- **Migration:** keine.
- **Offene Fragen an den Vater:**
  1. B-1153 (Fensterung der Pflicht-Kalender):
     - Ist es `Aufräumen`?
     - Jetzt bauen, oder erst nach Messung an echten Monaten mit scharfem Planer?
     - Falls jetzt: welches Fenster je Aufrufer?
  2. Zur Kenntnis, keine Frage: `tagesplan-eingriff` scheitert bewusst, wenn ein E2E-Lauf über deutsche Mitternacht geht
     (B-1301, Entscheidung 4).
