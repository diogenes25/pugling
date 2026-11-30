---
tags: [typ/story, status/abgenommen, bereich/turmspiel, rolle/student]
aliases: [Turmspiel-Wörterliste]
status: abgenommen
prio: P2
art: Defekt
groesse: "S"
wo: "beides"
migration: "nein"
vertragsbruch: "nein"
quelle: "Emulator-Runde als Friedrich, 2026-11-28; Antwort von student/children/3/tower-game auf der DB-Kopie"
unverifiziert: false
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
- **2026-11-30** — Entscheidung des Vaters: **gleiche Übungen zusammenfassen.** Gespielt wird die erste Position in der
  Reihenfolge des Servers (Plan, dann Position). Das Spiel bucht den Lernstand je Vokabel plan-übergreifend, eine Pflicht
  erfüllt es nicht; welche der beiden Positionen gewählt wird, ändert für das Kind also nichts Sichtbares.
  **Gebaut (nur Spiel):** reine Klasse `PositionList.grouped` (je Fach und Titel einmal, Gruppen in Server-Reihenfolge,
  ohne Fach unter „Weitere Wörter“); `PositionsScreen` zeigt je Fach eine Überschrift und darunter die Übungen ohne
  das wiederholte Fach. **Nicht gebaut:** „Pflicht oben“. Der Vertrag `TowerGamePosition` trägt keine Pflicht-Angabe;
  das wäre eine Server-Änderung und bei Bedarf eine eigene Story.
  - Belege: Regeltests 132/132 (neu `test_position_list.gd`, 3 Fälle), `smoke_screens` grün mit einer doppelten
    Position in `FakeApi` (Liste zeigt die Übung einmal, Fach-Überschriften). Rote Probe mit 7 Eingriffen (Dublette
    bleibt, letzte statt erste, nur Titel als Schlüssel, null als Text, ein Topf, keine Überschrift, Bildschirm ohne
    Gruppierung): jeder rot an seiner Zusicherung. Zwei brauchten einen zweiten Anlauf: einer, weil `sed` nichts traf,
    einer, weil er zuerst nur über einen Engine-Fehler rot wurde.
  - **Offen für die Abnahme:** Handy-Runde mit Friedrichs echter Liste; dazu der Nebenbefund, dass das Wischen nur
    bei jedem zweiten Versuch griff.
- **2026-11-30** — **Abgenommen.** Handy-Runde (Rollengang) am Xiaomi gegen den Heimnetz-Server mit der APK
  „2026-11-30 23:56 · fc697bb9“, vorher `tests/smoke_export.sh` grün. Der Vater meldete zur Prüfliste
  (Fach-Überschriften, keine Dubletten, Wahl gemerkt, Wischen) „Alles gut“, ohne Befund; damit greift auch das
  Wischen am Gerät. Commit: `fc697bb9`. Kein `pugling-reviewer`, weil es keine Backend-Änderung gab.
