---
tags: [typ/story, status/in-arbeit, bereich/klassenarbeit, rolle/supervisor]
aliases: []
status: in-arbeit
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
- **2026-12-14** — Nachtlauf 3/d (Sonnet), Freigabe des Nutzers (Autonomer Modus) 2026-12-14, Entscheidung nach Empfehlung des Agenten: gebaut (`KlassenarbeitScan`, `ClassTestScanService`, vier Endpunkte unter `supervisor/class-tests/{id}/scans`, Client-Methoden, Migration `KlassenarbeitScans`). Entscheidungen: Upload höchstens fünf Dateien je Aufruf (wie die Hausaufgaben-Grenze, wiederverwendet `HomeworkUploadLimit`), zehn Seiten je Arbeit gezählt ohne gelöschte; Fehlercodes `class_test_scan_limit` (400) und `class_test_scan_deleted` (410); das Löschen der Arbeit entfernt die Dateien nach dem Commit. Vier Tests (`KlausurScanTests`), rote Proben 2/2. **Nicht `abgenommen`:** kein Rollengang (API ohne Oberfläche, Web-Anzeige folgt mit B-3203).
