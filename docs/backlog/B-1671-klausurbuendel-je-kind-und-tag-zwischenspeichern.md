---
tags: [typ/story, status/idee, bereich/training, rolle/student]
aliases: []
status: idee
prio: P3
art: Aufräumen
groesse: ""
wo: backend
migration: nein
vertragsbruch: nein
quelle: docs/pm-sitzung-2026-12-10-c.md
unverifiziert: true
grund: ""
ersetzt_durch: []
wartet_auf: ""
---

# B-1671 · Klausur-Bündel je Kind und Tag im Request zwischenspeichern

Abgetrennt aus [B-1570](B-1570-friedrich-sprint-restpunkte-aus-den-reviews.md) (Punkt 1), weil es im Nachtlauf vom
2026-12-10 im Revier der Spur b (Robustheit Lernen/Plan) lag.

`PositionPlayService.NewContentFirstAsync` läuft in `DueItemIndicesAsync` je Position mit wirksamer Kappe und stellt dabei je
2–3 Abfragen (`ClassTestBundlesInWindowAsync`); das läuft in jedem `ComputeChildDayAsync` (Truhe, Bonus, Heute, Queue).
Vorschlag aus dem Review: die Bündel je (Kind, Tag) im Request zwischenspeichern. Erst messen, ob es spürbar ist.

## Verlauf

- **2026-12-10** — abgetrennt im Nachtlauf Spur c ([Protokoll](../pm-sitzung-2026-12-10-c.md)).
