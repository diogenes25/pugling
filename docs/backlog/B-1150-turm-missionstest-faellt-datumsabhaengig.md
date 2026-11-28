---
tags: [typ/story, status/idee, bereich/turmspiel]
aliases: [Turm-Missionstest datumsabhängig]
status: idee
prio: P2
art: Defekt
groesse: ""
wo: backend
migration: ""
vertragsbruch: ""
quelle: docs/pm-sitzung-2026-11-28-r.md#sprint-r1--ziel--umfang
unverifiziert: true
grund: ""
ersetzt_durch: []
---

# B-1150 · `TowerGameCollectTests.SpielAufgaben_WerdenAmLaufendeUeberDieMissionenAbgerechnet` fällt seit dem 2026-11-29

Im Nachtlauf R lief die volle Suite um Mitternacht über den Datumswechsel auf Sonntag, den 2026-11-29. Danach fällt der Test
zweimal hintereinander, auch allein in seiner Klasse (`Assert.Empty(Awarded())` findet eine Auszeichnung mit der Metrik
`NewWords`). Der Diff von Lauf R berührt weder Turmspiel noch Missionen. Vermutlich zählt die geseedete Mission „neue Wörter“
über einen Zeitraum, in den am Sonntag andere Antworten der Klasse fallen, oder der Test setzt einen Wochentag voraus.
Nicht untersucht, weil das Turmspiel nicht zum Revier von Lauf R gehört. Zuerst auf `main` prüfen, ob er dort ebenfalls fällt.

## Verlauf

- **2026-11-29** — angelegt im Nachtlauf R (Sprint R1, Gesamtsuite: 2776 grün, dieser eine rot, auch allein reproduziert).
