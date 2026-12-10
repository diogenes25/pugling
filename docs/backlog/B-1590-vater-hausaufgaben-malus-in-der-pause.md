---
tags: [typ/story, status/idee, bereich/training, rolle/supervisor, bereich/frontend]
aliases: [Vater sieht erlassenen Hausaufgaben-Malus]
status: idee
prio: P3
art: Wunsch
groesse: S
wo: frontend
migration: nein
vertragsbruch: nein
quelle: docs/pm-sitzung-2026-12-09-c.md
grund: ""
ersetzt_durch: []
entgangen_bei: []
wartet_auf: ""
---

# B-1590 · Vater-Liste der Hausaufgaben: in einer Pause „kein Malus“ statt „offen“

Hinweis des `frontend-reviewer` im Nachtlauf c (2026-12-09), bewusst nicht gebaut: B-763 Entscheidung 5 gilt der Karte des
Kindes.

## Ist-Stand am Code

- Der Vertrag trägt seit Nachtlauf c `HomeworkResponse.penaltyWaived` (Fälligkeit in einer Pause, B-1023).
- `frontend/src/vater/VaterHausaufgaben.tsx` (`zustandText`) zeigt für eine offene Hausaufgabe nur „offen“, und der
  Einleitungstext sagt „der Malus bei Versäumnis bleibt“ – auch wenn die Fälligkeit in einer Pause liegt.

## Frage an den Vater

Soll die Vater-Liste eine Hausaufgabe in der Pause als „offen – kein Malus (Pause)“ zeigen? Produktentscheidung (`Wunsch`),
darum nicht autonom gegrillt.

## Verlauf

- **2026-12-09** — angelegt aus dem Review im Nachtlauf c (🟢, ohne Zählung).
