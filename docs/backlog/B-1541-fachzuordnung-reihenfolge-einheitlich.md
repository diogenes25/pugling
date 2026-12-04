---
tags: [typ/story, status/idee, bereich/schule, bereich/backend, rolle/supervisor]
aliases: [Fachzuordnung einheitlich]
status: idee
prio: P3
art: Aufräumen
groesse: S
wo: backend
migration: nein
vertragsbruch: nein
quelle: docs/pm-sitzung-2026-12-04-ijkl-merge.md
grund: ""
ersetzt_durch: []
---

# B-1541 · Hausaufgabe und Stundenplan ordnen ein WebUntis-Fach in verschiedener Reihenfolge zu

Gefunden im Merge-Review der Nachtläufe i–l (2026-12-04), nach [B-1444](B-1444-webuntis-fachkuerzel-auf-faecher.md).

## Ist-Stand am Code

- `SchoolHomeworkService.cs:229-239` sucht zuerst über den Rohnamen, dann über den Langnamen.
- `SchoolTimetableService.cs:45-46` sucht umgekehrt.
- Fällt ein Kürzel der Schule zufällig mit einem anderen Pugling-Fach zusammen, landen Hausaufgabe und Stundenplan
  derselben Stunde bei verschiedenen Fächern. An den beiden echten Schulen kommt der Fall nach den Abrufen vom
  2026-11-29 nicht vor.

## Idee

Eine gemeinsame Zuordnungsregel für beide Dienste, mit einem Test, der für dasselbe Kürzel dasselbe Fach erwartet.

## Verlauf

- **2026-12-04** — angelegt aus dem Merge-Review der Nachtläufe i–l (`pugling-reviewer`, 🟢).
