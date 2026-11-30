---
tags: [typ/story, status/abgenommen, bereich/turmspiel, rolle/student]
aliases: [Turmspiel-Held gleitet nicht um Hindernisse]
status: abgenommen
prio: P2
art: Defekt
groesse: "S"
wo: "game"
migration: "nein"
vertragsbruch: "nein"
quelle: "Emulator-Runde 2026-11-28, Karte Lichtung; Hindernisliste der Karte per Skript ausgegeben"
unverifiziert: false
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
- **2026-11-30** — **Gebaut:** `MapInfo.slide` (Hero.move ruft nur noch sie). Trifft ein Schritt einen Kreis (Turm, Burg,
  Zelt), dreht er sich entlang des Kreisrands zu der Seite, zu der er neigt, und behält seine Länge. Frontal nimmt er
  eine feste Seite, damit der Held nicht zittert. Am Kartenrand und am Wasser gleitet er wie bisher entlang einer Achse.
  **Lager-Waren:** sperren schon nicht mehr; seit dem Lager-Umbau sperrt nur das Zelt (`MapBuilder._add_store`,
  Radius 1,1). Der Teil der Story war also schon erledigt.
  - Belege: Regeltests 129/129, neu `test_hero_slide.gd` mit 5 Fällen (frontal vorbei, Seite folgt der Neigung in beide
    Richtungen, Kartenrand, eingekeilt, im Kreis kein Schritt tiefer). Rote Probe mit 6 Eingriffen in `slide`: jeder rot
    an seinem Fall. Drei brauchten einen zweiten Anlauf: „immer eine Seite“ wurde zuerst nur über eine
    Engine-Warnung rot und dann grün, weil der Test zufällig zur Standardseite neigte (jetzt beide Neigungen);
    „durchlaufen“ traf eine Zeile, die nur im Kreis erreichbar ist (eigener Fall ergänzt); der Keil-Fall stand zuerst
    selbst im Sperrkreis. `smoke_level` grün (zweiter voller Lauf); im ersten wackelten unter Last (paralleler
    Godot-Editor) Armbrust und Bogen, beide allein und auf HEAD grün.
  - **Nicht geprüft:** die Verdrahtung in `Hero.move` (kein Test fährt den Helden frontal an einen Turm) und das
    Gefühl am Daumen. **Offen für die Abnahme:** Handy-Runde: frontal an Turm und Zelt laufen.
- **2026-11-30** — **Abgenommen.** Handy-Runde (Rollengang) am Xiaomi gegen den Heimnetz-Server mit der APK
  „2026-11-30 23:36 · 68118a63“ (B-1049, B-1043, B-1044, B-1046 gemeinsam). Vorher war `tests/smoke_export.sh`
  grün: screens/writing/level mit je 0 Abweichungen. Der Vater meldete zur Prüfliste „Alles gut“, ohne Befund.
  Commit: `68118a63`. Ein `pugling-reviewer` lief nicht, weil es keine Backend-Änderung gab.
