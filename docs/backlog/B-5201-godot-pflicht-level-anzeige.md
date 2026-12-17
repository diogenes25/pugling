---
tags: [typ/story, status/idee, bereich/turmspiel, rolle/student]
aliases: []
status: idee
prio: P3
art: Wunsch
groesse: S
wo: godot
migration: nein
vertragsbruch: nein
quelle: "B-4701 (Spur g, Nachtlauf 2026-12-15)"
unverifiziert: false
grund: ""
ersetzt_durch: []
wartet_auf: ""
---

# B-5201 · Vokabel-Türme (Godot): „Level für die Pflicht: 1 von 2“ in Positionsliste und Level-Ende

Der Server nennt seit B-4701 `levelsRequired`/`levelsPassed` an `TowerGamePosition` (Übersicht) und `TowerRunEndResult` (Level-Ende). Diese Story zeigt die Zahl im Spiel: eine Zeile „Pflicht: 1 von 2 Level“ neben der Position und nach dem Level-Ende („Pflicht erfüllt“ bei passed ≥ required). 0 required = nichts zeigen.

Nicht in der Nacht gebaut: Godot-Szenen sind nur mit der Handy-Runde abnehmbar (Grenze des Laufs: keine Handy-Läufe).

## Verlauf

- **2026-12-15** — angelegt in Spur g aus B-4701 (Teil 2, Godot-Anzeige).
- **2026-12-17** (Nachtlauf a) — Freigabe des Nutzers (Autonomer Modus) 2026-12-17, Entscheidung nach Empfehlung des Agenten. Nachgeprüft: Server-Felder `LevelsRequired`/`LevelsPassed` stehen (B-4701, `TowerLevelDutyTests` grün); die Godot-Anzeige ist blind nicht prüfbar (kein Godot hier, Handy-Grenze). Nicht gebaut, bleibt `idee`.
