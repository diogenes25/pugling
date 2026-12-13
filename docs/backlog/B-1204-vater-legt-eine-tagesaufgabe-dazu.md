---
tags: [typ/story, status/abgenommen, bereich/lehrplan, bereich/training, rolle/supervisor]
aliases: [Tagesaufgabe hinzufügen, Vater-Aufgabe]
status: abgenommen
prio: P1
art: Wunsch
groesse: M
wo: beides
migration: ja
vertragsbruch: nein
quelle: B-738
grund: ""
ersetzt_durch: []
---

# B-1204 · Der Vater legt eine eigene Tagesaufgabe dazu

Zweite Teilstory aus der Teilung von [B-738](B-738-eingriffe-bonus-und-sohn-begruendung.md) (Nachtlauf A, 2026-11-29): B-738 AK 2, der
Hinzufügen-Teil von AK 3, 4 und 8. Das Streichen ist [B-1203](B-1203-vater-streicht-eine-tagesaufgabe.md).

## User Story

Als *Vater* möchte ich zum heutigen Plan eine eigene Aufgabe dazulegen, die zur Pflicht des Tages zählt und als meine vermerkt ist.

## Ist-Stand am Code

(Nachgesehen am 2026-12-12 im Haupt-Checkout, main `515597ff`.)

- Eine Tagesaufgabe ist immer eine Position eines aktiven Plans: `DailyTask` mit `PlanPositionId`, Übungs-Momentaufnahme,
  `DueReviews`, `NewWords`, `Stage`, `Reason` (`backend/Pugling.Api/Models/DailyPlanEntities.cs:33`). Der Tag trägt die
  Obergrenze `NewWordsBudget` (`:21`).
- Streichen setzt nur `StruckAt` (`DailyPlanEntities.cs:66`), **nicht wer** gestrichen hat – darum B-1240.
- Streich-Endpunkt: `DELETE api/v1/supervisor/children/{childId}/daily-tasks/{taskId}` mit `ChildOwnershipFilter`,
  Codes `task_started`, `task_not_today`, `task_not_enforced`, `task_struck`
  (`backend/Pugling.Api/Controllers/Supervisor/ChildDailyTasksController.cs:14`, `:28`).
- Kalte Position ohne neue Wörter wird keine Planer-Aufgabe, nur eine Warnung (B-1102, `DailyPlanRules.Compose`,
  `PlannerCandidate.Cold`).
- Hinzufügen gibt es nicht.

## Entscheidungen (geerbt)

1. **Der Vater kann eine eigene Aufgabe dazulegen; der Eingriff wird vermerkt** (B-644 Entscheidung 7, Vater).
2. **Hinzufügen ist Notbremse, keine Tagesmenge** (Entscheidung 22).
3. **Selbst hinzugefügte Aufgaben sind streichbar** (Entscheidung 20).

## Entscheidungen (gegrillt, Vater, 2026-12-12)

4. **Eine Vater-Aufgabe ist eine Position eines aktiven Plans des Kindes** (Lesart a). Fällige Wiederholungen und neue Wörter
   rechnet der Planer wie für seine eigenen Aufgaben. Begründung: abrechenbar wie jede Planer-Aufgabe (erledigt, Malus, Nacharbeit),
   Entscheidung 2 bleibt gewahrt, B-734 Entscheidung 7 („nur Positionen des aktiven Plans“) auch. Kosten: ein Fach ohne aktiven Plan
   kann der Vater nicht dazulegen – erst Plan oder Position anlegen.
5. **Je Position und Tag höchstens eine gültige Aufgabe; eine gestrichene zählt nicht mit.** Hat die Position heute eine gültige
   Aufgabe → `409` (Code etwa `task_exists_for_position`). Ist die vorhandene gestrichen, entsteht eine **neue** Vater-Aufgabe; die
   gestrichene Zeile bleibt stehen. Begründung: Streichen + Dazulegen ist ein ehrliches „Rückgängig“, ohne dass ein Eingriff
   verschwindet; doppelte Pflicht für dasselbe Üben (vgl. B-1040) ist ausgeschlossen. Kosten: die Prüfung muss Gestrichene auslassen,
   das Vater-Web graut Positionen mit gültiger Aufgabe aus, die Tagessicht zeigt dann zwei Zeilen (durchgestrichen + neu).
6. **Neue Wörter nur aus dem Rest der Tages-Obergrenze; ohne Inhalt keine Aufgabe.** Die Vater-Aufgabe bekommt höchstens so viele
   neue Wörter, wie `NewWordsBudget` nach den bestehenden gültigen Aufgaben noch übrig lässt; fällige Wiederholungen kommen immer
   dazu. Hätte sie weder Wiederholungen noch neue Wörter → `409` (Code etwa `task_has_nothing_to_do`) mit Grund – dieselbe Regel
   wie B-1102. Begründung: die Obergrenze ist die Grenze des Vaters gegen Überforderung, eine Notbremse hebelt sie nicht aus; eine
   leere Aufgabe wäre eine unerfüllbare Pflicht mit Malus. Kosten: an einem Tag mit ausgeschöpftem Budget lassen sich nur Positionen
   mit fälligen Wiederholungen dazulegen; der Server liefert darum je wählbarer Position eine Vorschau („3 Wiederholungen, 0 neu“).
7. **Voller Malus wie jede Aufgabe, zu jeder Uhrzeit.** Eine Vater-Aufgabe zählt zur Pflicht und zur Serie und kostet offen am
   Tagesende Malus wie jede scharfe Aufgabe (B-1037). Das Vater-Web fragt ab 18 Uhr nach („noch N Stunden, offen kostet das X
   Münzen“). Begründung: eine Notbremse wirkt nur, wenn sie zählt; eine zweite Malus-Regel mit eigener Uhrzeit wäre eine weitere
   Ausnahme in einer Abrechnung voller Sonderfälle (Sonntag, Pause, Einführungstag). Kosten: ein Dialog im Frontend; wer spät
   bestätigt, nimmt den Malus in Kauf. Im Schattenmodus gilt die Vater-Aufgabe wie jede Planer-Aufgabe dort nur als Vorschau
   (folgt aus dem Modus, keine eigene Regel).
8. **Der Server merkt sich, welcher Erwachsene dazugelegt hat** (`AddedByAdultId` o. ä. an `DailyTask`). Das Kind liest „von Papa
   dazugelegt“, der Vater „von dir“ bzw. „von Mama“. Begründung: Multi-Supervisor ist gewollt, „als meine vermerkt“ steht in der
   Story; den Fehler aus B-1240 nicht ein zweites Mal einbauen. Kosten: eine Spalte in derselben Migration, ein Name in der Antwort.
   B-1240 (Streichen) bleibt eine eigene Story.
9. **Ohne Rückfrage festgelegt, Vater hat nicht widersprochen:** die Vater-Aufgabe steht **am Ende** der Tagesliste; ihre
   Begründung lautet „Von Papa dazugelegt“ mit dem Namen des Erwachsenen; sie ist streichbar wie jede andere (Entscheidung 3).

## Offene Punkte

- ~~Woraus besteht eine Vater-Aufgabe?~~ → Entscheidung 4.
- ~~Darf eine Vater-Aufgabe eine Position betreffen, die heute schon eine Planer-Aufgabe hat?~~ → Entscheidung 5.
- ~~Kalte Wortliste / ausgeschöpftes Budget~~ → Entscheidung 6.
- ~~Malus bei spätem Dazulegen~~ → Entscheidung 7.
- ~~Vermerk bei mehreren Betreuern~~ → Entscheidung 8.

## Akzeptanzkriterien

1. `POST api/v1/supervisor/children/{childId}/daily-tasks` mit `planPositionId` legt zum **heutigen** scharfen Plan eine Aufgabe ans
   Ende; nur Supervisor mit Betreuung (`ChildOwnershipFilter`), sonst wie die Nachbarn (`404`).
2. Die Position muss zu einem aktiven Plan dieses Kindes gehören, sonst `404`/`validation_error`; ein Plan im Schattenmodus →
   `409 task_not_enforced` (wie beim Streichen).
3. Hat die Position heute eine gültige Aufgabe → `409 task_exists_for_position`; ist die vorhandene gestrichen, entsteht eine neue
   Zeile, die gestrichene bleibt unverändert.
4. Neue Wörter = min(eigene Dosis, Rest von `NewWordsBudget` nach den gültigen Aufgaben); fällige Wiederholungen unbegrenzt; ohne
   beides → `409 task_has_nothing_to_do`. Test je Fall, darunter „Budget ausgeschöpft, nur Wiederholungen“.
5. Eine Vorschau (Lesepfad) liefert je wählbarer Position Wiederholungen/neue Wörter für heute und ob sie wählbar ist.
6. Die Aufgabe trägt den dazulegenden Erwachsenen; Vater- und Kind-Sicht zeigen den Namen; ein zweiter Supervisor sieht „von Mama“.
7. Offen am Tagesende → Malus wie jede scharfe Aufgabe (`DailyTaskPenalty`); erledigt → `DoneAt`; streichbar wie jede andere
   (B-1203-Codes gelten).
8. Migration verlängert die Kette (neue nullable Spalte, Altzeilen `NULL` = Planer-Aufgabe); Probe an einer Kopie der echten DB.
9. Vater-Web: Dazulegen aus der Tagessicht des Kindes, Auswahl mit Vorschau, Positionen mit gültiger Aufgabe ausgegraut,
   Bestätigung ab 18 Uhr mit Restzeit und Malus-Betrag. Rollengang Vater → Sohn sieht die Aufgabe mit „von Papa dazugelegt“.

## Schätzung

- **Größe M** (Anker B-03): eine Spalte, ein Schreib-Endpunkt, ein Vorschau-Lesepfad, die Dosis aus vorhandenen Planer-Teilen, ein
  Vater-Dialog. Die Abrechnung (Pflicht, Malus, Serie, Nacharbeit) nimmt die neue Zeile ohne Änderung mit, weil sie über alle
  `DailyTask` mit `StruckAt == null` läuft (`DutyCalendar.cs:32`, `PositionProgressService.cs:925`, `:1302`) – das ist im Bau
  per Test zu **belegen**, nicht anzunehmen.
- **wo** `beides`, Backend zuerst. **migration** ja: nullable `AddedByAdultId` (FK `Adult`, `SetNull`) an `DailyTasks`; Altzeilen
  `NULL` = Planer-Aufgabe; neue Beziehung → Zeile in den `SchemaGuardTests`-Listen (im Brief vorhersagen, Freigabe 12).
  **vertragsbruch** nein: additiv (neuer Request, `addedBy…` in der Tagesaufgaben-Antwort, neue Codes in `ApiErrors`).
- **Risiken:**
  - Die Dosis lebt in `DailyPlanRules.Compose` über **alle** Kandidaten (`Services/Supervisor/DailyPlanRules.cs:82`); für eine
    einzelne Position braucht es einen schmalen Einstieg, der dieselben Kandidaten-Daten (`DailyPlanner.CandidatesAsync`, `:206`)
    nutzt, statt eine zweite Rechnung zu bauen.
  - Wettlauf mit dem Streichen und dem Tagesabschluss: Anlegen unter derselben Sperre wie `DailyTaskStrikeService`; Doppeltipp darf
    nicht zwei Zeilen erzeugen (Prüfung + gefilterter Unique-Index auf `(DailyPlanId, PlanPositionId) WHERE StruckAt IS NULL`
    erwägen, sonst 409 statt 500).
  - Ein Tag ohne Plan (vor 6 Uhr, Planer aus): Anlegen setzt einen **komponierten, scharfen** heutigen Plan voraus, sonst
    `409 task_not_enforced`.
  - Die 18-Uhr-Grenze des Dialogs ist deutsche Zeit (`LearningDay`), nicht die des Browsers.
- **Angriffsplan:** Migration + Modell → Dosis-Einstieg für eine Position → `DailyTaskAddService` (Prüfungen 404/409, Sperre,
  Anlegen am Ende) → `POST supervisor/children/{childId}/daily-tasks` + Vorschau `GET …/daily-tasks/candidates` →
  Client-Methoden → Name in Vater-/Kind-Sicht → Vater-Web (Auswahl mit Vorschau, Ausgrauen, Bestätigung ab 18 Uhr) → Rollengang.
- **Testweg:** Integrationstests in `Pugling.Api.Tests` (neue Klasse `TagesaufgabeDazulegenTests`: je AK ein Fall, Budget
  ausgeschöpft, gestrichen + neu, Doppeltipp, Malus am Tagesende, Streichen der Vater-Aufgabe, zweiter Supervisor);
  Migrationstest mit Rohwert per SQL; Vitest für Auswahl und Dialog; E2E Vater legt dazu → Sohn sieht „von Papa dazugelegt“;
  Migrationsprobe an einer Kopie der echten DB. Reviewer `pugling-reviewer` und `frontend-reviewer`.

## Verlauf

- **2026-11-29** — angelegt durch Teilung von B-738 (Nachtlauf A); die offene Frage oben fehlt zum Schätzen.
- **2026-12-12** — gegrillt mit dem Vater im Dialog: Entscheidungen 4–8 (je Empfehlung angenommen), 9 ohne Widerspruch; Ist-Stand
  am Code nachgetragen, Akzeptanzkriterien final. Nächste Stufe `geschaetzt` (Größe, Angriffsplan, Testweg).
- **2026-12-12** — geschätzt (im Auftrag des Nutzers, Delegation vom 2026-12-12, siehe B-1564): M, beides, Migration ja, kein
  Vertragsbruch; Risiken, Angriffsplan, Testweg oben.
- **2026-12-13** — in Arbeit und **abgenommen** (Nachtlauf e, Sprint 250, Branch `claude/nachtlauf-2026-12-13-e-105a70`): Migration
  `VaterTagesaufgabe`, `POST …/daily-tasks`, Vorschau `GET …/daily-tasks/candidates`, Vater-Web „Eigene Aufgabe dazulegen“. Belege je
  AK: 1–7 `TagesaufgabeDazulegenTests` (8 Fälle, M1–M13 rot); 8 `VaterTagesaufgabeMigrationTests` (Rohwert per SQL) + Probe an einer
  Kopie der echten DB (Zeilen vorher = nachher); 9 Vitest (`Tagesplaene.test.tsx`, F-Mutanten rot) + E2E
  `tagesplan-vater-dazulegen.spec.ts` (Vater legt dazu → Sohn sieht „Von Planer-Vater dazugelegt“). Volle Suite 3588/3588 grün.
  Offene Frage an den Vater: [B-1820](B-1820-vater-aufgabe-ohne-woerter.md). Protokoll:
  [pm-sitzung-2026-12-13-e](../pm-sitzung-2026-12-13-e.md).
- **2026-12-13** — AK 4 durch [B-1820](B-1820-vater-aufgabe-ohne-woerter.md) enger gefasst: `409 task_has_nothing_to_do` nur noch für
  eine kalte Position (kein Wort eingeführt, kein neues Wort frei); wortlose und ganz bekannte Positionen sind dazulegbar.
