---
tags: [typ/story, status/idee, bereich/betrieb, rolle/supervisor]
aliases: []
status: idee
prio: P3
art: Aufräumen
groesse: ""
wo: frontend
migration: nein
vertragsbruch: nein
quelle: docs/pm-sitzung-2026-12-03-efgh-merge.md
unverifiziert: true
grund: ""
ersetzt_durch: []
wartet_auf: ""
---

# B-1496 · Die KaTeX-Abhängigkeit verlangt Node ≥ 22.12, CI fährt Node 20

`katex@0.19.1` (B-638) zieht für seine CLI `commander@15.1.0` mit `engines.node >=22.12.0`; CI setzt `NODE_VERSION: "20"` (`.github/workflows/ci.yml`, `e2e.yml`). Ohne `engine-strict` warnt `npm ci` nur (EBADENGINE), der Browser lädt die CLI nie. Wichtig, sobald `engine-strict` kommt oder CI die Node-Version hebt.

## Verlauf

- **2026-12-03** — angelegt bei der Orchestrierung der Nachtläufe e–h (🟢-Hinweis aus dem Merge-Review).
