---
tags: [typ/story, status/idee, bereich/training, rolle/student]
aliases: []
status: idee
prio: P3
art: Frage
groesse: ""
wo: backend
migration: nein
vertragsbruch: nein
quelle: docs/pm-sitzung-2026-12-03-efgh-merge.md
unverifiziert: true
grund: ""
ersetzt_durch: []
wartet_auf: ""
---

# B-1491 · Das Turmspiel wertet eine einzelne Bedeutung als richtig

`TowerGameService.Upgrade.cs` ~207 prüft mit `grader.Matches`, Üben und Test verlangen seit B-625 je Feld alle Teile. Die Turm-Karte zeigt keine Felder, im Spiel ist es also stimmig – aber es ist eine zweite Regel für dasselbe Wort. Zu entscheiden: so lassen oder auf `GradeTyped` mit `FieldParts` umstellen (dann braucht die Turm-Karte Felder).

## Verlauf

- **2026-12-03** — angelegt bei der Orchestrierung der Nachtläufe e–h (🟢-Hinweis aus dem Merge-Review).
