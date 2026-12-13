---
tags: [typ/story, status/idee, bereich/backend, rolle/student]
aliases: [Kind löscht Tag, während der Vater ihn an eine Klassenarbeit hängt]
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
entgangen_bei: [B-1742]
wartet_auf: ""
---

# B-1782 · Das Kind kann ein Tag löschen, das gerade Klassenarbeits-Stoff wird

`TagsController.Delete` (`:137-146`) prüft über `ClassTestLockAsync` (`:56`) ohne Schreibsperre, ob das Tag an einer Klassenarbeit hängt. Verknüpft der Vater per `LinkTag` genau dazwischen (seit B-1742 unter der Sperre), löscht das Kind ein Tag, das schon Stoff der Klassenarbeit ist – eine Grenze, die nur an einem Ende gilt (Muster B-543). Kleines Fenster. Vorschlag: Sperre vor `ClassTestLockAsync` im Löschen.

## Verlauf

- **2026-12-13** — angelegt aus dem Review von Sprint 210 (Spur a, [Protokoll](../pm-sitzung-2026-12-13-a.md),
  `pugling-reviewer`, 🟢, außerhalb des Diffs), am Code gelesen, nicht nachgestellt.
- **2026-12-13** — Vater delegierte die Entscheidung an Claude: **bauen**, zuletzt (kleinstes Fenster; eine Löschsperre, die nur an einem Ende gilt, deckt die Senke B-1784 nicht).
