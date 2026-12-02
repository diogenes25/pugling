---
tags: [typ/story, status/abgenommen, bereich/auswertung, bereich/ki-agent, rolle/supervisor]
aliases: [Zusammenfassung außerhalb des 28-Tage-Fensters]
status: abgenommen
prio: P3
art: Defekt
groesse: XS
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

## Entscheidungen

Autonom gegrillt (Freigabe 1, `art: Defekt`):

1. **Das Versprechen gilt, der Code zieht nach:** `SetAsync` lehnt einen Tag vor dem 28-Tage-Fenster ab (`409 day_not_evaluated`), auch
   wenn er noch gespeicherte Zeilen hat. Begründung: Doku, Meldung und Agententext sagen es schon; die Auswertung zeigt nur das Fenster, ein
   Text dahinter stünde nirgends sichtbar. Verworfen: das Versprechen streichen (vier Stellen Text statt einer Zeile Code).

## Akzeptanzkriterien

1. Ein Tag 35 Tage zurück mit gespeicherter Zeile nimmt keine Zusammenfassung (`409 day_not_evaluated`, nichts gespeichert). *Rot, wenn* die
   Fensterprüfung fehlt.
2. Der älteste Tag im Fenster (heute − 28) nimmt eine an. *Rot, wenn* die Grenze um einen Tag zu eng ist.

## Verlauf

- **2026-12-02** — angelegt im Nachtlauf d (Reviewer-Fund zu B-739); `idee` → `in-arbeit` in Sprint 2 von Nachtlauf d (autonom gegrillt
  und geschätzt nach Freigabe 1, XS, keine Migration).
- **2026-12-02** — `in-arbeit` → `abgenommen` (Nachtlauf d, Sprint 2). Rote Probe vor dem Fix: `Fenster_gilt_auch_fuer_einen_alten_Tag_mit_Zeilen`
  fiel an Zeile 227 (erwartet `409`, gemessen `200` für heute − 35 mit gespeicherter Zeile). Fix: Fensterprüfung in `SetAsync`. Mutanten M20
  (Prüfung weg) und M21 (`<=` statt `<`, eine Tag zu eng) rot.
