---
tags: [typ/story, status/idee, bereich/turmspiel, rolle/student]
aliases: [Turmspiel-Held gleitet nicht um Hindernisse]
status: idee
prio: P2
art: Defekt
groesse: ""
wo: "game"
migration: ""
vertragsbruch: ""
quelle: "Emulator-Runde 2026-11-28, Karte Lichtung; Hindernisliste der Karte per Skript ausgegeben"
unverifiziert: true
grund: ""
ersetzt_durch: []
entgangen_bei: []
nachgeschaut: ""
---

# B-1046 · Turmspiel: der Held bleibt frontal an Lager-Kisten und Türmen stehen

Läuft der Held gerade auf ein rundes Hindernis zu, bleibt er stehen, statt daran entlangzugleiten. In der Runde
passierte das dreimal: vom Startpunkt nach Nordosten, an der Wegecke nach Süden und frontal vor einem Turm. Zwei der
drei Hindernisse waren Lager-Waren, die auf dem Bildschirm winzig sind (eine Kiste, ein Fass), aber einen Kreis von
gut einer Einheit sperren – man sieht nicht, woran man hängt.

**Am Code:**

- `Hero.move` (`game/heroes/hero.gd`) versucht den ganzen Schritt, dann nur x, dann nur y. Trifft der Held einen
  Kreis frontal, sind alle drei gesperrt.
- Die Karte Lichtung sperrt für das Lager u. a. (20.4, 14.3) und (25.6, 14.3) mit Radius 0,6
  (`MapBuilder._add_store`), dazu kommt der Heldenradius 0,45. Der Startpunkt liegt bei (19, 16) – die erste Kiste
  steht zwei Einheiten daneben.

**Richtung:** am Hindernis tangential weitergleiten; prüfen, ob die kleinen Lager-Waren überhaupt sperren müssen.

## Verlauf

- **2026-11-28** — Idee aufgenommen aus der Emulator-Runde.
