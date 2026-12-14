---
tags: [typ/story, status/ausformuliert, bereich/klassenarbeit, rolle/supervisor]
aliases: []
status: ausformuliert
prio: P3
art: Wunsch
groesse: M
wo: backend
migration: ja
vertragsbruch: nein
quelle: docs/backlog/B-684-korrigierte-klausur-einscannen.md (Teilung Nachtlauf 2/C)
grund: ""
ersetzt_durch: []
wartet_auf: ""
---

# B-3202 · Klausur scan ablage server

Server-Teil von [B-684](B-684-korrigierte-klausur-einscannen.md) (Entscheidungen 1–3): Entität `KlassenarbeitScan` + Migration, `POST/GET/DELETE supervisor/class-tests/{id}/scans`, Blob-Auslieferung `no-store`, höchstens 10 Seiten, Frist 90 Tage lazy, Löschen des Kindes nimmt die Dateien mit. Nur der berechtigte Supervisor liest. Tests: fremdes Kind 404, Nicht-Bild 400, elfte Seite 400, Frist.

## Verlauf

- **2026-12-14** — angelegt (Nachtlauf 2/C) aus B-684; Entscheidungen dort.
