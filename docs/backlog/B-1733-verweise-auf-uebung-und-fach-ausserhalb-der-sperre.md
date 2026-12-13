---
tags: [typ/story, status/abgenommen, bereich/katalog, rolle/creator, rolle/supervisor]
aliases: [Verweise auf Übung und Fach außerhalb der Sperre]
status: abgenommen
prio: P3
art: Defekt
groesse: S
wo: backend
migration: nein
vertragsbruch: nein
quelle: docs/pm-sitzung-2026-12-12-a.md
grund: ""
ersetzt_durch: []
entgangen_bei: [B-1710, B-1711, B-1713, B-1732]
wartet_auf: ""
nachgeschaut: "2026-12-13"
---

# B-1733 · Noch mehr Schreiber prüfen Übung oder Fach außerhalb der Sperre

**User Story:** Als Vater oder Creator möchte ich, dass Hausaufgabe, Recht, Bewertung und Markierung neben dem
Löschen ihres Fachs bzw. ihrer Übung antworten wie nacheinander, statt mit einem Serverfehler.

## Ist-Stand am Code

Umfang aus dem Modell: Fremdschlüssel auf `Subject`, `TextbookSeries`, `SeriesUnit`, `Exercise` (38 Spalten in
`Models/*`). Nachgestellt an `515597ff` (`SchreibsperreFensterTests`, Release), je **500**:

- `HomeworkController.Create` (`:50`): `Subjects.AnyAsync` ohne Sperre, danach `HomeworkService.CreateAsync` (`:72`).
- `ExerciseGrantsController.Add` (`:62-81`): `EnsureOwnerAsync` ohne Sperre, danach Einfügen.
- `ExerciseRatingsController.Rate` (`:54`, `UpsertAsync` `:98`): Prüfung ohne Sperre; der Wiederholungsweg für eine
  Unique-Kollision (`catch DbUpdateException`) trifft den Fremdschlüssel ein zweites Mal.
- `TagsController.TagExercises` (`:175-213`): Tag und Übungen ohne Sperre geprüft.

Gelesen, **kein 500**: `SchoolTimetableService.cs:70-79` und `SchoolHomeworkImportService.cs:66-72` fangen
`DbUpdateException` (der Stundenplan antwortet `409 concurrency_conflict`). Der Hausaufgaben-Import verwirft dabei aber
still (Review Sprint 210) → [B-1780](B-1780-schul-hausaufgaben-import-verschluckt-fach-loeschen.md).
`SubjectLevelService.cs:53-74` schreibt nur Fächer aktiver Pläne, deren Löschen `409 subject_in_use` ist.

## Entscheidungen

1. Muster B-1713/B-1732: Transaktion (`BEGIN IMMEDIATE`) vor der ersten Verweisprüfung, Commit nach dem letzten
   Schreiben. Bei `TagExercises` vor dem Lesen des Tags, weil auch dessen Löschen in den Spalt fällt.
2. **Zurückgestellt:** `RemarksController.cs:181-191` (Dev-Werkzeug; prüft Kind, Plan, Position und Übung ohne
   Sperre). Kein Produktweg, niedrigste Priorität der Idee; bei Bedarf eigene Story.
3. Die Unique-Wiederholung in `Rate` bleibt: unter der Sperre ist sie toter Pfad, aber harmlos.

## Akzeptanzkriterien

1. Hausaufgabe mit Fach S neben `DELETE subjects/S`: `201` + `204`, Fach der Hausaufgabe `null`.
2. Recht vergeben neben Löschen der Übung: `201` + `204`, kein Recht bleibt.
3. Bewerten neben Löschen der Übung: `200` + `204`, keine Bewertung bleibt.
4. Markieren neben Löschen der Übung: `200` + `204`, keine Markierung bleibt.

## Angriffsplan

Vier Controller, je Sperre vor der Prüfung. Testweg: `SchreibsperreFensterTests` (vier Fälle), Nachbarklassen,
Rückspiel-Probe je Datei, volle Suite.

## Verlauf

- **2026-12-12** — angelegt in Spur a ([Protokoll](../pm-sitzung-2026-12-12-a.md)) aus dem Review von Sprint 2.
- **2026-12-13** — ausformuliert, allein gegrillt (Freigabe 1, `Defekt`) und geschätzt (S) in Spur a
  ([Protokoll](../pm-sitzung-2026-12-13-a.md)); nachgestellt: AK 1–4 je **500** an `515597ff`.
- **2026-12-13** — AK 1 → `SchreibsperreFensterTests` Z. 200, AK 2 → Z. 222, AK 3 → Z. 242, AK 4 → Z. 260. Rückspiel je Datei auf `HEAD` (Debug): `HomeworkController` → genau AK 1 rot, `ExerciseGrantsController` → AK 2, `ExerciseRatingsController` → AK 3, `TagsController` → AK 4 (je erwartet 1, gemessen 1); Grundlinie danach 11/11 grün.
- **2026-12-13** — `pugling-reviewer`: 🟢 veralteter Kommentar an der Unique-Wiederholung in `Rate` behoben (ohne Zählung); Schreiber außerhalb des Diffs → [B-1780](B-1780-schul-hausaufgaben-import-verschluckt-fach-loeschen.md), [B-1781](B-1781-letzten-owner-gleichzeitig-entfernen.md), [B-1782](B-1782-tag-loeschen-neben-klassenarbeit-verknuepfen.md). Volle Suite `dotnet test Pugling.sln -c Release` (1 h unter Last der Spuren b–d): 3588/3590; rot nur `ContractDocumentTests.Vertragsdokument_WirdGeschrieben…` und `OpenApiExampleTests.OpenApi_Enthaelt…` mit „client aborted“ nach 4–7 min, allein 5/5 grün.
- **2026-12-13** — abgenommen (Spur a, Sprint 210). Rollengang an der Kopie (:5211 statt :5201, um die Nachbarspuren nicht zu treffen; Server nach dem letzten Edit gestartet, danach per PID beendet): 36/36 Schritte: Hausaufgabe mit Fach `201`, unbekanntes Fach `400 invalid_reference`, Recht `201`/idempotent `200`/unbekannte Übung `404`, Bewerten `200`/Überschreiben `200`/eigene Übung `403 cannot_rate_own_exercise`, Markieren `200`/unbekannte Übung `400 invalid_reference`.
