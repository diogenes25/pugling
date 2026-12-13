---
tags: [typ/story, status/idee, bereich/turmspiel, rolle/student]
aliases: []
status: idee
prio: P3
art: Aufräumen
groesse: ""
wo: game
migration: ""
vertragsbruch: ""
quelle: B-1815 Punkt 2 (Nachtlauf A 2026-12-14)
unverifiziert: true
grund: ""
ersetzt_durch: []
entgangen_bei: []
wartet_auf: ""
---

# B-2100 · Turmspiel: Schilder-Smoke misst die geplanten Grenzen, nicht das Gezeichnete

`smoke_level._check_signs_apart` prüft `plan().signs()` – die Rechtecke, die der Overlay *annimmt* (`overlay.gd:321–335`,
`bounds`). Unterschätzt eine `bounds` das Gezeichnete (Pfeilspitze des Randabzeichens 12 px, Stufenring 2 px), sieht der
Smoke es nicht. Die Schilder werden mit `_draw` gemalt, headless gibt es keine Rechtecke zu lesen.
Möglicher Weg: die gezeichneten Rechtecke als zweite Quelle am selben Ort festhalten (jede `_draw`-Funktion meldet ihr
Rechteck zurück) und den Smoke dagegen prüfen. Abgeteilt aus B-1815, weil dessen Ziel (Regeltests für `REACH`/`GAP`,
Rechenlast gemessen) ohne dieses Stück hält.

## Verlauf

- **2026-12-14** — angelegt im Nachtlauf A (Teilung von B-1815 Punkt 2).
