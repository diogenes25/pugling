---
tags: [typ/story, status/idee, bereich/katalog, rolle/creator, rolle/supervisor]
aliases: [Weitere Prüfen-dann-Schreiben-Stellen]
status: idee
prio: P3
art: Defekt
groesse: ""
wo: backend
migration: nein
vertragsbruch: nein
quelle: docs/pm-sitzung-2026-12-11-b.md
unverifiziert: true
grund: ""
ersetzt_durch: []
entgangen_bei: []
wartet_auf: ""
---

# B-1713 · Drei weitere Prüfen-dann-Schreiben-Stellen gegen ein Löschen im Katalog

Hinweise aus dem Review von Sprint 1 der Spur b vom 2026-12-11 (`pugling-reviewer`, 🟢), am Code gelesen, nicht
nachgestellt. Dieselbe Familie wie [B-1690](B-1690-buendel-und-keyresult-gegen-uebung-loeschen.md),
[B-1710](B-1710-unit-und-reihe-loeschen-gegen-position-anlegen.md), [B-1711](B-1711-fach-loeschen-gegen-etappe-anlegen.md):

1. **Stundenplan-Eintrag gegen Fach-Löschen:** `TimetableController` (Anlegen, ~Z. 46–61) prüft das Fach außerhalb der
   Sperre; ein Fach-Löschen dazwischen lässt den Insert am Fremdschlüssel (`TimetableEntry → Subject`, Restrict) scheitern.
   Kein 500 – der pauschale `catch (DbUpdateException)` macht daraus `409 timetable_slot_taken`, also **der falsche Grund**
   („Platz belegt“ statt „Fach weg“). `SchoolTimetableService` (~Z. 62–76) antwortet in derselben Lage
   `concurrency_conflict` – vertretbar.
2. **Übung anlegen gegen Unit-Löschen:** `ExerciseControllerBase` (Anlegen, ~Z. 147) und `WeakWordReviewService` (~Z. 106)
   prüfen die Unit vor ihrer eigenen Transaktion; ein Unit-Löschen dazwischen → Fremdschlüssel → 500 beim Creator. Der
   Creator läuft hier nur gegen sich selbst (eigene Unit).
3. **Reihe anlegen/ändern gegen Fach-Löschen** (selbst gefunden beim Messen von B-1711, nicht vom Reviewer):
   `TextbookSeriesController` (~Z. 114) prüft das Fach vor dem Speichern ohne Sperre. Ein Fach-Löschen dazwischen lässt
   das Speichern am Fremdschlüssel der Reihe auf das Fach scheitern (500), oder – wenn es danach kommt – eine Reihe mit
   Übungen ohne Fach zurück, was B-404 verbieten will.

Vor dem Bau nachstellen (Muster `FachLoeschenWettlaufTests`, `UnitLoeschenWettlaufTests`). Nicht in Sprint 1: das
Sprint-Ziel (kein 500 zwischen Löschen und Verweisen des Vaters) ist ohne sie erfüllt – Punkt 1 ist kein 500, Punkt 2
und 3 sind Creator-Wege.

## Verlauf

- **2026-12-11** — angelegt in Spur b ([Protokoll](../pm-sitzung-2026-12-11-b.md)) aus dem Review von Sprint 1.
