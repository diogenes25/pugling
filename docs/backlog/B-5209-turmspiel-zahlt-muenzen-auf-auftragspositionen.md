---
id: B-5209
titel: Turmspiel zahlt Münzen auch auf Auftragspositionen (B-1761 lückenhaft)
status: idee
prio: P3
art: defekt
wartet_auf: ""
---

Fund aus dem Merge-Review 2026-12-15 (nicht am Code belegt): B-4502 macht Auftragspositionen in `ExtraTrainingService` und
`MixedReviewService` punktfrei (B-1761). `TowerGameService` zahlt einen gewonnenen Level in Münzen
(`CoinsPerWin`, Tageskappe) und prüft keine Auftragspositionen. Erst am Code prüfen; falls zutreffend per Test festnageln
und im Turmspiel ebenfalls punktfrei halten.

Zweiter Fund: `TowerGameService`-Overview ruft `TowerLevelCredit.ProgressOnAsync` je Position (N+1); Runs je
`PlanPositionId` gruppiert zählen.
