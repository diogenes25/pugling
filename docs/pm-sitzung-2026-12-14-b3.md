---
tags: [typ/protokoll, bereich/pm]
aliases: [Nachtlauf 3/B 2026-12-14]
---

# Nachtlauf 3/B, 2026-12-14 (Spur Planer/Pflicht-Logik)

Branch `claude/nl-1214c-b-planer-bd5113`, Ausgangspunkt `main` 9a3696a3. Freigabe des Nutzers (Autonomer Modus) 2026-12-14, Entscheidung
nach Empfehlung des Agenten: `Wunsch`/`Frage` dieser Spur durften selbst gegrillt werden (Zeile im `## Verlauf` jeder Story). Kein Push, kein Merge nach main,
keine Heimnetz-/Echtdaten-Läufe; die Migrationsprobe lief an einer Kopie eines Backups.

## Sprint (roter Faden: Lernzeit, Stoff und Stufe stimmen mit dem überein, was Vater und Kind sehen)

| Story | Ergebnis | Beleg |
|---|---|---|
| B-781 | Server + Kind-Karte + Vater-Auswertung gebaut, `in-arbeit` (Uhr im Üben, Kind-Hub, Rollengang offen) | `LernzeitTests` 2/2, `TagesauswertungTests` 27/27 (vier Fälle auf Antwort-Zeitstempel umgebaut), vitest 827/827 in `src/sohn` |
| B-3201 / B-882 | Auswahlfeld „Start-Stufe“ im Bearbeiten gebaut, `in-arbeit` bis Browser-Rollengang | 4 neue vitest-Fälle; Probe: 2 von 4 fallen |
| B-3100 | Server + Übernehmen/Entfernen im Web gebaut, Migration `HomeworkStoff`; `in-arbeit` (Setzen von Hand fehlt im Web) | 10 Backend-Fälle, 3 vitest-Fälle; Proben 2 von 10, 1 von 21 |
| B-3101 / B-3102 | nicht begonnen (bauen auf B-3100 auf) | – |
| B-2301 | nachgeprüft, nicht gebaut: der Start über `extra-training` zahlt und ist gesperrt, es fehlt der Lauf-Weg B-3200 | – |
| B-1448 | Klammer, bleibt `ausformuliert` | – |
| B-1880 | Stand nachgeprüft (Bau dc4ebaa7 im Branch), offen nur der Rollengang | `git merge-base --is-ancestor` |
| B-617 | `verworfen` (Voraussetzung B-618 verworfen) | – |
| B-590 | nachgeprüft, bleibt `idee` | – |

## Migrationen (Kette nur verlängert)

- `20261214203415_HomeworkStoff` (`Homeworks.StoffSeriesUnitId`, `StoffWordFrom`, `StoffWordTo`, alle nullable; FK auf `SeriesUnits`, SetNull).
  An einer Kopie von `pugling.db.bak-auto-20261214-205915` geprobt: 12 Hausaufgaben vor und nach dem Start, drei neue Spalten, Verlaufseintrag da.
  **Zwischenfall:** der Probestart lauschte wegen `launchSettings.json` kurz (45 s) auf `:5200` statt `:5420` (Datenbank blieb die Kopie, die echte Datei wurde nicht geöffnet); danach nur noch mit `--no-launch-profile`.

## Betroffene Bestandstests

- `TagesauswertungTests` (Setup säte `ActiveSeconds = 300` ohne Antworten → jetzt fünf `ReviewEvent`s im Minutenabstand; der Nachtrag-Fall wartet 45 s zwischen Start und Antwort; drei Spät-Beweis-Fälle tragen ihre Zeit über Antworten). Mutationsprobe der Neufassung: Deckel entfernt → erwartet 90, gemessen 630 und 230.
- Fixtures mit `TodayResponse` (`fachStufe`, `sparzielLob`, `tagessichtWeg`): zwei neue Pflichtfelder.
- `SchemaGuardTests` (FK-Liste um `Homework.StoffSeriesUnitId`), `ContractDocumentTests` (schreibt `docs/openapi/v1.json`).

## Fünfer-Zähler (Sprint)

1. `pugling-reviewer` 🟡 B-3100: die Bestätigung prüfte weder Fach noch Buchart der Unit (ein Latein-Unit hätte als Englisch-Stoff gegolten) – Code + Test geändert (zählt).
2. `pugling-reviewer` 🟡 B-3100: kein Rollenfall für den neuen PUT (Kind-Token → 403) – Test ergänzt (zählt).
3. `frontend-reviewer` 🟡 B-781: Bereich 1–59 s der Karte ungetestet – Fall ergänzt (zählt).
Stand: 3 von 5. Nicht gezählt (🟢, bewusst nicht geändert): sieben zusätzliche Abfragen je Today-Aufruf (eine Definition für Kind und Vater), Dezimalpunkt statt Komma im Tempo, „Entfernen“ ohne Rückfrage (Vorschlag kommt zurück).

## Nachschau / nachgeschaut

- B-781: Quelle der Zeit nachgesehen: `ItemReviewEvent` trägt keine Runde und nur Vokabel-Items, `ReviewEvent` trägt `PracticeSessionId` und wird für jede Antwort geschrieben (`PositionPracticeController.cs:973`, `:1207`); Tests schreiben ihre Antworten in einer Abgabe mit einem Zeitstempel (`ItemProgressService.RecordAsync`), darum bleibt `TestSeconds`.
- B-1880: `git merge-base --is-ancestor dc4ebaa7 HEAD` = ja.
- B-2301: Behauptung „Start über `extra-training`“ gegen B-2302 Entscheidung 1 gelesen (gesperrt, zahlt) – Widerspruch.

## Offen (für den Vater / die nächste Nacht)

1. B-781: Uhr im Üben (`SohnPractice.tsx`), Lernzeit im Kind-Hub, E2E „Pause gedeckelt“.
2. B-3100: Setzen von Hand mit freier Unit-Auswahl im Web; B-3101, B-3102.
3. B-3201/B-882/B-1880: Browser-Rollengang.
4. B-2301 wartet auf B-3200.

## Retro (nur Vorschlag)

Ein Pflichtfeld im Vertrag (`TodayResponse`) bricht jede handgebaute Fixture im Frontend einzeln; ein gemeinsamer Fixture-Bauer `todayFixture()` je Vertragstyp würde das auf eine Stelle bringen.
