---
tags: [typ/story, status/idee, bereich/turmspiel, rolle/student]
aliases: [Turmspiel-Wörterliste]
status: idee
prio: P2
art: Defekt
groesse: ""
wo: "beides"
migration: ""
vertragsbruch: ""
quelle: "Emulator-Runde als Friedrich, 2026-11-28; Antwort von student/children/3/tower-game auf der DB-Kopie"
unverifiziert: true
grund: ""
ersetzt_durch: []
entgangen_bei: []
nachgeschaut: ""
---

# B-1048 · Turmspiel: die Wörterliste zeigt dieselbe Übung doppelt und ohne Ordnung

Friedrichs Liste „Welche Wörter?“ hat 21 Einträge untereinander. Vier Übungen stehen zweimal darin, Wort für Wort
gleich beschriftet – etwa „Englisch · Unit 1 · Wörter Part A – On the way to Sydney (103)“ (Positionen 133 und 218)
oder „Französisch · Unité 5 · Wörter Atelier A – Die Fahrt nach Arcachon (29)“ (166 und 168). Das Kind kann nicht
erkennen, worin sich die beiden unterscheiden. Englisch und Französisch stehen ohne Trennung hintereinander.

**Am Code:** `PositionsScreen._list` (`game/screens/positions.gd`) schreibt je Plan-Position einen Knopf aus Fach,
Übungstitel und Wortzahl. Der Server liefert jede Position des aktiven Plans, auch wenn zwei dieselbe Übung tragen
(Tagespflicht und Wochenpflicht bzw. Nacharbeit).

**Zu entscheiden:** gleiche Übungen im Spiel zusammenfassen (welche Position bekommt dann die Anrechnung?) oder
unterscheidbar beschriften; nach Fach gruppieren; das, was heute Pflicht ist, oben.

**Nebenbefund:** Das Wischen in der Liste griff im Emulator nur bei jedem zweiten Versuch. Das kann an der
adb-Fernsteuerung liegen – am Handy gegenprüfen.

## Verlauf

- **2026-11-28** — Idee aufgenommen aus der Emulator-Runde.
