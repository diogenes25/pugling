---
tags: [typ/protokoll, bereich/turmspiel]
---

# PM-Sitzung 2026-12-17, Nachtlauf Spur a (Turmspiel/Arcade)

Branch `claude/nachtlauf-2026-12-17-a-db62a2`. Freigabe des Nutzers (Autonomer Modus) 2026-12-17, Entscheidung nach Empfehlung des Agenten.

## Ergebnis in einem Satz

Nichts neu gebaut: in dieser Spur ist alles Baubare schon gebaut, der Rest braucht Godot, das Handy oder das Dad-Modell. Geprüft, nachgetragen und B-5210 geteilt.

## Randbedingung

- Auf dieser Maschine gibt es keine Godot-Konsole (`GODOT=…` für `game/tests/run_tests.gd`, `smoke_*`, `rote_probe.sh`). GDScript blind zu ändern riskiert einen Ladefehler im Spiel der Söhne, darum wurde keine Zeile in `game/` angefasst.
- Das Dad-Paket (B-1035) liegt nicht im Repo: unter `game/assets` nur `kaykit/`.

## Je Story

| Story | Stand | Prüfpunkt |
| --- | --- | --- |
| B-5216 (P1) | `in-arbeit`, wartet auf Handy | Migration `TowerFreeRun` steht; `TowerFreeRunTests` + `TowerLevelDutyTests` 18/18 grün. Review-Punkt Strike-Schutz am Code geschlossen: `DailyTaskStrikeService.cs:100–104` filtert `PlanPositionId != null`. |
| B-852 | `in-arbeit` | `TowerLevelsPerTest` samt Migration, Controller und `TowerLevelCredit` stehen; „gebaut“ fehlte im Verlauf. |
| B-851, B-4701, B-779, B-5211 | `in-arbeit` | Abnahme am Gerät bzw. Browser-Rollengang offen. |
| B-1045, B-1050, B-4702, B-5201, B-1035, B-1813 | unverändert | Godot/Handy/Modell fehlen. |
| B-5210 | `idee`, geteilt | XL; neu B-6101 (Pack, Server), B-6102 (Sync, Server, Migration), B-6103 (Spiel/Web, Gerät). |

## Zähler und Migrationen

- Fünfer-Zähler: 0 (keine Code- oder Teständerung).
- Migrationen: keine neue. Bereits vorhanden und von Vorläufen an Kopien geprobt: `TowerFreeRun`, `TowerLevelsPerTest`.
- Neue Routen oder Pflichtzeilen in Wächtern: keine.

## Offen

- Handy-Runde mit dem Testjungen für B-5216 (-1-Eintrag in der Wortwahl, Schreib-Upgrades im Freilauf).
- Godot-Konsole für diese Maschine bereitstellen, sonst bleibt jede Spiel-Story blind.

## Retro-Vorschlag

Ein Spur-Brief mit lauter Gerätestories sollte vorab prüfen, ob `GODOT` gesetzt ist, und sonst die Spur auf Backend-Anteile (B-6101/B-6102) umlenken.
