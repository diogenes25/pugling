---
tags: [typ/story, status/idee, bereich/auswertung, bereich/ki-agent, rolle/supervisor]
aliases: [Zusammenfassung außerhalb des 28-Tage-Fensters]
status: idee
prio: P3
art: Defekt
groesse: ""
wo: backend
migration: nein
vertragsbruch: nein
quelle: docs/pm-sitzung-2026-12-03-d.md
grund: ""
ersetzt_durch: []
entgangen_bei: []
wartet_auf: ""
---

# B-1430 · `PUT …/evaluations/{day}/summary` nimmt einen Tag außerhalb des 28-Tage-Fensters an, wenn er noch Zeilen hat

## User Story

Als **Vater** möchte ich, dass eine Zusammenfassung nur an einem Tag steht, den die Auswertung auch zeigt, damit Doku, Fehlermeldung und
Verhalten übereinstimmen.

## Ist-Stand am Code

Gefunden vom `pugling-reviewer` im Nachtlauf d vom 2026-12-03 (B-739, 🟡), **nicht behoben** – der Lauf endete am Fünfer-Zähler.

- `backend/Pugling.Api/Services/Supervisor/DailySummaryService.cs` (`SetAsync`) prüft nur `day >= Today` und ob eine `DailyEvaluation`-Zeile
  besteht. Gespeicherte Zeilen werden beim Verlassen des Fensters nicht gelöscht (`DailyEvaluationService` löscht nur wiedereröffnete Tage).
- Controller-Doku, `ApiErrors.DayNotEvaluated`, die 409-Meldung und die Agenten-Ausgabe versprechen „älter als 28 Tage → 409“.
- `ZusammenfassungTests.Tag_ohne_Auswertung_nimmt_keine_Zusammenfassung` nimmt `Today - 40`, der nie Zeilen hatte – der Fall kann für eine
  fehlende Fensterprüfung nicht rot werden.

## Die echte Lücke

Entweder die Fensterprüfung einziehen (`day < Today - WindowDays` → `null`) und im Test eine alte gespeicherte Zeile säen, oder das Versprechen
aus Doku, Meldung und Agententext streichen. Welche Richtung: beim Grillen (`art: Defekt`, autonom grillbar).
