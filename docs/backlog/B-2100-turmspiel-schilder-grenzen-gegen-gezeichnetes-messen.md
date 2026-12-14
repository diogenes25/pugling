---
tags: [typ/story, status/abgenommen, bereich/turmspiel, rolle/student]
aliases: []
status: abgenommen
prio: P3
art: Aufräumen
groesse: ""
wo: game
migration: ""
vertragsbruch: ""
quelle: B-1815 Punkt 2 (Nachtlauf A 2026-12-14)
unverifiziert: false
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
- **2026-12-14** (Nachtlauf 3/a) — Freigabe des Nutzers (Autonomer Modus) 2026-12-14, Entscheidung nach Empfehlung des Agenten. Am Code geprüft: die Behauptung stimmt. **Entscheidung 1:** jede `_draw_tower`-Stelle meldet ihr gemaltes Rechteck in `TowerSign.drawn`; `TowerSign.escaped()` vergleicht mit `bounds + offset` (0,5 px Antialiasing); `_check_signs_apart` liest das vor `plan()`. *Kosten:* ein Feld je Schild, vier Anhänge je Frame. Gebaut. **Gemessen** (Szenarien `_store`, `_upgrade_at_tower`): vorher 2 von 18 bzw. 2 von 17 Flächen außerhalb – Stufenring des Abzeichens 2,5 px links/oben (Plan 27, gemalt 29,5) und Pfeilspitze des Randabzeichens (Plan ±34, Spitze 46); beides behoben (`grow 30`, `ARROW_TIP`), danach 0 von 18/17. 3 Regeltests zu `escaped()` (214 → 217 grün).
