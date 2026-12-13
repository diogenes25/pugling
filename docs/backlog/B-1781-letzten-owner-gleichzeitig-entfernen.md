---
tags: [typ/story, status/idee, bereich/backend, rolle/creator]
aliases: [Zwei Owner entfernen sich gleichzeitig]
status: idee
prio: P3
art: Defekt
groesse: ""
wo: backend
migration: nein
vertragsbruch: nein
quelle: docs/pm-sitzung-2026-12-13-a.md
unverifiziert: true
grund: ""
ersetzt_durch: []
entgangen_bei: [B-1733]
wartet_auf: ""
---

# B-1781 · Zwei Owner, die sich gleichzeitig gegenseitig entfernen, lassen die Übung ohne Owner

`ExerciseGrantsController.Remove` (`:99-112`) zählt die Owner (`:107`, „letzter Owner bleibt“) ohne Schreibsperre und löscht danach. Entfernen zwei Owner einander gleichzeitig, sehen beide zwei Owner, beide löschen – die Übung steht ohne Owner da (Invariante gebrochen, kein 500). Vorschlag: dieselbe Transaktionsklammer wie in `Add` (B-1733).

## Verlauf

- **2026-12-13** — angelegt aus dem Review von Sprint 210 (Spur a, [Protokoll](../pm-sitzung-2026-12-13-a.md),
  `pugling-reviewer`, 🟢, außerhalb des Diffs), am Code gelesen, nicht nachgestellt.
- **2026-12-13** — Vater delegierte die Entscheidung an Claude: **bauen**, nach B-1780 (gebrochene Invariante „mindestens ein Owner“, die Senke B-1784 deckt sie nicht – es entsteht kein Fehler).
