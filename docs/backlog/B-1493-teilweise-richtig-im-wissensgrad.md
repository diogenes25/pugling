---
tags: [typ/story, status/idee, bereich/lernstand, rolle/supervisor]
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

# B-1493 · „Teilweise richtig“ zählt im Wissensgrad als ganzer Fehler

Üben und Mischrunde halten bei einer Teilantwort (B-625) den Kasten, geben `ItemProgressService.RecordAsync` aber nur `accentSlip` mit, nicht `partlyRight`. Der Wissensgrad (`KnowledgeCalculator.cs` ~99: ×¾ für Akzentfehler) und der Akzent-Bericht werten die Teilantwort darum als vollen Fehler (÷2). Beide Wege sind sich einig. Zu entscheiden: Soll der Wissensgrad die Hälfte auch sehen?

## Verlauf

- **2026-12-03** — angelegt bei der Orchestrierung der Nachtläufe e–h (🟢-Hinweis aus dem Merge-Review).
