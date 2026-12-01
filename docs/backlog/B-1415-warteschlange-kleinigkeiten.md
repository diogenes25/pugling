---
tags: [typ/story, status/idee, bereich/frontend, rolle/student]
aliases: [Warteschlange Kleinigkeiten]
status: idee
prio: P3
art: Aufräumen
groesse: S
wo: frontend
migration: nein
vertragsbruch: nein
quelle: docs/pm-sitzung-2026-12-03-b.md
grund: ""
ersetzt_durch: []
entgangen_bei: []
wartet_auf: ""
---

# B-1415 · Warteschlange: drei kleine Hinweise aus dem Review (ohne Zählung)

🟢-Hinweise des `frontend-reviewer` zu B-220 (Nachtlauf Spur b), nach Freigabe 10 ohne Zählung zurückgestellt.

## Ist-Stand am Code

1. `frontend/src/sohn/SohnHome.tsx`: ohne Positionen rendert die Startseite früh den Zweig „Noch keine Mission“ – die
   Warteschlange erscheint dort nicht, eine offene Mission oder ein überfälliges Ziel ohne Plan bliebe unsichtbar. Zu
   prüfen, ob es Missionen oder Ziele ohne aktiven Plan geben kann.
2. Die Warteschlange lädt nicht neu, wenn die Tagessicht neu lädt (`Truhe onVeraltet`). Unkritisch, solange der Weg
   zurück aus dem Üben die Seite neu einhängt.
3. `arcadeDatum` schreibt das Jahr („bis 20.11.2026“) – lang für eine schmale Zeile. Eine Kurzform ohne Jahr hieße eine
   Änderung in `lib/datum.ts`.

## Verlauf

- **2026-12-03** — angelegt (Review-Hinweise zu B-220, Nachtlauf Spur b).
