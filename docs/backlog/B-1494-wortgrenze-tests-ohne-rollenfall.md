---
tags: [typ/story, status/idee, bereich/plan, rolle/supervisor]
aliases: []
status: idee
prio: P3
art: Aufräumen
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

# B-1494 · Die Tests der Wortgrenze prüfen keinen Rollen- oder Eigentumsfall

`VocabWordLimitTests` deckt die neue Regel aus B-596 ab, aber keinen fremden Vater und keine Student-Rolle. Die berührten Endpunkte sind gegated (`[Authorize(Roles = Roles.Supervisor)]` mit `PlanOwnershipFilter`, `EnsureCanWrite` an den Item-Routen); ein Fall je Route würde das festhalten.

## Verlauf

- **2026-12-03** — angelegt bei der Orchestrierung der Nachtläufe e–h (🟢-Hinweis aus dem Merge-Review).
