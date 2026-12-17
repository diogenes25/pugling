---
tags: [typ/story, status/idee]
aliases: []
status: idee
prio: P3
art: Wunsch
groesse: ""
wo: "game"
migration: ""
vertragsbruch: ""
quelle: B-851
unverifiziert: false
grund: ""
ersetzt_durch: []
---

# B-4702 · Turmspiel: Trophäen-Übersicht am Spielende passt nicht zum Spiel-UI

Rückmeldung des Nutzers aus der Handy-Runde vom 2026-12-15 (Lauf mit Aufgabe `GaveUp`, 8/9 richtig): Die
Trophäen-Übersicht am Ende des Spiels ([result.gd](../../game/screens/result.gd)) sieht nicht schön aus und
fügt sich nicht in die Optik der übrigen Spiel-Oberfläche. Zu klären: welche Elemente stören (Layout,
Farben, Schrift, Abstände), und ob die Anzeige an Karten/Helden-Stil des Spiels angeglichen wird.
Akzeptanz: Screenshot-Vergleich Ergebnisbildschirm vs. Heimbildschirm auf dem Gerät.

## Entscheidungen

Entscheidet wie der Vater (Autonomer Modus), nach Empfehlung des Agenten:

1. **Erst sehen, dann gestalten:** die Beschwerde nennt kein Element („sieht nicht schön aus“), Godot läuft hier nicht, die Akzeptanz ist ein Geräte-Screenshot. Ein blinder Umbau von `result.gd` (GDScript, unbeprüfbar) riskiert einen Ladefehler im Spiel des Sohnes. *Kosten:* der Bildschirm bleibt bis zur nächsten Handy-Runde unverändert.
2. **Richtung, wenn gebaut wird:** die Punktezeilen (reine `add_text`-Zeilen) in eine Karte im Stil von `UiKit.card`/`NIGHT` fassen, Belohnungen weiter als `Chip`s, Fortschrittsbalken beibehalten; Abstände und Schriftstufen (34/24/22) auf wenige Stufen verdichten. *Kosten:* Gerätetest nötig.

## Verlauf

- **2026-12-15** (Nachtlauf h) — Freigabe des Nutzers (Autonomer Modus) 2026-12-15, Entscheidung nach Empfehlung des Agenten. Nicht gebaut, Status `idee`, `wartet_auf`: Screenshot des Ergebnisbildschirms vom Gerät mit Markierung der störenden Elemente (Handy-Probe, Spur-Grenze).
- **2026-12-17** (Nachtlauf a) — Freigabe des Nutzers (Autonomer Modus) 2026-12-17, Entscheidung nach Empfehlung des Agenten. Nachgeprüft: `wartet_auf` (Geräte-Screenshot mit Markierung) unverändert; Entscheidung 1 gilt, nicht angefasst.
