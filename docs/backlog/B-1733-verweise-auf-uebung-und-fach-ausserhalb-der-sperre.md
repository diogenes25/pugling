---
tags: [typ/story, status/idee, bereich/katalog, rolle/creator, rolle/supervisor]
aliases: [Verweise auf Übung und Fach außerhalb der Sperre]
status: idee
prio: P3
art: Defekt
groesse: ""
wo: backend
migration: nein
vertragsbruch: nein
quelle: docs/pm-sitzung-2026-12-12-a.md
unverifiziert: true
grund: ""
ersetzt_durch: []
entgangen_bei: [B-1710, B-1711, B-1732]
wartet_auf: ""
---

# B-1733 · Noch mehr Schreiber prüfen Übung oder Fach außerhalb der Sperre

Fund aus dem Review von Sprint 2 der Spur a vom 2026-12-12 (`pugling-reviewer`, außerhalb des Diffs). Der Reviewer
hat den Code gelesen, nachgestellt ist der Fund nicht. Die Form ist dieselbe wie bei
[B-1732](B-1732-weitere-katalog-verweise-ausserhalb-der-sperre.md): Der Schreiber prüft den Verweis ohne Sperre und
speichert danach. Läuft das Löschen dazwischen, trifft sein Einfügen den Fremdschlüssel, und der Schreiber antwortet
mit 500.

- `HomeworkController` (Z. 50) prüft das Fach mit `AnyAsync`, danach fügt `HomeworkService.CreateAsync` ein.
- `ExerciseGrantsController.Add` (Z. 62–79): Die Übung wird über `EnsureOwnerAsync` geprüft, danach entsteht ein
  `ExerciseGrant`. Der Weg rennt gegen das Löschen von Übung, Unit und Reihe.
- `ExerciseRatingsController` (Z. 118, `UpsertAsync` Z. 98–110): Prüfung der Übung, danach ein `ExerciseRating`.
- `TagsController` (Z. 205–210): Die Übungs-Ids werden auf Existenz geprüft, danach entstehen `ExerciseTag`s.
- `RemarksController` (Z. 191 → 206): Dev-Werkzeug, niedrigste Priorität.
- Noch nicht gelesen: `SchoolHomeworkImportService` (Z. 49), `SchoolTimetableService` (Z. 65) und
  `SubjectLevelService` (Z. 57).

Vor dem Bau ist jeder Weg mit `DeleteInWriteWindow` nachzustellen. Der Angriffsplan folgt B-1713/B-1732. Den
vollständigen Satz der betroffenen Schreiber liefert erst das Modell, über die Fremdschlüssel auf die vier Entitäten.
Dazu gehört Retro-Vorschlag (EA) im Protokoll.

## Verlauf

- **2026-12-12** — angelegt in Spur a ([Protokoll](../pm-sitzung-2026-12-12-a.md)) aus dem Review von Sprint 2.
