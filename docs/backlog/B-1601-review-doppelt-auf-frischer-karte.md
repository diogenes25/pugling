---
tags: [typ/story, status/idee, bereich/training, bereich/backend, rolle/student]
aliases: [Review doppelt auf frischer Karte]
status: idee
prio: P3
art: Defekt
groesse: ""
wo: backend
migration: nein
vertragsbruch: nein
quelle: B-1542
unverifiziert: true
grund: ""
ersetzt_durch: []
entgangen_bei: []
wartet_auf: ""
---

# B-1601 · Zwei gleichzeitige erste Antworten auf eine Karte ohne Fortschrittszeile enden vermutlich in einem 500

Nachbar von [B-1542](B-1542-tipp-abruf-raender.md): `Review` legt die Fortschrittszeile über
`PositionPlayService.ProgressForAsync` an wie der Tipp-Abruf. Zwei gleichzeitig geschickte erste Antworten (Doppeltipp
am Client vorbei, zweiter Tab) würden beide einfügen; der Unique-Index lässt eine durch. Anders als beim Tipp ist die
Antwort keine idempotente Stempelung – zu klären, ob der Verlierer `409`, die Antwort des Gewinners oder eine zweite
Wertung bekommt. Nicht in B-1542 mitgenommen: dessen Ziel (Tipp-Abruf) ist ohne diesen Fall erfüllt. Vor dem Bau
nachstellen (Regelaufgabe, Vorbild `TippAbrufWettlaufTests`).

## Verlauf

- **2026-12-09** — angelegt im Nachtlauf Spur d ([Protokoll](../pm-sitzung-2026-12-09-d.md)), aus dem Brief zu B-1542.
