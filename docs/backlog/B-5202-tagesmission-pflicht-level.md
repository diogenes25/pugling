---
tags: [typ/story, status/in-arbeit, bereich/turmspiel, bereich/training, rolle/student]
aliases: []
status: in-arbeit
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
- **2026-12-16** — Backend und Vertrag gebaut (Nachtlauf turm): `PositionStatus` bekommt additiv `LevelsRequired`/`LevelsPassed` (Defaults 0, Positionsliste zählt nur, wo `TowerLevelsPerTest > 0`, wegen der Tagesschleife im Verlauf), Quelle `TowerLevelCredit.ProgressOnAsync` mit der Kadenz des Tages (B-5208). Test `Die_Tagesuebersicht_Nennt_Level_Der_Pflicht`. Oberfläche (Zeile „Türme: 1 von 2 Level“ im Pfad) nicht gebaut: `SohnHome.tsx` gehört der Kinder-Web-Spur, hier nur Vertrag. Neue Folgestory siehe B-5300.
- **2026-12-17** — Freigabe des Nutzers (Autonomer Modus) 2026-12-17, Entscheidung nach Empfehlung des Agenten (Spur b): Backend/Vertrag stehen (Verlauf oben), die Zeile im Pfad gehört nach B-5300 zur Kinder-Web-Spur; hier nichts weiter gebaut, bleibt `in-arbeit` bis die Oberfläche steht.
