---
tags: [typ/story, status/abgenommen, bereich/klassenarbeit]
aliases: []
status: abgenommen
prio: P3
art: Aufräumen
groesse: M
wo: "backend"
migration: nein
vertragsbruch: nein
quelle: "B-944 (geteilt im Nachtlauf a 2026-12-09, Befunde am Code geprüft)"
grund: ""
ersetzt_durch: []
entgangen_bei: []
wartet_auf: ""
nachgeschaut: 2026-12-11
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

## Entscheidungen

1. **AK 1 filtert in der DB „läuft noch oder kann gedeckt werden“.** Eine beendete Position, die eine gestartete Arbeit
   wieder deckt, öffnet der Abgleich neu (B-758). Die Abfrage nimmt darum beendete Positionen nur dann mit, wenn ihre
   Quelle eine gestartete Arbeit im Fenster ist oder ihre Übung in einem solchen Bündel liegt. Begründung: Der
   Entwurf „beendete filtert die DB“ hätte das Wiederöffnen gebrochen. Kosten: Die Bündel werden vor der Positions-Abfrage
   geladen statt danach.
2. **AK 2: Die Liste teilt Plan und Plan-Übungen über alle Zeilen** (ein Cache je Listenaufruf in
   `ClassTestPrepService`), statt eine gebündelte Neufassung zu bauen. Begründung: Abgeschlossene und abgesagte Arbeiten
   kosten schon heute keine Abfrage; teuer sind die geplanten, und deren gemeinsame Teile sind Plan und Plan-Übungen je
   Fach. Kosten: Bündel, Ausführbarkeit und Kandidaten bleiben je Zeile; eine echte Bündelung bliebe eine eigene Story,
   wenn die Messung sie verlangt.
3. **Mit B-1570 Punkt 1 nicht zusammen gebaut** – B-1570 liegt außerhalb dieser Spur.

## Akzeptanzkriterien

1. Der Login-Abgleich lädt keine beendete Position, die keine gestartete Arbeit decken kann; das Wiederöffnen (B-758)
   bleibt grün. *Rot, wenn* eine solche Position wieder in der Abfrage steht (gemessen) oder das Wiederöffnen fällt.
2. Die Liste mit N geplanten Arbeiten eines Fachs fragt Plan und Plan-Übungen einmal ab statt N-mal (gemessen mit
   `CommandCountingWebAppFactory`). *Rot, wenn* der Cache fehlt.
3. Der Klassenkommentar nennt den Timer.

## Schätzung

**Größe: M**, keine Migration, kein Vertragsbruch. `ClassTestPrepService`, `KlassenarbeitenController.MapAllAsync`.

## Verlauf

- **2026-12-09** — aus [B-944](B-944-vorbereitungs-pflicht-restpunkte.md) herausgelöst (Nachtlauf a, Protokoll [pm-sitzung-2026-12-09-a.md](../pm-sitzung-2026-12-09-a.md)); Ist-Stand am Code des Branches `claude/nachtlauf-2026-12-09-a-a1db3e` geprüft.
- **2026-12-10** — gegrillt (autonom, Freigabe 1: `art` Aufräumen) und geschätzt im Nachtlauf a ([pm-sitzung-2026-12-10-a](../pm-sitzung-2026-12-10-a.md)); Ist-Stand am Code von `dea48efb` nachgeprüft.
- **2026-12-11** — gebaut: `AlignSpansAsync` lädt die Bündel zuerst und filtert in der DB „läuft noch oder Quelle gestartet oder Übung im gestarteten Bündel“; Liste über `SummariesAsync` mit geteiltem Plan-/Plan-Übungs-Cache; Klassenkommentar nennt den `DailyPlanTimer`. Rote Probe entfällt (Aufräumen, das Verhalten bleibt); belegt durch Mutanten:
- **2026-12-11** — AK 2 → `VorbereitungsAbfragenTests.cs:94` (vier Arbeiten eines Fachs, eine Plan-Abfrage), Mutante `B-1575-cache` → rot. AK 1 → `VorbereitungsAbfragenTests.cs:108` (beide Hälften der Spannen-Bedingung im SQL; nach Review-🟢 3 verschärft, ohne Zählung), Mutante `B-1575-filter` → rot. Wiederöffnen (B-758) über die Bündel-Klausel `VorbereitungsAbfragenTests.cs:125`, Mutante `B-1575-buendel` → rot; über die Quell-Klausel `VorbereitungsAbfragenTests.cs:145`, Mutante `B-1575-quelle` → rot. AK 3: Kommentar am Code (`ClassTestPrepService.cs:44`). Gemessen ist die Abfragezahl der Liste, nicht ihre Dauer.
- **2026-12-11** — **abgenommen** (Sprint 1 Nachtlauf a): Commit `9fc932be`; Rollengang an der Kopie `:5201` (Vater + Sohn abgenommen, Creator Regressionszeuge), `pugling-reviewer` ohne Blocker (1 🟡 behoben), Mutanten nach der letzten Änderung alle belegt; volle Suite 3495 von 3496 grün – der eine rote Test (`DayPreviewTests`, UTC-Fenster, allein 5/5 grün) liegt außerhalb des Diffs → [B-1651](B-1651-tagesvorschau-test-kippt-um-utc-mitternacht.md).
- **2026-12-11** — Nachschau (Nachtlauf a, [Protokoll](../pm-sitzung-2026-12-11-a.md)): Filter des Abgleichs (`AlignSpansAsync`) gegen das Wiederöffnen gerechnet: eine geschlossene Position kann nur eine gestartete Arbeit des eigenen Fachs wieder decken, und die enthält entweder ihre Quelle (`startedIds`) oder ihre Übung im Bündel (`bundled`) – beide Glieder stehen im Filter. `SummaryLookup` ist nur innerhalb einer Liste gültig, zwischen den Zeilen schreibt nichts einen Plan. Kein Befund.
