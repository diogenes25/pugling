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
quelle: Nachtlauf d 2026-12-13 (docs/pm-sitzung-2026-12-13-d.md), Rollengang Sprint 241
unverifiziert: true
grund: ""
ersetzt_durch: []
entgangen_bei: []
wartet_auf: ""
---

# B-1816 · Turmspiel: Zeit-Prüfungen in `smoke_level` werden rot, wenn die Maschine belastet ist

Im Nachtlauf d (2026-12-12, 16:48–17:31) liefen neben den eigenen Smokes die Builds und Tests paralleler Läufe
(ein Dutzend `dotnet`-Prozesse, gestartet 17:10–17:20). `smoke_level` kam dabei auf 3, 1, 0, 11 (Mutant ohne
Schilder-Suche) und 3 Abweichungen; jedes Mal andere Prüfungen, alle mit Zeitfenster oder Bild-Abtastung:

- „Katapult: Feuerbälle mit Feuer, Rauch und Rückstoß" – der Rückstoß wird je Bild abgetastet; in einem Lauf war die
  Welle schon geräumt, bevor das Katapult schoss.
- „Waffen: die Kanone springt beim Schuss zurück" (Rückstoß 0.00), „Steinturm: flacher Bogen", „Armbrust: …" (3 Fälle),
  „Held Stufe 5 lädt in 1,6 s" (1.81 s).
- „Wellen: während der Pause von 5 s kommt niemand" – allein aus dem Export-Paket 2 von 2 rot, allein aus dem
  Projekt 1 von 2 rot (dort zusätzlich „Banner Welle 1 geschafft").

Ohne die Last (HEAD `4545412d`, 17:09) lief `smoke_level` mit 0 Abweichungen. Die Lehre „kein Godot-Smoke neben
einem Build" (pm-loop Step 5) gilt; in einem Nachtlauf mit parallelen Spuren lässt sie sich nicht einhalten.

## Mögliche Richtung (zu grillen)

Zeitprüfungen nach Spielzeit statt Bildern messen (Ereignis-Zähler statt Abtastung, vgl. B-602), oder die
Smokes mit fester Bildzeit (`--fixed-fps`) fahren – letzteres ändert, was „Spielzeit" im Smoke heißt.
