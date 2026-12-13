---
tags: [typ/story, status/idee, bereich/turmspiel, rolle/student]
aliases: []
status: idee
prio: P3
art: Defekt
groesse: ""
wo: game
migration: ""
vertragsbruch: ""
quelle: Nachtlauf d 2026-12-13 (docs/pm-sitzung-2026-12-13-d.md), GDScript-Review Sprint 241
unverifiziert: true
grund: ""
ersetzt_durch: []
entgangen_bei: []
wartet_auf: ""
---

# B-1815 · Turmspiel: Schilder-Layout – Rechenlast im Gedränge und was der Smoke nicht sieht

Bewusst aus Sprint 241 (B-1811) herausgelassen: das Sprint-Ziel (kein Schild auf einem anderen, auf HUD, Knopf oder
Held) hält ohne diese Punkte; sie stammen aus dem GDScript-Review.

1. **Rechenlast.** `LabelLayout.place` prüft ein Schild ohne freien Platz an allen 200 Kandidaten (50 Schritte × 4
   Richtungen) gegen jede belegte Fläche – jedes Bild. Bei ~30 Flächen und 5–10 festsitzenden Schildern sind das
   30 000–60 000 `grow`/`intersects` je Bild; am Handy womöglich spürbar. Ungemessen. Billige Abhilfe: `_on_screen`
   vor `_collides` prüfen, die Schleife abbrechen, sobald alle vier Richtungen den Bildschirm verlassen haben.
2. **Blinder Fleck des Smokes.** `_check_signs_apart` misst `plan().signs()`, nicht das Gezeichnete: unterschätzte
   `bounds` (Pfeilspitze des Randabzeichens 12 px, Stufenring 2 px) sieht er nicht. Die Breite des
   „▲ Verbessern"-Schilds und die leere Aufheben-Liste sind in Sprint 241 repariert, aber ebenfalls **ungemessen**.
3. **Ungeprüfte Regeln.** `REACH` (300 px) und `GAP` (3 px) hält kein Test; `LabelLayout.taken()` ist unbenutzt.

## Akzeptanzkriterien (Entwurf)

- Ein Bild mit 10 festsitzenden Schildern kostet am Handy messbar keine Bildrate (Zahl im Verlauf).
- Je ein Regeltest für „ein freier Platz weiter als 300 px wird nicht genommen" und „zwei Schilder halten `GAP`".
