---
id: B-5209
titel: Turmspiel zahlt Münzen auch auf Auftragspositionen (B-1761 lückenhaft)
status: abgenommen
prio: P3
art: defekt
wartet_auf: ""
---

# B-5209 · Turmspiel zahlt Münzen auch auf Auftragspositionen (B-1761 lückenhaft)

Fund aus dem Merge-Review 2026-12-15 (nicht am Code belegt): B-4502 macht Auftragspositionen in `ExtraTrainingService` und
`MixedReviewService` punktfrei (B-1761). `TowerGameService` zahlt einen gewonnenen Level in Münzen
(`CoinsPerWin`, Tageskappe) und prüft keine Auftragspositionen. Erst am Code prüfen; falls zutreffend per Test festnageln
und im Turmspiel ebenfalls punktfrei halten.

Zweiter Fund: `TowerGameService`-Overview ruft `TowerLevelCredit.ProgressOnAsync` je Position (N+1); Runs je
`PlanPositionId` gruppiert zählen.

## Verlauf

- 2026-12-16: Erster Fund am Code bestätigt und behoben: `TowerGameService.EndAsync` zahlt auf Auftragspositionen keine Münzen mehr (Level zählt weiter, Trophäen/Gems unberührt). Test `GewonnenAufAuftragsposition_ZahltKeineMuenzen_ObwohlDerLevelZaehlt`, rote Probe: ohne die Prüfung fällt er (1 von 1). `TowerGame`/`TowerLevelDuty` 49/49 grün; volle Suite nicht erneut gefahren.
- 2026-12-16: N+1 behoben: `TowerLevelCredit.ProgressOnManyAsync` liest die Läufe aller Positionen mit einer Abfrage. Probe: Positionen vermischen → fällt (1 von 2). Zeitraum je Position nur bei gemischter Daily/Weekly-Liste relevant, nicht festgenagelt.
