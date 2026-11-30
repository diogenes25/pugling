---
tags: [typ/story, status/idee, bereich/katalog, rolle/creator]
aliases: []
status: idee
prio: P3
art: Aufräumen
groesse: ""
wo: frontend
migration: nein
vertragsbruch: nein
quelle: "frontend-reviewer, Merge-Review merge-1129 (2026-11-29)"
grund: ""
ersetzt_durch: []
wartet_auf: ""
---

# B-1243 · Birkenbihl-Editor: Satz- und Config-Typen aus dem Vertrag statt von Hand

`frontend/src/vater/BirkenbihlWordEditor.tsx` deklariert eigene `Sentence`/`Config`-Interfaces statt
`S["BirkenbihlSentence"]`/`S["BirkenbihlConfig"]` aus `types.ts` (dort noch nicht exportiert). Heute nur lesend, also
ohne Bruch – aber eine Umbenennung im Vertrag fiele dem Build nicht auf (frontend/CLAUDE.md: Vertragstypen kommen aus dem
Dokument).

Dazu aus demselben Review: Beim Öffnen des Dialogs geht je gespeichertem Satz ein `decode`-POST raus, nur um
Grundform-Vorschläge zu sammeln (N Anfragen je Öffnen, nebenwirkungsfrei). Ein Sammel-Endpunkt oder Vorschläge im
GET der Übung würden das sparen.

## Verlauf

- **2026-11-29** — angelegt aus dem Merge-Review `merge-1129` (Nachtläufe a–d + B-1158).
