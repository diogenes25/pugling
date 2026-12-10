---
tags: [typ/story, status/ausformuliert, bereich/klassenarbeit]
aliases: []
status: ausformuliert
prio: P3
art: Aufräumen
groesse: ""
wo: "backend"
migration: ""
vertragsbruch: ""
quelle: "B-944 (geteilt im Nachtlauf a 2026-12-09, Befunde am Code geprüft)"
grund: ""
ersetzt_durch: []
entgangen_bei: []
wartet_auf: ""
---

# B-1575 · Klassenarbeits-Liste und Login-Abgleich: Abfragen sparen

**User Story.** Als Entwickler möchte ich, dass die Klassenarbeits-Liste und der Login-Abgleich nicht mit der Zahl der
Arbeiten und Übungen wachsen, damit die Seite auch mit einem Schuljahr voller Arbeiten schnell bleibt.

**Ist-Stand.**

- `MapAsync` (`KlassenarbeitenController.cs:29-47`) ruft je Zeile `SummaryAsync` auf (`ClassTestPrepService.cs:131-162`). Das sind etwa sechs feste Abfragen je Arbeit plus `ItemsOfAsync` je Position oder Kandidat. Es gibt keine `InWindow`-Prüfung, also läuft das auch Wochen vor dem Fenster.
- `AlignSpansAsync` (`:354-357`) lädt bei jedem Login alle täglichen Vorbereitungs-Positionen. Beendete Positionen (`DutyUntil < today`) filtert erst `:374` im Speicher heraus.
- Doku: Der Klassenkommentar sagt „never by a job“ (`:44`), der `DailyPlanTimer` gleicht im erzwungenen Modus aber doch ab (`DailyPlanTimer.cs:61`).

**Akzeptanzkriterien (Entwurf).**

1. Bereits beendete Positionen filtert die DB-Abfrage, nicht erst der Speicher. Ausgenommen bleiben Positionen ohne Ende, die nach wie vor laufen.
2. Die Liste rechnet die Zusammenfassung gebündelt oder nur für Arbeiten mit Wirkung. Das Verhalten ist unverändert und durch die bestehenden Tests belegt.
3. Der Klassenkommentar nennt den Timer.

**Offene Punkte.**

- Mit B-1570 (Punkt 1, Kosten der Klausur-Abfrage) zusammen bauen? Beide laden dieselben Bündel.

## Verlauf

- **2026-12-09** — aus [B-944](B-944-vorbereitungs-pflicht-restpunkte.md) herausgelöst (Nachtlauf a, Protokoll [pm-sitzung-2026-12-09-a.md](../pm-sitzung-2026-12-09-a.md)); Ist-Stand am Code des Branches `claude/nachtlauf-2026-12-09-a-a1db3e` geprüft.
