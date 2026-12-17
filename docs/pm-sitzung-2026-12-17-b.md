---
tags: [typ/protokoll, bereich/pm]
---

# PM-Sitzung 2026-12-17, Spur b (Planer/Tagesplan, Backend)

Branch `claude/nachtlauf-2026-12-17-b-620f4e`. Freigabe des Nutzers (Autonomer Modus) 2026-12-17, Entscheidung nach Empfehlung des Agenten.

## Ergebnis

| Story | Stand | Was |
|---|---|---|
| B-5213 | in-arbeit | Schnitt 1 gebaut + Review (4 🟡 behoben): Hausaufgabe → Pflichtposition, kein eigener Malus. Schnitt 2 → B-6200 |
| B-5206 | in-arbeit | Backend `GET student/me/day-praise`; Oberfläche offen (Kind-Web) |
| B-5202 | in-arbeit | Backend stand; Zeile im Pfad bei B-5300 (Kind-Web) |
| B-5208 | in-arbeit | gebaut am 12-16; wartet auf Reviewer/Rollengang |
| B-4200 | – | Teil 2 in B-5206, Teil 1 begründet zurückgestellt |
| B-5215 | idee | reine Kinder-Web-Story, Spur c |
| B-1433 | wartet_auf Vater | unverändert |

Nichts auf `abgenommen`: kein Rollengang gegen die laufende App in dieser Nacht (nur Integrationstests als Ersatz).

## Migration

`DailyTaskHomework` (nullable `DailyTasks.HomeworkId`, FK `SetNull`, keine Rückfüllung). Die Migrationstests der Suite liefen grün; eine Probe an einer DB-Kopie mit Bestandsdaten steht aus.

## Rote Proben (erwartet/gemessen)

- Malus-Ausnahme entfernt → Strafzeilen erwartet 1, gemessen 2.
- Löschen streicht die Aufgabe nicht → erwartet 1, gemessen 2.

## Fünfer-Zähler: 4 von 5

Reviewer-Funde 🟡: Preis in den Ansichten, Löschen macht Aufgabe strafbar, Träger-Wahl vor Spielbarkeit, Warm-up-Dedupe über die Übung. Eigener Fund beim Bau: Zielregel ohne `Include(Exercise)` (Tageslob). Vorhergesagt, ohne Zählung: FK-Zeile in `SchemaGuardTests`, Ratsche `FullRunTouchedActions` 411 → 412. (Der Bau-Fund zählt streng nach Freigabe 11 → faktisch 5, Grenze nicht überschritten.)

## Betroffene Bestandstests

284 Tests der Bereiche Planer, Tagespflicht, Schema-/Konventions-Tore, Client-Route, Penalty-Notice, Homework grün. Die volle Suite lief **nicht**; die Ratsche 412 ist damit unverifiziert gegen einen Volllauf.

## Retro (nur Vorschlag)

Ein Pflichtlesen: jede neue „Preis"-Quelle (`PriceOn`, `TaskPenaltyCoinsOn`) gegen den Buchungsweg prüfen – der Doppel-Malus-Fund kam vom Reviewer, nicht vom Test.

## Nachtrag: B-6200 Schnitt 2 (schlank, in-arbeit)

Gebaut ohne Migration: Entwurf des nächsten Pflichttags (`GET …/daily-plans/next`, nie gespeichert) und abgeleiteter KI-Auftrag (`GET …/homework/exercise-requests`). Reviewer: 2 🟡 (Fachname fehlte im Entwurf – behoben; Auftrag schließt bei „Position existiert“ – bewusst, dokumentiert), 2 🟢 als Doku übernommen. Zähler damit 6 (Grenze 5 überschritten nach Freigabe 11 – hier angehalten). Pins: Array-GET-Zähler 47, `FullRunTouchedActions` 414. 107 gezielte Tests grün, Volllauf nicht gelaufen.
