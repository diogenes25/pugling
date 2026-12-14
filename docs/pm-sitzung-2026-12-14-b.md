---
tags: [typ/protokoll, bereich/pm]
---

# Nachtlauf b, 2026-12-14 (Spur Tagesplaner, Stichtag, Pflicht-/Tageslast-Logik)

Branch `claude/nl-1214-b-planer-bd9472`, Ausgangspunkt `main` b63b7a1d (fast-forward). Freigabe des Nutzers vom 2026-12-14:
`Wunsch`/`Frage` dieser Spur durften nach Empfehlung des Agenten entschieden werden (Zeile im `## Verlauf` jeder Story).
Kein Push, kein Merge nach main, keine Datenläufe gegen die echte DB.

## Sprint (ein roter Faden: Pflicht-/Planer-Logik stimmt mit dem überein, was das Kind sieht)

| Story | Ergebnis | Beleg |
| --- | --- | --- |
| B-1861 | gebaut, Migration `HandGebundeneVorbereitung` | rote Probe erwartet dutyUntil 08.03.2030, gemessen 03.03.2030 |
| B-1791 | gebaut (`ClassTestReadiness` ohne `HasCheckableCards`) | Suite |
| B-1700 | gebaut (Fach im Bündel-Vergleich) | rote Probe erwartet `[A]`=17, gemessen `[C]`=19 |
| B-1660 | gebaut (Cursor bei Kopie einer Antwort) | rote Probe: Cursor erwartet 1, gemessen 2 (beide Pfade) |
| B-1772, B-1639 | nur Kommentar, entschieden | – |

Entschieden ohne Bau: B-1200, B-1202, B-1639, B-1840, B-1792, B-1545, B-1638 → `verworfen`; B-1100, B-1637, B-1793 → `gegrillt`
(Bau in Vater-/Sohn-Frontend, andere Spur); B-1201 Entscheidung (Trophäen überleben, Bau im Turm-Revier); B-1153 wartet auf Messung.
Nicht angefasst: B-1205 (Vater-Widerspruch), B-1553 (zu groß, noch zu teilen), B-1577.

## Fünfer-Zähler (Sprint 1)

1. Reviewer 🔴 Testsicht schluckt Antworten ohne `itemIndex` → Wache auf „zuletzt beantwortete Frage“ verengt (zählt).
2. Reviewer 🟡 `Done` in der Bestätigung (zählt).
3. Selbst-Fund: `ErstbegegnungTests.AntwortAusserDerReihe…` rot (Cursor 0, erwartet 1) – `AdvanceCursor` zu streng, jetzt nur „Karte hinter dem Cursor“ (zählt).
Weitere: Migrationstest `AnsichtAlsKindMigrationTests` rot an neuer Spalte (4, behoben). Stand 4 von 5. Unabhängige Lastfehler im Volllauf (1800 grün, 4 rot): `SchreibwegMessungTests.Messung_Verlauf` (Zeitmessung, 2 min) und `SchreibsperreNachzugTests` blieben im Einzellauf bzw. sind nicht von dieser Spur.

## Nachschau / nachgeschaut

- B-1840: Behauptung „zwei Wahrheiten“ nachgerechnet, `PositionProgressService.cs:139-142` gegen `DailyEvaluationService.cs:355-362`: beide über `CadenceOn`.
- Reviewer: HandOverAsync behält das Flag (🟢, ohne Zählung, dokumentiert hier); PATCH mit unverändertem Bezug lässt das Flag (🟢).

## Offene Punkte / Migration

- Neue Migration: `20261213232040_HandGebundeneVorbereitung` (Spalte `PlanPositions.SourceBoundBySupervisor`, bool, Default 0); nicht an einer Kopie der Heimnetz-DB geprobt.
- Rollengang: keine UI-Änderung; Ersatz = Integrationstests. Kein Browser-Gang.

## Retro (nur Vorschlag)

Tests, die `itemIndex` weglassen, binden zu 0 – ein Pflichtfeld im Vertrag würde diese Familie abstellen.
