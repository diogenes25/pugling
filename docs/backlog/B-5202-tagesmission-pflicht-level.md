---
tags: [typ/story, status/idee, bereich/turmspiel, bereich/training, rolle/student]
aliases: []
status: idee
prio: P3
art: Wunsch
groesse: S
wo: beides
migration: nein
vertragsbruch: nein
quelle: "B-4701 (Spur g, Nachtlauf 2026-12-15)"
unverifiziert: false
grund: ""
ersetzt_durch: []
wartet_auf: ""
---

# B-5202 · Tagesmission: die Positionszeile nennt „Level x von y“ für die Pflicht

Gegenstück zu [B-5201](B-5201-godot-pflicht-level-anzeige.md) im Kinder-Web: `PositionStatus` (Tagesübersicht, `PositionProgressService`) bekommt `LevelsRequired`/`LevelsPassed` aus `TowerLevelCredit.ProgressOnAsync` (B-4701), die Pfad-Zeile eines Vokabel-Knotens zeigt „Türme: 1 von 2 Level“ nur bei `LevelsRequired > 0`. Neue Felder an einem viel gelesenen Vertrag (PositionStatus) – vorher am Code `grep` über Tests/Frontend, Array-GET-Pin beachten.

## Verlauf

- **2026-12-15** — angelegt in Spur g aus B-4701 (Teil 3: Tagesmission); nicht gebaut, weil der Vertrag `PositionStatus` an vielen Stellen gepinnt ist und die Spur Sohn-Üben (f) dieselben Pfad-Dateien anfasst.
