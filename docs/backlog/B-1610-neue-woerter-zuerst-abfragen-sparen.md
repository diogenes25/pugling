---
tags: [typ/story, status/idee, bereich/training]
aliases: []
status: idee
prio: P3
art: Aufräumen
groesse: ""
wo: backend
migration: ""
vertragsbruch: ""
quelle: docs/pm-sitzung-2026-12-09-merge.md
grund: ""
ersetzt_durch: []
wartet_auf: ""
---

# B-1610 · Klausurstoff zuerst: Plan- und Bündel-Abfragen je Aufruf sparen

`PositionPlayService.NewContentFirstAsync` stellt je Aufruf eine Plan-Abfrage, eine Klassenarbeits-Abfrage und je Fach eine
Bündel-Abfrage (`ClassTestBundlesInWindowAsync`, B-1563); die Tagesübersicht rechnet die Bündel in
`PositionProgressService.PreparationFirstAsync` ein zweites Mal. Kein Fehler, nur Last: bei mehreren Fächern und Positionen
wächst die Zahl der Abfragen je Seitenaufruf. Vor dem Bau messen, ob es spürbar ist.

## Verlauf

- **2026-12-10** — angelegt (Merge-Review der Nachtläufe 2026-12-09, `pugling-reviewer` Fund 5; Spur a).
