---
tags: [typ/story, status/idee, bereich/turmspiel, rolle/student]
aliases: [Turmspiel-Rekord je Kind]
status: idee
prio: P2
art: Defekt
groesse: ""
wo: "game"
migration: ""
vertragsbruch: ""
quelle: "Emulator-Runde als Theodor nach Friedrich, 2026-11-28 (Startseite ★ 1125, Ergebnis „Rekord 1125“)"
unverifiziert: true
grund: ""
ersetzt_durch: []
entgangen_bei: []
nachgeschaut: ""
---

# B-1044 · Turmspiel: der Rekord gilt je Gerät statt je Kind

Nach Friedrichs Lauf (1.125 Punkte) meldete sich Theodor auf demselben Gerät an. Seine Startseite zeigte ★ 1125,
sein Ergebnisbildschirm „Rekord 1125“ – Friedrichs Rekord als seinen eigenen.

**Am Code:** `Records` (`game/data/records.gd`) speichert in `user://records.cfg` nur nach dem Kartentitel; das
angemeldete Kind kommt im Schlüssel nicht vor.

**Zu entscheiden:** Rekord lokal je Kind (Schlüssel um die Kind-Nummer erweitern) oder auf dem Server führen – das
zweite wäre zugleich die Grundlage für eine Bestenliste zwischen den Brüdern (offene Frage im
`docs/turm-spiel-ausbau-plan.md`).

## Verlauf

- **2026-11-28** — Idee aufgenommen aus der Emulator-Runde.
