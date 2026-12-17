---
tags: [typ/story, status/gegrillt, bereich/turmspiel, rolle/student]
aliases: []
status: gegrillt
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
wartet_auf: "Handy-Runde (Befund prüfen)"
unverifiziert: false
---

# B-1813 · Turmspiel: Der Zielstick liegt in der Ecke über der Burg

Teil 3 von [B-1047](B-1047-turmspiel-schilder-ueberdecken-sich.md) (dessen Punkt 6).

## User Story

Als **Sohn** möchte ich die Burg und ihre Leben sehen, während mein rechter Daumen zielt, damit ich merke, wenn
Skelette durchkommen.

## Ist-Stand am Code (main `515597ff`)

- `game/ui/overlay.gd:182–183` (`aim_hint`): der Zielstick-Hinweis steht unten rechts, `CORNER/2` vom Rand,
  160 px über dem Boden – auf Wunsch des Vaters (2026-11-28, Brawl Stars) und bestätigt in B-1620.
- Wo die Burg auf dem Bildschirm liegt, hängt an Karte und Kamera (`level/level.gd`, Kamera folgt dem Helden);
  auf der Lichtung liegt sie im Emulator-Bild der Runde vom 2026-11-28 unten rechts.
- Die Burg-Leben stehen zusätzlich im HUD oben links (`overlay.gd:194–197`).

## Die echte Lücke

Die Ecke des Zielsticks ist eine Entscheidung des Vaters; die Lage der Burg ist eine Entscheidung der Karten. Welche
von beiden weicht, ist eine Produktfrage – und nach B-1620/B-1625 ist offen, ob der Befund vom 2026-11-28 überhaupt
noch so aussieht.

## Offene Punkte (Frage an den Vater – im Nachtlauf nicht entscheidbar, Freigabe 1)

1. Besteht der Befund am Handy noch (nach B-1620 und der neuen Knopf-Lage)?
2. Wenn ja: rückt die Kamera so, dass die Burg nicht in der rechten unteren Ecke liegt, wird der Stick-Hinweis
   durchsichtiger, oder bleibt es (die Leben stehen im HUD)?

## Entscheidungen

Entscheidet wie der Vater (Autonomer Modus), nach Empfehlung des Agenten:

1. **Ohne Handy-Befund keine Änderung.** Die Frage 1 („besteht der Befund noch?“) ist nur am Gerät zu beantworten; der Befund stammt vom
   2026-11-28 vor B-1620/B-1625. Begründung: die Burg-Leben stehen zusätzlich im HUD oben links (`overlay.gd:194–197`), der Sohn sieht
   den Burgzustand also auch, wenn der Stick sie verdeckt. *Kosten:* ein möglicher Verdeckungs-Fehler bleibt bis zur Handy-Runde unbeachtet.
2. **Zeigt die Handy-Runde die Verdeckung noch, wird der Stick-Hinweis durchsichtiger (Alpha ≈ 0,4, solange kein Finger liegt),** nicht die Kamera
   verschoben (die Kamera folgt dem Helden; ein Eingriff träfe alle Karten). Begründung: die Ecke ist die Entscheidung des Vaters (Brawl Stars, 2026-11-28).
   *Kosten:* ein blasser Hinweis ist schwerer zu finden – der Sohn kennt ihn aber nach der ersten Runde.

## Akzeptanzkriterien (final)

1. Handy-Runde: Burg und ihre Leben sind sichtbar, während der rechte Daumen den Stick hält; sonst Entscheidung 2 umsetzen.

## Verlauf-Hinweis

Bleibt `gegrillt` mit `wartet_auf: Handy-Runde` – bauen kann erst die Beobachtung am Gerät auslösen.

## Verlauf

- **2026-12-12** (Nachtlauf d) — angelegt durch Teilung von B-1047 und am Code ausformuliert; angehalten: `Frage`
  (Freigabe 1), braucht zuerst eine Handy-Runde.
- **2026-12-14** (Nachtlauf A) — Freigabe des Nutzers (Autonomer Modus) 2026-12-14, Entscheidung nach Empfehlung des Agenten (Auftrag aus der Eltern-Sitzung `local_152e7a32…`, im Dialog des Nutzers am 2026-12-14 erteilt; Spur A Turmspiel). Entscheidungen 1–2; keine Änderung am Code, bewusst nicht geschätzt (hängt an der Handy-Runde, die dieser Lauf nicht fahren darf).
- **2026-12-17** (Nachtlauf a) — Freigabe des Nutzers (Autonomer Modus) 2026-12-17, Entscheidung nach Empfehlung des Agenten. Nachgeprüft: `wartet_auf: Handy-Runde` gilt unverändert; nicht angefasst.
