---
tags: [typ/story, status/idee]
aliases: []
status: idee
prio: P3
art: Wunsch
groesse: ""
wo: "beides"
migration: nein
vertragsbruch: nein
quelle: B-852
unverifiziert: false
grund: ""
ersetzt_durch: []
---

# B-4701 · Vokabel-Türme: das Kind sieht, wie viele Level seine Pflicht noch braucht

Folge aus [B-852](B-852-vokabel-tuerme-pflicht-anrechnung.md): hat eine Position „Level je Test“ > 0, weiß das Kind im Spiel
(Positionsliste, Level-Ende) und in der Tagesmission nicht, dass ein Level die Pflicht erfüllt und wie viele noch fehlen. Der
Server kennt die Zahl (`TowerLevelCredit`); sie müsste als „bestanden/gefordert“ in `tower-game` (Übersicht und Run-Ende) und an der
Positionszeile der Tagesmission erscheinen. Nicht Teil von B-852, weil es neue Antwortfelder an `TowerGameOverview`/`TowerRunEndResult`
und Godot-Anzeige braucht (Handy-Abnahme, B-851).

## Verlauf

- **2026-12-15** — angelegt aus B-852 Entscheidung 8 (Nachtlauf r4 / Spur E).
