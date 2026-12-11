---
tags: [typ/story, status/idee, bereich/qualitaet]
aliases: []
status: idee
prio: P3
art: Defekt
groesse: S
wo: backend
migration: nein
vertragsbruch: nein
quelle: docs/pm-sitzung-2026-12-10-a.md
grund: ""
ersetzt_durch: []
entgangen_bei: [B-1447]
wartet_auf: ""
---

# B-1651 · `DayPreviewTests` kippt zwischen 0 und 1 Uhr deutscher Zeit

`backend/Pugling.Api.Tests/DayPreviewTests.cs:16` nimmt „morgen“ als `DateOnly.FromDateTime(DateTime.UtcNow).AddDays(1)`.
Der Server rechnet „heute“ und „morgen“ im deutschen Lerntag (`LearningDay`, B-730). Zwischen 23:00 und 24:00 UTC (im
Winter 0–1 Uhr in Berlin) zeigen beide auf verschiedene Tage.

**Beobachtet** im Nachtlauf a (2026-12-11): die volle Suite lief 23:35–00:18 UTC; `Morgen_Zeigt_Faecher_Mit_Thema_Aus_Der_Schule_Sonst_Aus_Der_Unit`
fiel mit erwartet 3 / gemessen 1 (`DayPreviewTests.cs:103`). Allein wiederholt um 01:25 Berlin: 5 von 5 grün.

Dieselbe Familie wie B-1470 (UTC-Specs) und B-1591 (`PflichtMalusTests`).

**Vorschlag:** den Test auf die `TestClock` der Fabrik stellen (`Clock.FreezeAt`) oder „morgen“ über `LearningDay` bilden.

## Verlauf

- **2026-12-11** — angelegt (Nachtlauf a, Fund beim Suitenlauf nach Sprint 1; nicht im Diff des Sprints, ohne Zählung).
