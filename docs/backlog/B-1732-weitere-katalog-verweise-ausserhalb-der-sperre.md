---
tags: [typ/story, status/idee, bereich/katalog, rolle/creator, rolle/supervisor]
aliases: [Weitere Katalog-Verweise außerhalb der Sperre]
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
entgangen_bei: [B-1710, B-1711]
wartet_auf: ""
---

# B-1732 · Weitere Schreiber prüfen Fach, Reihe oder Unit außerhalb der Sperre

Fund aus dem Review von Sprint 1 der Spur a vom 2026-12-12 (`pugling-reviewer`, 🟡, außerhalb des Diffs), am Code
gelesen, nicht nachgestellt. Dieselbe Familie wie [B-1713](B-1713-weitere-pruefen-dann-schreiben-stellen.md) und
[B-1730](B-1730-unit-anlegen-gegen-reihe-loeschen.md): Das Löschen von Fach, Reihe und Unit sperrt
(`SubjectsController`, `TextbookSeriesController`, `SeriesUnitsController`), diese Schreiber prüfen ihren Verweis
aber davor und speichern danach:

- `StudyPlansController.Create` (Fach, Unit über `FindUnitAsync`) und `Update` – beide Fremdschlüssel `SetNull`, das
  Löschen geht also durch, und der Plan trifft beim Einfügen den Fremdschlüssel (500). Weg des **Vaters**.
- `TextbooksController.Create`/`Update` (Fach, Reihe, Unit).
- `CreatorProfilesController.Create`/`Update` (Fach, Reihe).
- `ExerciseCategoriesController.Create` (`SubjectExists`) und `GrammarTopicsController.Create` (Fach).

Vor dem Bau nachstellen mit `DeleteInWriteWindow` (je ein Fall in `KatalogLoeschenFensterTests`). Angriffsplan wie
B-1713: Transaktion vor die Prüfung, `CommitAsync` nach dem Speichern. Nicht in Sprint 1 der Spur a: das Sprint-Ziel
nennt die dort gebauten Schreiber, und die Probe braucht je Schreiber einen eigenen Fall.

## Verlauf

- **2026-12-12** — angelegt in Spur a ([Protokoll](../pm-sitzung-2026-12-12-a.md)) aus dem Review von Sprint 1.
