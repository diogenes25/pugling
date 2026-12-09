---
tags: [typ/story, status/geschaetzt, bereich/katalog, rolle/creator]
aliases: [Ziel löschen gegen Vorstufe anlegen]
status: geschaetzt
prio: P3
art: Defekt
groesse: S
wo: backend
migration: nein
vertragsbruch: nein
quelle: docs/pm-sitzung-2026-12-04-l.md
grund: ""
ersetzt_durch: []
entgangen_bei: []
wartet_auf: ""
---

# B-1530 · Ein Ziel löschen, während jemand eine Vorstufe darauf anlegt, endet in einem 500

Nachbar von [B-860](B-860-aufbau-weg-wettlauf-baut-kette.md), beim Entwickler-Brief gefunden. Keine Kette, kein
Datenverlust; darum nicht in B-860 mitgenommen (dessen Ziel ist ohne diesen Fall erfüllt). `entgangen_bei` bleibt leer: der
Fall liegt im Code von B-700, ein Rennen, das dessen Abnahme nicht prüfen sollte.

## User Story

Als **Creator** möchte ich beim Löschen einer Übung, die gerade jemand als Ziel einer Vorstufe wählt, eine klare Antwort
(„ist Ziel einer Vorstufe“ oder „gelöscht“), damit ich nicht vor einem Serverfehler stehe.

## Ist-Stand am Code (geprüft 2026-12-09, Spur d)

- `Delete` (`backend/Pugling.Api/Controllers/Creator/ExerciseControllerBase.cs:625-650`) prüft „hat dieses Ziel Vorstufen?“
  (`BuildTargetExerciseId == exerciseId`, Zeile 640) und löscht danach – ohne die Sperre aus B-860
  (`BuildPathLockAsync`, Zeile 297, genommen nur von Anlegen Zeile 476 und Bearbeiten Zeile 576).
- Der Fremdschlüssel steht auf `NoAction` (`Data/PuglingDbContext.cs:600-602`). Nachgestellt:
  `ZielLoeschenWettlaufTests.Ziel_Loeschen_Neben_Vorstufe_Anlegen_Endet_Nie_Im_500` rot mit `InternalServerError` am
  Stand `cefb46a4`.

## Entscheidungen

1. **`Delete` nimmt dieselbe Sperre** wie Anlegen und Bearbeiten mit Ziel (Transaktion, auf SQLite `IMMEDIATE`) und
   bestätigt sie nach dem Speichern. Begründung: dann laufen Prüfung und Löschen in einem Schritt; ein gleichzeitiges
   Anlegen wartet am Beginn und findet danach entweder kein Ziel mehr (`400 invalid_reference`, wie ein Anlegen nach dem
   Löschen) oder hat vorher gewonnen (`409 exercise_is_build_target`). Kosten: jedes Löschen einer Übung nimmt kurz die
   Schreibsperre – Löschen ist selten.
2. Die zweite Sperrprüfung im `Delete` (Verwendung in Plänen, `ExerciseUsageQueries`) hat dieselbe Form gegenüber der
   Positions-Anlage, die keine Sperre nimmt; nicht nachgestellt, nicht in dieser Story: [B-1602](B-1602-uebung-loeschen-gegen-position-anlegen.md).

## Akzeptanzkriterien

1. `POST X {target: T}` neben `DELETE T`: entweder 201 + `409 exercise_is_build_target` (T steht noch) oder 204 +
   `400 invalid_reference`; nie 500. *Rot, wenn:* `Delete` ohne Sperre prüft.
2. Ein Löschen unter der Sperre bleibt gelöscht (204, danach 404). *Rot, wenn:* das `Commit` fehlt.

## Schätzung

- **Größe S**, `wo: backend`, keine Migration, kein Vertragsbruch.
- **Risiko:** die Sperre ist eine Transaktion – ohne `Commit` rollt das Löschen still zurück (AK 2 hält das).
- **Testweg:** `ZielLoeschenWettlaufTests` (20 Runden, Vorbild `AufbauStufeWettlaufTests`); Mutanten „ohne Sperre“ und
  „ohne Commit“.

## Verlauf

- **2026-12-03** — angelegt im Nachtlauf l ([Protokoll](../pm-sitzung-2026-12-04-l.md)), aus dem Brief zu B-860.
- **2026-12-09** — Spur d ([Protokoll](../pm-sitzung-2026-12-09-d.md)): mit einem Wettlauf-Test rot nachgestellt (500),
  allein gegrillt (Defekt) und geschätzt.
