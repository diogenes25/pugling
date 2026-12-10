---
tags: [typ/story, status/idee, bereich/training, rolle/student]
aliases: []
status: idee
prio: P3
art: Aufräumen
groesse: ""
wo: beides
migration: nein
vertragsbruch: nein
quelle: docs/pm-sitzung-2026-12-10-c.md
unverifiziert: true
grund: ""
ersetzt_durch: []
wartet_auf: ""
---

# B-1672 · Ob eine Position zur Truhe zählt, sagt der Server

Abgetrennt aus [B-1570](B-1570-friedrich-sprint-restpunkte-aus-den-reviews.md) (Punkt 4), weil der Server-Teil im
Nachtlauf vom 2026-12-10 im Revier der Spur b lag.

`frontend/src/sohn/NochEinmal.tsx` (`zaehltZurSperre`) bildet `PositionProgressService.RewardObligations` nach. Ein Flag je
Position vom Server (etwa `PositionStatus.countsForReward`) hielte die Regel an einer Stelle; das Frontend läse dann nur
noch das Flag.

## Verlauf

- **2026-12-10** — abgetrennt im Nachtlauf Spur c ([Protokoll](../pm-sitzung-2026-12-10-c.md)).
