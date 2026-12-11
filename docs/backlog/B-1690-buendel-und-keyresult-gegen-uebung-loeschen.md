---
tags: [typ/story, status/idee, bereich/katalog, rolle/supervisor]
aliases: [Bündel und Kennzahl gegen Übung löschen]
status: idee
prio: P3
art: Defekt
groesse: S
wo: backend
migration: nein
vertragsbruch: nein
quelle: docs/pm-sitzung-2026-12-10-merge.md
grund: ""
ersetzt_durch: []
entgangen_bei: []
wartet_auf: ""
---

# B-1690 · Eine Übung löschen, während sie in ein Klassenarbeits-Bündel oder ein KeyResult kommt, endet vermutlich in einem 500

Hinweis aus dem Review des Merges vom 2026-12-10 (`pugling-reviewer`, 🟢), am Code gelesen, nicht nachgestellt.
[B-1602](B-1602-uebung-loeschen-gegen-position-anlegen.md) hat das Löschen einer Übung und das Anlegen einer
Plan-Position unter dieselbe Schreibsperre gelegt. `ExerciseUsageQueries.CountBlockingAsync` zählt aber auch
Klassenarbeits-Bündel und KeyResults als Nutzung, und deren Anlage nimmt die Sperre nicht:
`KlassenarbeitenController` (Anlegen und PATCH → `BuildExerciseLinksAsync`, Existenzprüfung außerhalb einer Transaktion)
und `ObjectiveService` (KeyResult anlegen/ändern). Derselbe Prüfen-dann-Schreiben-Wettlauf endet dort am Fremdschlüssel.

Vor dem Bau nachstellen (Muster: `UebungLoeschenWettlaufTests`).

## Verlauf

- **2026-12-11** — angelegt bei der Orchestrierung der Nachtläufe vom 2026-12-10 ([Protokoll](../pm-sitzung-2026-12-10-merge.md)).
