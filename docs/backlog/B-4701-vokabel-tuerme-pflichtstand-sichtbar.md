---
tags: [typ/story, status/in-arbeit]
aliases: []
status: in-arbeit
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

## Entscheidungen (Spur g, 2026-12-15)

1. **Teilen in drei Schichten:** Server (hier gebaut), Godot-Anzeige → [B-5201](B-5201-godot-pflicht-level-anzeige.md) (Handy), Tagesmission-Zeile im Kinder-Web → [B-5202](B-5202-tagesmission-pflicht-level.md). Kosten: die Story ist erst mit allen dreien nutzbar; Vorteil: API-First, der Server ist abnehmbar.
2. **Felder an `TowerGamePosition` und `TowerRunEndResult`: `LevelsRequired`/`LevelsPassed`** (additiv, Default 0). 0 required = Level zählen hier nicht (Anrechnung aus, getippter Test, Vorstufe, freie Position). Die Regel teilt sich `TowerLevelCredit.ProgressAsync` mit der Pflichtprüfung – Anzeige und Erfüllung können nicht auseinanderlaufen. Das Level-Ende rechnet **nach** dem Speichern, der eigene Lauf zählt mit.

## Verlauf (Spur g, 2026-12-15)

- Freigabe des Nutzers (Autonomer Modus) 2026-12-15, Entscheidung nach Empfehlung des Agenten. Server gebaut (d8d6e94a, N+1 im Review behoben). `TowerLevelDutyTests` 8/8 (neuer Fall `Das_Spiel_Nennt_Bestandene_Und_Geforderte_Level`), TowerGame 28/28, Wächter/Vertrag 108/108. Rote Probe: Level-Ende liefert (0,0) → erwartet (2,1), gemessen (0,0). Backend-Review: 🟡 Periode an Tagesplaner-Tagen → [B-5208](B-5208-tower-level-periode-tagesplaner.md) (Defekt, nicht behoben), 🟡 N+1 behoben. Bleibt `in-arbeit`: Anzeige in Godot und Tagesmission offen (B-5201/B-5202), B-5208 vorher.
- **2026-12-17** (Nachtlauf a) — Freigabe des Nutzers (Autonomer Modus) 2026-12-17, Entscheidung nach Empfehlung des Agenten. Nachgeprüft: Server steht, Anzeigen hängen an B-5201 (Godot, Handy) und B-5202; nichts zu tun. Bleibt `in-arbeit`.
