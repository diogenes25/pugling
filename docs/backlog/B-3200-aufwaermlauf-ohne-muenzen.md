---
tags: [typ/story, status/idee, bereich/hausaufgaben, rolle/student]
aliases: [Aufwärmlauf ohne Münzen]
status: idee
prio: P3
art: Wunsch
groesse: M
wo: beides
migration: ""
vertragsbruch: nein
quelle: docs/backlog/B-2302-vorab-uebung-in-der-tageskarte-anzeigen.md (Entscheidung 1)
grund: ""
ersetzt_durch: []
wartet_auf: ""
---

# B-3200 · Die Vorab-Übung aus der Morgen-Karte spielen, ohne Münzen

Das Kind soll die Übung „Zum Aufwärmen“ ([B-2302](B-2302-vorab-uebung-in-der-tageskarte-anzeigen.md)) antippen und spielen können. Sie hängt an keiner
Position, zahlt nichts und bucht nichts (B-1448 Entscheidung 1). Offen für das Ausformulieren: ein eigener Lauf-Endpunkt `student/children/{id}/warm-up/{exerciseId}/runs`
(Vorbild `ExtraTrainingController`, aber ohne Sperre und ohne Buchung; nur für die `prep`-Übung von morgen freigegeben) – oder die Mischrunde erweitern.
Anti-Cheat: Antworten nur nach Abgabe zeigen wie sonst; kein Lernstand-Schreiben, damit das Aufwärmen keinen Leitner-Fortschritt kauft.

## Verlauf

- **2026-12-14** — angelegt (Nachtlauf 2/C) als Teil aus B-2302; nicht ausformuliert.
