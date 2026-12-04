---
tags: [typ/story, status/idee, bereich/training, bereich/backend, rolle/student]
aliases: [Tipp-Abruf Ränder]
status: idee
prio: P3
art: Defekt
groesse: S
wo: backend
migration: nein
vertragsbruch: nein
quelle: docs/pm-sitzung-2026-12-04-ijkl-merge.md
grund: ""
ersetzt_durch: []
---

# B-1542 · Tipp-Abruf: zwei seltene Ränder (Doppelabruf auf frischer Karte, Karte zweimal in der Runde)

Gefunden im Merge-Review der Nachtläufe i–l (2026-12-04), an [B-223](B-223-gestufte-hinweise-vor-der-antwort.md).

## Ist-Stand am Code (ungeprüft, aus dem Review)

1. `Hint` → `ProgressForAsync` (`PositionPlayService.cs:1025-1040`) legt die Fortschrittszeile an, wenn es keine gibt. Zwei
   parallele Abrufe auf einer Karte ohne Zeile verletzen den Unique-Index und enden als 500. Das Frontend sperrt per
   `useAction`; derselbe Weg besteht in `Review` schon länger.
2. Steht eine Karte zweimal in der Runde (Lernkarte, später Wiederholung, B-598) und der Cursor steht nicht darauf, baut
   `Hint` den Tipp der ersten Stelle (`PositionPracticeController.cs`, Platzwahl). Ist das die Lernkarte, kommt 404,
   obwohl die Wiederholung `hasHint=true` zeigt.

## Verlauf

- **2026-12-04** — angelegt aus dem Merge-Review der Nachtläufe i–l (`pugling-reviewer`, 🟢 ×2); vor dem Bau am Code
  reproduzieren.
