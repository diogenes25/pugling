---
tags: [typ/story, status/abgenommen, bereich/katalog, rolle/supervisor]
aliases: [Bündel und Kennzahl gegen Übung löschen]
status: abgenommen
prio: P3
art: Defekt
groesse: S
wo: backend
migration: nein
vertragsbruch: nein
quelle: docs/pm-sitzung-2026-12-10-merge.md
nachgeschaut: "2026-12-12"
grund: ""
ersetzt_durch: []
entgangen_bei: []
wartet_auf: ""
nachgeschaut: "2026-12-12"
---

# B-1690 · Eine Übung löschen, während sie in ein Klassenarbeits-Bündel oder ein KeyResult kommt, endet vermutlich in einem 500

Hinweis aus dem Review des Merges vom 2026-12-10 (`pugling-reviewer`, 🟢), am Code gelesen, nicht nachgestellt.
[B-1602](B-1602-uebung-loeschen-gegen-position-anlegen.md) hat das Löschen einer Übung und das Anlegen einer
Plan-Position unter dieselbe Schreibsperre gelegt. `ExerciseUsageQueries.CountBlockingAsync` zählt aber auch
Klassenarbeits-Bündel und KeyResults als Nutzung, und deren Anlage nimmt die Sperre nicht:
`KlassenarbeitenController` (Anlegen und PATCH → `BuildExerciseLinksAsync`, Existenzprüfung außerhalb einer Transaktion)
und `ObjectiveService` (KeyResult anlegen/ändern). Derselbe Prüfen-dann-Schreiben-Wettlauf endet dort am Fremdschlüssel.

Vor dem Bau nachstellen (Muster: `UebungLoeschenWettlaufTests`).

## User Story

Als **Vater** möchte ich, dass „Übung ins Klassenarbeits-Bündel legen“ und „Etappe auf eine Übung setzen“ neben einem
gleichzeitigen Löschen der Übung entweder klappen oder klar sagen, dass die Übung weg ist – und als **Creator**, dass mein
Löschen entweder klappt oder sagt, dass die Übung verwendet wird. Nie ein Serverfehler.

## Ist-Stand am Code (geprüft 2026-12-11, Spur b)

- Nachgestellt: `BuendelLoeschenWettlaufTests` (vier Fälle, je 20 Runden, `DELETE vocabulary/{E}` neben dem Verweis) am
  Stand `1c6f01fe`: erwartet `400 invalid_reference` oder `409 exercise_in_use`, gemessen **500** auf der Verweis-Seite
  in allen vier – Klassenarbeit anlegen mit `exerciseIds`, `POST class-tests/{id}/exercises`, Ziel anlegen mit
  Übungs-Etappe, `POST …/key-results`.
- Ursache am Code: `KlassenarbeitenController.BuildExerciseLinksAsync` (Existenz- und Rechteprüfung) läuft vor der
  Transaktion (`Create` öffnet sie erst zum Speichern, `AssignExercises` in `SaveAndReconcileAsync`);
  `ObjectiveService.CreateAsync`/`AddKeyResultAsync` prüfen in `ValidateKeyResultAsync` und speichern ohne Transaktion.
  Das Löschen zählt beide Verweise unter seiner Sperre (`ExerciseControllerBase.Delete`, B-1602) und gewinnt dazwischen;
  der Insert trifft dann den Fremdschlüssel (`KlassenarbeitExercise → Exercise` Cascade, `KeyResult → Exercise` Restrict).
- Die andere Reihenfolge (Verweis gespeichert, dann Löschen) ist schon heute richtig: das Löschen zählt unter der Sperre.
- `PATCH class-tests/{id}` und `PATCH key-results/{id}` setzen keine Übung (Umfang einer Etappe bleibt fest) – kein
  Schreiber dieses Verweises.

## Entscheidungen

1. **Die Verweis-Schreiber nehmen dieselbe Schreibsperre wie das Löschen** (wie B-1602 für die Plan-Position): die
   Transaktion beginnt vor der Prüfung und endet nach dem Speichern. Begründung: dann gilt, was nacheinander gilt.
   Kosten: diese vier Schreibwege warten kurz auf einen laufenden Schreiber (SQLite hat ohnehin nur einen).
2. **Die Ziel-Schreiber sperren immer, nicht nur mit Übungs-Etappe.** Begründung: dieselbe Sperre trägt auch das Fach- und
   Unit-Löschen gegen die Etappe (B-1710, B-1711); eine Bedingung „nur mit Übung“ wäre ein zweiter Ort für dieselbe Regel.
   Kosten: auch ein Ziel ohne Etappe wartet kurz.
3. **Kein neuer Fehlercode.** Der Verlierer antwortet, was er nacheinander antworten würde (`400 invalid_reference`).

## Akzeptanzkriterien

1. Klassenarbeit anlegen mit `exerciseIds: [E]` neben `DELETE E`: `201` + `409 exercise_in_use` (E bleibt) oder `204` +
   `400 invalid_reference`, nie `500`, in 20 Runden. *Rot, wenn:* `Create` die Übungen außerhalb der Sperre prüft.
2. Dasselbe für `POST class-tests/{id}/exercises`. *Rot, wenn:* `AssignExercises` außerhalb der Sperre prüft.
3. Dasselbe für ein Ziel mit Übungs-Etappe (`201`). *Rot, wenn:* `CreateAsync` ohne Sperre prüft.
4. Dasselbe für `POST …/key-results` (`201`). *Rot, wenn:* `AddKeyResultAsync` ohne Sperre prüft.
5. Was unter der Sperre gespeichert wird, ist nach der Erfolgsantwort da. *Rot, wenn:* ein `CommitAsync` fehlt.
6. Zwei gleichzeitige `POST class-tests/{id}/exercises` mit derselben Übung: beide `200` (Review 🟢-1). *Rot, wenn:* das
   Bündel vor der Sperre gelesen wird (beide fügen ein, UNIQUE → 500).
7. `KlassenarbeitenTests`, `ObjectiveTests`-Bestand und `UebungLoeschenWettlaufTests` bleiben grün.

## Schätzung

- **Größe S**, `wo: backend`, keine Migration, kein Vertragsbruch, kein neuer Fehlercode, keine neue Route.
- **Risiken:** eine zweite `BeginTransactionAsync` in derselben Anfrage wirft – `ClassTestPrepService.ReconcileAsync`
  prüft `CurrentTransaction` schon, `levels.ApplyExamAsync` lief schon heute in der Transaktion von `Create`.
- **Angriffsplan:** `KlassenarbeitenController.Create` – Transaktion vor `BuildExerciseLinksAsync`; `AssignExercises` –
  Transaktion vor `BuildExerciseLinksAsync`, speichern/abgleichen/bestätigen darin; `ObjectiveService.CreateAsync` und
  `AddKeyResultAsync` – Transaktion vor der Prüfung, bestätigen nach dem Speichern.
- **Testweg:** `BuendelLoeschenWettlaufTests` (neu), Regression `KlassenarbeitenTests`, Ziel-Tests, Mutanten-Probe.

## Verlauf

- **2026-12-11** — angelegt bei der Orchestrierung der Nachtläufe vom 2026-12-10 ([Protokoll](../pm-sitzung-2026-12-10-merge.md)).
- **2026-12-11** — Spur b ([Protokoll](../pm-sitzung-2026-12-11-b.md)): am Code reproduziert (vier Fälle, erwartet `400`/`409`,
  gemessen **500** auf der Verweis-Seite, Stand `1c6f01fe`), allein gegrillt (Defekt, Freigabe 1) und geschätzt.
- **2026-12-11** — gebaut. AK 1 → `BuendelLoeschenWettlaufTests.Klassenarbeit_Anlegen_Mit_Buendel_…`, M1 (`KlassenarbeitenController.cs:138,167`
  ohne Sperre) → rot. AK 2 → `…Klassenarbeit_Uebung_Zuweisen_…`, M3 (`:299,307`) → rot. AK 3 → `…Ziel_Mit_Uebungs_Etappe_…`, M5
  (`ObjectiveService.cs:159,196`) → rot. AK 4 → `…Uebungs_Etappe_Hinzufuegen_…`, M6 (`:246,264`) → rot. AK 5 → M10 (`:167`),
  M12 (`:307`) gegen `KlassenarbeitenTests`, M13 (`ObjectiveService.cs:196`), M14 (`:264`) gegen `ObjectiveTests` → je rot.
  AK 6 (Review 🟢-1, erwartet `200`, gemessen vorher **500** UNIQUE) → `…Doppeltes_Zuweisen_Derselben_Uebung_…`, M4 (`:303` ohne
  Neuladen) → rot. AK 7 → Bestandsklassen grün. Mutanten-Probe (Debug, nach dem letzten Code-Edit, Tabelle im [Protokoll](../pm-sitzung-2026-12-11-b.md)). `pugling-reviewer`: 🟡-1 (Fach der Klassenarbeit) → B-1711, 🟢-1 hier behoben.
- **2026-12-12** — abgenommen (Spur b, Sprint 1, [Protokoll](../pm-sitzung-2026-12-11-b.md)). Rollengang: Vater an der Kopie (Port 5202, nach dem letzten Edit gestartet, `rollengang.py`): Klassenarbeit mit Bündel gegen Übung löschen 15 Runden – 9× `400 invalid_reference`/`204`, 6× `201`/`409 exercise_in_use`; Ziel mit Übungs-Etappe gegen Übung löschen 15 Runden – 10× `201`/`409`, 5× `400`/`204`; kein `500`, Server-Log ohne `ERR`. Volle Suite `dotnet test Pugling.sln -c Release` 3521/3521 bestanden; `exit=1` allein aus der Abdeckungs-Ratsche (`EndpointCoverageGuard`: 364 berührt statt 362, `TestResults/endpoint-coverage.txt` „0 offen“) – steht schon auf der Basis `1c6f01fe` (Spur c maß dasselbe ohne Route im Diff), dieser Diff fügt keine Action hinzu; nicht nachgezogen, Wert nach dem Gesamtmerge setzen.
- **2026-12-12** — Nachschau (Spur a, Sprint 1): `bcf8dfc5` gelesen – Schreiber auf `Exercise` unter der Sperre geprüft (Klassenarbeit anlegen/zuweisen, Ziel, Etappe), in Ordnung. Den Nachzug (`PullInAsync`) hatte der Sprint richtig als B-1712 ausgelagert, das ist kein Entgehen.
- **2026-12-12** — nachgeschaut im Nachtlauf Spur b ([Protokoll](../pm-sitzung-2026-12-12-b.md), `pugling-reviewer`, nur gelesen): AKs am Code: jeder Schreiber der gesperrten Beziehungen nimmt die Sperre vor der Prüfung und schreibt danach fest (`KlassenarbeitenController.Create:138→167`, `AssignExercises:299-307`, `ObjectiveService.CreateAsync:159→196`, `AddKeyResultAsync:246→264`); Wettlauf-Test startet beide Anfragen vor dem ersten `await`. **Befund 🟢:** Klassenarbeit/Ziel vor der Sperre gelesen → [B-1742](B-1742-loeschen-waehrend-zuweisen-gibt-500.md).
