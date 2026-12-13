---
tags: [typ/story, status/ausformuliert, bereich/turmspiel, rolle/student]
aliases: []
status: ausformuliert
prio: P3
art: Frage
groesse: ""
wo: game
migration: nein
vertragsbruch: nein
quelle: B-1047 (geteilt im Nachtlauf d 2026-12-13, docs/pm-sitzung-2026-12-13-d.md)
grund: ""
ersetzt_durch: []
entgangen_bei: []
wartet_auf: "Vater: Vorrang von Banner und Meldezeile"
---

# B-1812 · Turmspiel: Banner und Meldezeile stehen zugleich

Teil 2 von [B-1047](B-1047-turmspiel-schilder-ueberdecken-sich.md) (dessen Punkt 5).

## User Story

Als **Sohn** möchte ich eine Meldung nach der anderen lesen, damit mir „Turm steigt auf Stufe 2!“ nicht unter
„Welle 2 geschafft!“ entgeht.

## Ist-Stand am Code (main `515597ff`)

- `game/ui/controls.gd:222–231` (`say`): Meldezeile bei 16 % der Höhe, 2,6 s sichtbar, dann 0,5 s Ausblenden.
- `controls.gd:236–248` (`announce`): großes Banner bei 30 % der Höhe, ersetzt ein laufendes Banner sofort.
- Aufrufer: `level/feedback.gd` – `say` bei jeder Antwort (`:93–105`), Turm-Aufstieg (`:100`, `:119`), Rang
  (`:135`), Tragkraft (`:142`); `announce` bei Welle (`:146`, `:165`, `:167`), Rang (`:134`), Tragkraft (`:140`),
  Rekord (`:174`). Rang und Tragkraft rufen **beide** – dieselbe Nachricht steht zweimal da.
- Räumlich überlappen Banner und Meldezeile nicht (16 % vs. 30 %); das Problem ist, dass zwei Meldungen
  gleichzeitig um den Blick konkurrieren.

## Die echte Lücke

Es gibt keine Regel, welche Meldung wartet. „Nacheinander“ heißt: eine von beiden kommt später – und die Meldezeile
trägt die unmittelbare Antwort auf das Zuordnen („Richtig!“/„Falsch – …“), die man nicht verzögern will.

## Offene Punkte (Frage an den Vater – im Nachtlauf nicht entscheidbar, Freigabe 1)

1. Wartet ein zweites **Banner**, bis das erste ausgeblendet ist (Warteschlange), oder ersetzt es es wie heute?
2. Was hat Vorrang, wenn Banner und **Meldezeile** zugleich kommen: wartet die Meldezeile (Antwort kommt bis zu
   2,8 s später), wartet das Banner, oder bleibt beides und nur die Doppelung bei Rang/Tragkraft fällt weg?
3. Darf das Banner kleiner werden oder höher rücken, damit es Turmschild und Held nicht verdeckt?

## Akzeptanzkriterien (Entwurf)

1. Nie zwei Banner übereinander; je nach Antwort auf 1 als Warteschlange.
2. Rang und Tragkraft erscheinen nicht zugleich als Banner und als Meldezeile mit demselben Inhalt.

## Verlauf

- **2026-12-12** (Nachtlauf d) — angelegt durch Teilung von B-1047 und am Code ausformuliert; angehalten: `Frage`,
  die Vorrang-Regel ist eine Produktentscheidung (Freigabe 1).
