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

# B-1490 · Freies Erinnern auf der Lernkarte nimmt eine einzelne Bedeutung an

Seit B-625 wertet das erleichterte Erinnern einer Lernkarte je Feld (alle Teile nötig), das freie Erinnern aber mit `fieldParts = null` über `Matches` – dort genügt „quel“ für „quel, quelle, quels, quelles“, und das Wort gilt als eingeprägt (`PositionPracticeController.cs` ~911–915). Der schwerere Weg ist damit nachsichtiger als der leichtere. Zu entscheiden: Soll das freie Erinnern ebenfalls alle Teile verlangen?

## Verlauf

- **2026-12-03** — angelegt bei der Orchestrierung der Nachtläufe e–h (🟢-Hinweis aus dem Merge-Review).
