---
tags: [typ/protokoll, bereich/pm]
---

# PM-Sitzung 2026-12-14 – Nachtlauf 3/d (Creator / Klausur-Scan / Lehrer)

Branch `claude/nl-1214c-d-creator-5e565c` (ab main 9a3696a3), Sonnet 5.5. Kein Push, kein Merge, keine echte DB, kein Ollama.
Freigabe des Nutzers (Autonomer Modus) 2026-12-14, Entscheidung nach Empfehlung des Agenten.

## Stories

| Story | Ergebnis |
|---|---|
| B-3202 Klausur-Scan Server | gebaut, `in-arbeit` (Migration `KlassenarbeitScans`) |
| B-3203 Klausur-Fehler | gebaut (Server + Web), `in-arbeit` (Migration `KlassenarbeitFehler`) |
| B-3300 Lehrer-Oberfläche Klasse | gebaut (Web), `in-arbeit` |
| B-684 | Teile gebaut, bleibt `gegrillt` |
| B-1761, B-1762 | nachgeprüft, nicht gebaut (Gründe im Verlauf der Stories) |
| B-641, B-642 | nachgeprüft, nicht gebaut (XL, hängen an B-640) |
| B-4000 | neu als `idee`: Klausurfehler ins Briefing des KI-Creators |

Keine Story `abgenommen`: es fehlt der Rollengang im Browser (kein Browser-/E2E-Lauf in dieser Nacht).

## Entscheidungen

1. **Upload höchstens 5 Dateien je Aufruf, 10 Seiten je Arbeit (ohne gelöschte).** Begründung: wiederverwendet das Upload-Limit der Hausaufgaben; Kosten: zwei Konstanten sind gekoppelt (`HomeworkService.MaxPhotosPerHandIn`).
2. **Fehler werden nicht bearbeitet, nur eingetragen und gelöscht.** Begründung: spart ein PATCH mit Klar-Schaltern; Kosten: Tippfehler = neu eintragen.
3. **Verweis auf eine Übung fällt bei gelöschter Übung auf `null`, der Text bleibt.** Kosten: kein Kartenindex-Abgleich gegen die Übung (🟢).
4. **Klassen-Seite im Bereich „Erstellen"**, nicht neutral: ein Lehrer-Konto sieht nur diese Perspektive.

## Rote Proben (erwartet/gemessen)

Scan: Zählung ohne `DeletedAt`-Filter 1/1; Limit 11 statt 10 1/2 (Fall 3 prüft die Grenze mit). Fehler: Eigentumsprüfung weg 1/1; Löschen-Ergebnis vertauscht 1/1. Frontend Korrektur: Leer-Check + Zählung 2/2 (danach Leer-Check durch Sperre ersetzt, nicht neu gemessen). Klassen-Vitest: nicht gesondert gemessen.

## Fünfer-Zähler: Grenze überschritten (7 vor Fixes)

Backend-Review 🟡 ×2 (Dateien bleiben bei IO-Fehler liegen – **offen**, Orphan-Sweep; Parallel-Löschung → 500 statt 404 – behoben). Frontend-Review 🟡 ×5: Neben-Tests ohne Mocks, Pflichtfeld-Regel, Eingabefeld nicht geleert, 410 beim Bildabruf – behoben; **offen:** keine Dateigrößen-Vorprüfung im Browser. 🟢 offen: Seitennummern verschieben sich nach Löschen, wechselnder Knopfname, Fehler-Löschen ohne Rückfrage, Ratsche bei 100 Fehlern, `ItemIndex` ohne Abgleich.
Ohne Zählung (vorhergesagt): SchemaGuard-FK-Zeilen (3), Ratsche unpaginierter GETs 40→41, `FullRunTouchedActions` 382→389 (Vorhersage, ohne Volllauf nicht gemessen).

## Betroffene Bestandstests

`ConventionGuardTests` (Ratsche 41), `SchemaGuardTests` (3 Zeilen), `EndpointCoverageGuard` (389), `VaterClassTests.test.tsx` (zwei Fälle mocken die neuen Abfragen).

## Migrationen

`KlassenarbeitScans`, `KlassenarbeitFehler` (nur Erweiterung der Kette; reine CreateTable, **nicht** an einer DB-Kopie geprobt). `docs/openapi/v1.json` neu geschrieben – beim Merge neu erzeugen, nicht von Hand lösen.

## Nicht ausgeführt

Volle Release-Suite, Browser-Rollengang, E2E, Ollama.

## Retro (nur Vorschlag)

(1) `docs/openapi/v1.json` gehört in denselben Commit wie ein DTO – mein erster Commit ließ es aus. (2) Review vor dem Zählerstand der Nacht einplanen, nicht danach.
