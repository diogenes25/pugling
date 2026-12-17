---
tags: [typ/story, status/verworfen, bereich/belohnung, rolle/student]
aliases: [Übungen ohne Münzen]
status: verworfen
prio: P3
art: Befund
groesse: ""
wo: ""
migration: ""
vertragsbruch: ""
quelle: Feedback von Friedrich, 2026-12-04
unverifiziert: true
grund: "Beantwortet (Entscheidung nach Empfehlung, 2026-12-14): die Lücken sind gewollt, siehe Entscheidungen; Vorhersage in der Oberfläche als Idee B-4200."
ersetzt_durch: []
---

# B-1550 · Nicht für alle Übungen gibt es Münzen

Friedrich ist aufgefallen, dass manche Übungen keine Münzen bringen. Im Test findet der Vater das **nicht
schlimm**; festgehalten, damit es nicht verloren geht. Münzen sind Friedrichs Hebel (siehe Memory
„Friedrichs Motivation"), darum könnte die Lücke später doch zählen.

## Offene Punkte

1. **Welche Übungen zahlen nicht – und ist das gewollt?** Mögliche Ursachen: Positions-`PointsGoalMet` = 0,
   reine Inhaltsübung ohne Prüfung (`ExerciseCheckMode.None`), Bonus-Deckel, Kür ohne Takt. Erst am Code und
   an Friedrichs echten Positionen klären, bevor etwas gebaut wird.
2. Wenn gewollt: sagt die Oberfläche vorher, **ob** eine Übung Münzen bringt?

## Verlauf

- **2026-12-04** — angelegt (Quelle: Friedrichs Feedback). Priorität bewusst niedrig, Vater: „nicht ganz so schlimm".

## Ist-Stand am Code (2026-12-14)

Antwort auf Punkt 1: Es zahlen bewusst **nicht**: der Einführungstag einer Karte (Abtippen/Rechenweg nur für die Box, B-1560),
„einfacher"/„Ergebnis zeigen" (Preis: Aufgabe bleibt offen, Karte zahlt nichts), Vorschau des Vaters, Probeklausur, Level-Leiter,
WebUntis-Hausaufgabe „Ja, erledigt" ohne Prüfung. Münzen kommen aus richtigen Antworten, Combo, Pflicht-Ziel und Tagestruhe
(Liste in [B-780](B-780-muenzen-je-uebung-nachmessen.md)).

## Entscheidungen

1. **Gewollt, nichts zu ändern.** Münzen folgen Lernleistung; jede der Ausnahmen hat eine eigene Begründung (Anti-Cheat,
   Einführung ≠ Können, Probe ≠ Pflicht). Kosten: Friedrich erlebt gelegentlich eine „leere" Übung.
2. **Vorhersage in der Oberfläche** („diese Runde bringt Münzen") nicht jetzt: Das Backend müsste je Position wissen, ob die
   nächste Karte zahlt – Aufwand und Fehlerrisiko stehen nicht im Verhältnis; Vater: „nicht schlimm". → Idee B-4200.

## Verlauf (Fortsetzung)

- **2026-12-14** — Freigabe des Nutzers (Autonomer Modus) 2026-12-14, Entscheidung nach Empfehlung des Agenten. Verworfen als beantwortet; Folge B-4200.
