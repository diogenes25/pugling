---
tags: [typ/story, status/in-arbeit, bereich/turmspiel, rolle/student]
aliases: [Schilder-Layout im Turmspiel]
status: in-arbeit
prio: P2
art: Defekt
groesse: M
wo: game
migration: nein
vertragsbruch: nein
quelle: B-1047 (geteilt im Nachtlauf d 2026-12-13, docs/pm-sitzung-2026-12-13-d.md)
grund: ""
ersetzt_durch: []
entgangen_bei: []
wartet_auf: "Vater: Runde am Handy"
---

# B-1811 · Turmspiel: Schilder liegen übereinander, auf HUD, Pause-Knopf und Held

Teil 1 von [B-1047](B-1047-turmspiel-schilder-ueberdecken-sich.md) (dessen Punkte 1–4).

## User Story

Als **Sohn** möchte ich jedes Wort und jede Bedeutung auf dem Spielfeld lesen können, damit ich beim Zuordnen nicht
raten muss, was unter einem anderen Schild oder unter dem HUD steht.

## Ist-Stand am Code (main `515597ff`)

- `game/ui/overlay.gd:56–88` (`_draw`): Buchwörter (`:56`), Turmschilder (`:75`, `_draw_tower`), Lagerschild (`:79`)
  und getragene Wörter (`:84`) werden je an ihrer projizierten Stelle gezeichnet; keine Stelle kennt die anderen.
- `overlay.gd:219–252`: das Turmschild steht 5,4 m über dem Turm; mit Stufen-Plakette (−6/−6, Radius 21) und
  „▲ Verbessern“ (bis ~49 px darüber). Steht der Held vor dem Turm, liegt die Projektion auf ihm.
- `overlay.gd:188–203` (`_draw_hud`): HUD 16,14,520×64 und Lagerzeile darunter; `controls.gd:284` legt den
  Pause-Knopf oben rechts (84×72). Ein Turmschild darf dorthin projizieren, nichts weicht aus.
- `overlay.gd:103–114`/`:141–155`: unter den Füßen des Helden die Schüsse (+22 px) und die Tragkraft (+44…+76 px).
- Off-Screen-Plakette (`overlay.gd:254–267`) am Rand, Einzug 70 px – kann unter HUD oder Pause liegen.

## Die echte Lücke

Es gibt keinen Ort, an dem entschieden wird, wo ein Schild stehen darf. Darum braucht es eine Senke: einen Planer,
der vor dem Zeichnen alle Schilder setzt.

## Entscheidungen (autonom gegrillt, Nachtlauf d, Freigabe 1 – `Defekt`; Richtung aus B-1047)

1. **Ein Planer `LabelLayout`** (`game/ui/label_layout.gd`, reine Klasse mit Regeltests): Gesperrtes wird nie
   verschoben; jedes Schild behält seinen Platz, wenn er frei ist, sonst rückt es senkrecht zur nächsten freien Stelle
   (bei gleicher Entfernung nach oben), nie aus dem Bild; weiter als 300 px rückt es nicht (sonst zeigte es auf den
   falschen Turm) und bleibt dann liegen. Kosten: ein Durchlauf je Frame über alle Schilder (wenige Dutzend).
2. **Gesperrt:** HUD und Lagerzeile, alle sichtbaren Knöpfe und Listen (`LevelControls.shown_rects`, dieselbe
   Liste, mit der der Zielstick Knöpfe erkennt), der Held vom Boden bis 2,2 m samt Schüssen und Tragkraft, und die
   Wörter über seinem Kopf.
3. **Reihenfolge der Schilder:** Turmschilder (der gewählte Turm, dann der, an dem der Held steht, dann die übrigen),
   dann das Lagerschild, dann die Buchwörter – ein Wort am Boden weicht dem Turm, nie umgekehrt.
4. Lauf- und Zielstick-Hinweise sperren nicht: dort liegt der Daumen ohnehin, und gesperrte Ecken trieben die
   Schilder vom Rand weg. Zurückgestellt – meldet die Handy-Runde es als störend, eigene Story.

## Akzeptanzkriterien

1. Zwei Schilder auf derselben Stelle stehen danach getrennt (Regeltest).
2. Kein Schild liegt auf etwas Gesperrtem: HUD, Knopf, Held mit Leisten, getragene Wörter (Regeltest + Smoke).
3. Ein Schild verlässt den Bildschirm nicht; am oberen Rand unter dem HUD weicht es nach unten aus (Regeltests).
4. Steht der Held am Turm mit „▲ Verbessern“, liegt kein Schild auf ihm, den Knöpfen oder einem anderen Schild
   (`smoke_level`, `_upgrade_at_tower`).
5. Am Handy: im Lauf ist jedes Wort lesbar (Runde des Vaters).

## Schätzung

- **Größe M**, nur `game/` (`ui/label_layout.gd`, `ui/overlay.gd`, `ui/controls.gd`, `level/level.gd`, Tests).
  Keine Migration, kein Vertrag.
- **Risiken:** ein verschobenes Turmschild zeigt nicht mehr eindeutig auf seinen Turm (Reichweite 300 px begrenzt);
  Schilder springen, wenn der Held läuft (jeder Frame plant neu) – nur am Handy zu beurteilen.
- **Angriffsplan:** Planer + Regeltests rot/grün → Overlay plant vor dem Zeichnen → Smoke-Prüfung an zwei Stellen →
  Mutanten → Export-Smoke → APK.
- **Testweg:** `run_tests.gd` (`test_label_layout.gd`), `smoke_level` (`_check_signs_apart`), `smoke_export.sh`;
  Rollengang = Handy-Runde des Vaters (nicht in diesem Lauf).

## Verlauf

- **2026-12-12** (Nachtlauf d) — angelegt durch Teilung von B-1047; `ausformuliert` → `gegrillt` → `geschaetzt` →
  `in-arbeit` (Sprint 241).
- **2026-12-12** (Nachtlauf d, Sprint 241) — gebaut: `ui/label_layout.gd` (Sperrflächen, dann je Schild der nächste
  freie Platz oben/unten/links/rechts in 6-px-Schritten bis 300 px, Abstand 3 px, nie vom Bildschirm), Overlay plant
  jedes Bild vor dem Zeichnen (HUD, Knöpfe und Listen aus `controls.shown_rects()`, Held mit Leisten, getragene Wörter
  gesperrt; Türme nach Rang: gewählt, nah, Rest).
  - AK 1 → `test_two_signs_on_one_spot_move_apart…` usw. (`tests/test_label_layout.gd`, 10 Fälle); je Fall ein Mutant
    in `tests/rote_probe.sh`, alle 10 rot am benannten Fall (10/10). Regeln 162/0.
  - AK 2 → Regeltest „nie auf Gesperrtem" + `smoke_level` `_check_signs_apart` (Sperrflächen unabhängig gemessen):
    Mutanten Suche aus 6 (Lager) / 1 (Turm) Überdeckungen, Held frei 1/0, Knöpfe frei 2/1, HUD frei 1 – rot;
    getragene Wörter frei: **ungemessen** (grün an allen Stellen).
  - AK 3 → Regeltests Rand oben / zurückgeholt / zwischen Rand und Liste seitwärts (je rot gemessen).
  - AK 4 → `smoke_level` „am bereiten Turm": 0 Überdeckungen, 6 Schilder, 7 Flächen.
  - Review (GDScript-Reviewer, general-purpose): 🟡 leere Aufheben-Liste sperrte alte Fläche → `reset_size()`;
    🟡 „▲ Verbessern" breiter als die Tafel → Pillenrechteck in die `bounds` – beide **ungemessen** (Smoke misst
    `plan()`, nicht das Gezeichnete); 🟡 Rechenlast im Gedränge → B-1815.
  - AK 5 (lesbar am Handy) bleibt der Runde des Vaters; APK gebaut, nicht installiert.
- **2026-12-14** (Nachtlauf 2/A, Härtung) — „getragene Wörter frei: ungemessen“ gemessen: `_store` legt ein Wort so, dass sein Schild genau auf der Hand-Anzeige des Helden läge (Strahl durch den Kopfpunkt auf Schildhöhe 1,1), dann `_check_signs_apart("Wort liegt unter der Hand-Anzeige")`. Basis 0 Überdeckungen (12 Schilder, 8 Flächen); Mutant „getragene Wörter nicht sperren“ (`overlay.gd`, Block der Pillen → `pass`): erwartet 1, gemessen **1 Überdeckung, rot**. Die beiden 🟡 Review-Punkte (leere Aufheben-Liste, „▲ Verbessern“-Pille) bleiben ungemessen (Smoke misst `plan()`, nicht das Gezeichnete) – nur mit Bildschirmfoto belegbar.
