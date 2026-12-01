---
tags: [typ/story, status/abgenommen, bereich/lehrplan, bereich/training, bereich/auswertung, rolle/student]
aliases: [Begründung in der Sohn-App, eigene Kurve]
status: abgenommen
prio: P1
art: Wunsch
groesse: M
wo: beides
migration: nein
vertragsbruch: nein
quelle: B-738
grund: ""
ersetzt_durch: []
nachgeschaut: "2026-12-01"
---

# B-1206 · Der Sohn liest die Begründung an der Aufgabe und seine eigene Kurve

Vierte Teilstory aus der Teilung von [B-738](B-738-eingriffe-bonus-und-sohn-begruendung.md) (Nachtlauf A, 2026-11-29): B-738 AK 7.

## User Story

Als *Sohn* möchte ich zu jeder Aufgabe lesen, warum sie heute dran ist, und meine eigene Entwicklung als Kurve sehen, ohne die
Fehlerstatistik oder den Bruder zu sehen.

## Entscheidungen (geerbt)

1. **Die Sohn-App ist bewusst schmaler: die eigene Kurve und die Begründung an der Aufgabe; keine Fehlerstatistik, kein Vergleich mit dem
   Bruder** (B-644 Entscheidung 13, Vater).

### Schätz-Annahmen (aus B-738, stellvertretend, unbestätigt)

1. Die Kurve zeigt die gefestigten Wörter je Tag aus der Auswertung des Kindes (B-733). `GET student/children/{childId}/progress-curve`
   liefert nur Tag und Zahl; die Eigentumsprüfung trennt die Kinder.
2. Die Begründung kommt additiv in den Tagesplan der Sohn-Sicht: ein Textfeld, kein Zahlenwert.

## Akzeptanzkriterien

1. Die Sohn-App zeigt an jeder Aufgabe die Begründung und eine Kurve der eigenen gefestigten Wörter; sie zeigt weder Fehlerarten noch Zahlen
   des Bruders. *Rot, wenn* ein Student-Endpunkt Fehlerarten oder Zahlen eines anderen Kindes liefert (Eigentumsprüfung, Reflexionsprüfung
   nach `Actions_Geben_Nur_Vertragstypen_Zurueck`).

## Schätzung

**Größe: M**, `migration: nein`, `wo: beides` (ein Student-Lese-Endpunkt, ein additives Feld in der Sohn-Sicht, Sohn-App).

### Ist-Stand am Code (Nachtlauf 2026-12-01, `e3e35762`)

- Die Begründung gibt es schon: `DailyTask.Reason` (`backend/Pugling.Api/Models/DailyPlanEntities.cs`), gebaut von
  `DailyPlanRules.Reason` (`Services/Supervisor/DailyPlanRules.cs`). Lesen kann sie nur der Vater (`ChildDailyPlansController`).
- Die Sohn-Tagessicht ist `GET student/children/{id}/today` (`Controllers/Student/ChildTodayController.cs`) mit einer Liste
  `PositionStatus` (`Pugling.Contracts/Shared/ProgressDtos.cs:56`); sie trägt keine Aufgabe und keine Begründung.
- Die gefestigten Wörter je Tag und Fach stehen in `DailyEvaluation.ConsolidatedWords` (`Models/EvaluationEntities.cs:23`), lazy
  gerechnet von `DailyEvaluationService.EnsureClosedDaysAsync` über 28 Tage (`WindowDays`). Ein Student-Endpunkt dafür fehlt.

### Umsetzungsannahmen (aus Entscheidung 13 und den Schätz-Annahmen abgeleitet)

1. Die Begründung steht nur an Aufgaben, die für das Kind **gelten**: heutiger Plan im scharfen Modus, nicht gestrichen. Im
   Schattenmodus gilt für das Kind kein Plan (B-734); eine gestrichene Aufgabe schuldet nichts (B-1203).
2. Das Feld heißt `TaskReason` (`string?`, `null` = keine geltende Aufgabe) und kommt additiv an `PositionStatus`, gesetzt nur in
   der Tagessicht (`today`). Andere Leser von `PositionStatus` bleiben unberührt.
3. Die Kurve deckt das Fenster der Auswertung ab (28 Tage, `WindowDays`), je ausgewertetem Tag die Summe über die Fächer. Nicht
   ausgewertete Tage fehlen, statt als 0 zu erscheinen.

### Angriffsplan

1. Backend: `DailyPlanner.TaskReasonsAsync(childId, day)` (scharf, ungestrichen); `ChildTodayController` setzt `TaskReason`.
2. Backend: `DailyEvaluationService.CurveAsync` und `GET student/children/{childId}/progress-curve` mit `ChildOwnershipFilter`,
   Antwort `ProgressCurveResponse(Points: [Day, ConsolidatedWords])`. Client-Methode in `Pugling.Client`.
3. Vertrag neu erzeugen (`ContractDocumentTests`, `npm run gen:contract`).
4. Frontend: Begründung unter dem Knoten der Startseite, Kurve auf der Erfolge-Seite (`SohnProgress`).

### Testweg

`SohnBegruendungKurveTests` (Integration): Begründung scharf/Schatten/gestrichen/ohne Plan; Kurve summiert Fächer, fremdes Kind
`404`, Antwort enthält keine Fehlerarten (Felder des Vertrags). Vitest für Knoten und Kurve. Rollengang Sohn als E2E oder Live-Probe.

## Verlauf

- **2026-11-29** — angelegt durch Teilung von B-738 (Nachtlauf A), `geschaetzt` mit den geerbten Entscheidungen.
- **2026-12-01** — Nachtlauf, Sprint 1: Ist-Stand, Umsetzungsannahmen, Angriffsplan und Testweg nachgetragen (oben), dann gebaut.
  - Backend: `DailyPlanner.TaskReasonsAsync` (scharf, heute, ungestrichen), `PositionStatus.TaskReason` additiv, gesetzt nur in
    `student/children/{id}/today`; `GET student/children/{childId}/progress-curve` (`ChildProgressCurveController`,
    `DailyEvaluationService.CurveAsync`, nur Tag und gefestigte Wörter); `StudentApi.GetProgressCurveAsync`. Keine Migration.
  - Frontend: Begründung unter dem Knoten des Lernpfads und im Vorlesenamen; Karte „📈 Meine gefestigten Wörter“ auf der Erfolge-Seite.
  - Annahme 3 korrigiert: `EnsureClosedDaysAsync` wertet beim ersten Lesen alle 28 vergangenen Tage aus, auch ungespielte. Die Kurve hat
    darum fast immer 28 Punkte; „noch nichts“ heißt Summe 0 (Hinweistext statt leerer Balken).
- **2026-12-01** — Review `pugling-reviewer`: 0 🔴, 2 🟡, 4 🟢. Fund-Zähler Sprint 1: 2.
  1. 🟡 Die Begründung trug die Fehlerstatistik zum Kind („am letzten Lerntag 4 von 6 falsch“, „37 % falsche Antworten im Fach“) –
     gegen Entscheidung 13 des Vaters. **Behoben:** `DailyPlanRules.ChildReason` lässt den Fachanteil falscher Antworten weg und
     erzählt den Fehlerteil ohne Zahlen („am letzten Lerntag mehr falsch als richtig“); `TaskReasonsAsync` liefert nur diese Fassung.
     Tests `Begruendung_Zeigt_Dem_Kind_Keine_Fehlerstatistik` (gespeicherte Begründung) und `Kindfassung_Erkennt_Die_Fehlerteile_Der_Regeln`
     (Begründung aus `DailyPlanRules.Compose`, fällt bei geänderter Formulierung der Regeln). Die Wortwahl „mehr falsch als richtig“
     ist eine Umsetzungsannahme (die Regel `Failed` heißt genau das), dem Vater zur Bestätigung vorgelegt.
  2. 🟡 Die Theorie-Zeile „ohne Plan“ prüfte nur den Ausgangszustand. **Ersetzt** durch `Schattenplan_Des_Planers_Gibt_Keine_Begruendung`:
     der Vater schaltet den Planer im Schattenmodus ein, der Planer komponiert selbst, das Kind liest keine Begründung.
  - 🟢 ohne Zählung: Vater liest die Kurve (`200`) im Test ergänzt; Hilfsmethode `Write2` entfernt. Offen gelassen: der Formtest stützt
    sich auf die 28 aufgefüllten Tage (fällt mit `InvalidOperationException`, falls die Auswertung je erst ab dem Anlegen des Kindes
    rechnet); `TaskReason` steht auch in der Plan-Übersicht, dort immer `null` (im Vertragstext genannt).
- **2026-12-01** — Review `frontend-reviewer`: 0 🔴, 2 🟡, 4 🟢. Fund-Zähler Sprint 1: 4.
  1. 🟡 Der Leerzustand war nur bei `points: []` erreichbar, der Server schickt aber 28 Nullen → leeres Bild. **Behoben:** Summe 0 zeigt
     den Hinweis; Text verspricht nicht mehr „morgen“. Test mit 28 Null-Punkten.
  2. 🟡 Kein Test hielt die Einbindung der Karte und die Kind-Id fest. **Behoben:** Fall auf der ganzen Erfolge-Seite (Kurve des
     Kindes 7, nicht Plan 5); dazu Höhenverhältnis der Balken (3:5).
  - 🟢 ohne Zählung behoben: Plural `curveLabel_one/_other`; die Begründung wird nicht mehr nach drei Zeilen abgeschnitten (am Handy gab
    es keinen Weg zum Rest). 🟢 offen: Karte überlebt keinen Planwechsel (Reviewer: unerheblich). 🟢 Kindersprache und Übersetzung
    der Begründung → [B-1300](B-1300-begruendung-in-kindersprache.md).
- **2026-12-01** — Eigener Fund (Fund-Zähler Sprint 1: **5**): die geplante E2E-Spec `tagesplan-eingriff.spec.ts` (nach 6 Uhr gelaufen)
  fand keine Begründung, gemessen `.pfad-grund` 0 statt 1. Ursache ist kein Produktfehler: der Stichtag legt den heutigen Plan sofort
  an, aus null Positionen leer (B-1039, `PlannerCutoffService` nach dem Commit), und er bleibt für den Tag eingefroren. Ein scharfer Plan
  mit Aufgaben entsteht per API also frühestens am Folgetag; kein Spec bereitet die E2E-DB direkt vor. Spec entfernt. Ersatzbeleg für den
  Rollengang: Browser-Gang an der DB-Kopie mit per SQL gesetztem scharfem Plan (Sitzungslog, Runde 2) und die Integrationstests.
- **2026-12-01** — Mutanten-Probe nach dem letzten Edit (`mutant-probe.py`, Debug bzw. Vitest), 20 Zeilen, alle **rot** wie erwartet,
  Grundlinie danach grün:

  | Mutante | Stelle | gemessen |
  |---|---|---|
  | R1 / R2 / R3 | `DailyPlanner.cs:97–98` ohne Modus- / ohne Streich-Filter / `Day <= day` | rot / rot / rot |
  | R4 | `ChildTodayController.cs:41` setzt `TaskReason` nicht | rot |
  | R5 | `DailyPlanner.cs:101` gibt die Vater-Begründung statt `ChildReason` | rot |
  | R6 / R7 / R8 | `DailyPlanRules.cs:217/218/222` Fachanteil bleibt / Fehlerzahl bleibt / Muster passt nicht | rot / rot / rot |
  | C1 / C2 / C3 | `DailyEvaluationService.cs:174–178` `Max` statt `Sum` / ohne Kind-Filter / absteigend | rot / rot / rot |
  | C4 → C4b | `ChildProgressCurveController.cs:18` ohne `ChildOwnershipFilter` | ungemessen (IDE0005: `using` wird unnötig) → rot |
  | F1 / F2 | `SohnHome.tsx:413/389` Begründung nicht gezeigt / nicht vorgelesen | rot / rot |
  | F3 / F4 / F5 / F6 / F7 / F8 | `SohnProgress.tsx` Summe / Kind-Id / Leerzustand / Ladefehler / Einbindung / Balkenhöhe | alle rot |

- **2026-12-01** — Rollengang nach dem letzten Edit (Kopie neu gestartet, Testjunge, Handy-Größe): die Aufgabe mit gespeicherter
  Begründung „am letzten Lerntag 4 von 6 falsch – eine Stufe leichter (Stufe 2 statt 3); 37 % falsche Antworten im Fach“ zeigt dem
  Kind „am letzten Lerntag mehr falsch als richtig – eine Stufe leichter (Stufe 2 statt 3)“; der Vater liest weiter den vollen Text
  (`supervisor/children/4/daily-plans`).
- **2026-12-01** — **abgenommen** (Nachtlauf 2026-12-01, Sprint 1). Commit `6a8fdf8e`; Suite (Release) **3006/3006**, Vitest
  **1611/1611**, `tsc -b` und `dotnet format --verify-no-changes` sauber; beide Reviews mit behobenen Funden (oben); Mutanten 20/20 rot;
  **Rollengang Sohn** im Browser an der DB-Kopie zweimal, zuletzt nach dem letzten Edit (oben und Sitzungslog Runde 2). Offen beim
  Vater: die Wortwahl der Kindfassung „am letzten Lerntag mehr falsch als richtig“ bestätigen; Kindersprache und Übersetzung →
  [B-1300](B-1300-begruendung-in-kindersprache.md).
- **2026-12-01** — Nachschau (Retro Sprint 2), kein Fund: `TaskReasonsAsync` hat genau einen Aufrufer (`ChildTodayController.cs:39`),
  kein Student-Controller oder -Service gibt `DailyTask.Reason` sonst heraus (grep `.Reason` in `Controllers/Student`, `Services/Student`),
  `ProgressCurvePoint` trägt nur `Day` und `ConsolidatedWords` (`Pugling.Contracts/Student/ProgressDtos.cs:77`).
