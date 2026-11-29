---
tags: [typ/story, status/idee, bereich/lehrplan, rolle/supervisor]
aliases: []
status: idee
prio: P3
art: Aufräumen
groesse: ""
wo: backend
migration: nein
vertragsbruch: nein
quelle: "pugling-reviewer, Merge-Review merge-1129 (2026-11-29)"
grund: ""
ersetzt_durch: []
wartet_auf: ""
---

# B-1242 · Streichen einer unbekannten Tagesaufgabe: 404 mit Code statt nacktem NotFound

`ChildDailyTasksController` (B-1203) antwortet auf eine fremde/unbekannte Aufgaben-Id mit einem bloßen `NotFound()`.
Der benachbarte `school-account`-Endpunkt nimmt `this.ProblemWithCode(ApiErrors.NotFound, …)`. Den Code setzt zwar die
`CodeStampingProblemDetailsFactory` ohnehin, aber ohne `detail`. Einheitlich machen, wenn B-1203 abgenommen wird.

## Verlauf

- **2026-11-29** — angelegt aus dem Merge-Review `merge-1129` (Nachtläufe a–d + B-1158).
