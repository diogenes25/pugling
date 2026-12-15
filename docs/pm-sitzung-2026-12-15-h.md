---
tags: [typ/protokoll, bereich/pm]
---

# Nachtlauf h 2026-12-15 (Testflackern + Turmspiel)

Branch `claude/nl-1215-h-tests-turm-83940f`. Keine Migration, kein Code geändert, Zähler 0 von 5.

| Story | Ergebnis | Beleg |
|---|---|---|
| B-1852 Schreibsperre-Fenster | angehalten (`idee`) | Schreibpfad gelesen: Objekt-Prüfung liegt in der Transaktion, Timer-Hosts sind in Testhosts aus. 40 Rechenprozesse, Fall einzeln: 0 von 5 rot (6. Lauf ohne lesbares Ergebnis); mit 0 von 4 aus Lauf 2/C: 0 von 9. Keine Ursache belegt, kein Wartezeit-Pflaster. |
| B-1850 Rückmeldung-E2E | angehalten (`idee`) | volle E2E-Suite unter Last nicht fahrbar in dieser Spur; keine Ursache. |
| B-4702 Ergebnisbildschirm | angehalten (`idee`) | Beschwerde ohne benanntes Element, Godot nicht lauffähig, Akzeptanz = Geräte-Screenshot; Richtung in Entscheidung 2 festgehalten. |
| B-1035 animierter Dad | angehalten (`idee`) | nachgeprüft: kein Modell im Repo (`game/assets` nur `kaykit`, `sfx`); Entscheidung 1 unverändert. |

## Offen

- B-1852/B-1850: warten auf ein reales Rot mit voller Meldung.
- B-4702: wartet auf Gerät-Screenshot mit markierten Elementen.
- B-1035: wartet auf ein lizenzklares Modell.

## Retro (nur Vorschlag)

Flacker-Stories ohne reproduziertes Rot sollten die Rot-Meldung im Wortlaut als Eintrittsbedingung `ausformuliert` tragen; sonst werden sie jede Nacht erneut „nicht gemessen“.
