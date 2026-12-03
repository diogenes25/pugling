---
tags: [typ/story, status/ausformuliert, bereich/lehrplan, rolle/supervisor]
aliases: [Stundenplan aus Datei importieren]
status: ausformuliert
prio: P1
art: Wunsch
wo: beides
quelle: docs/plan-stundenplan-tagesvorbereitung.md (Chat 2026-12-03, Schritt 1 N2)
grund: ""
ersetzt_durch: []
wartet_auf: "Vater: welches Dateiformat (WebUntis-Export, CSV, iCal) er liefern kann – mit einer Beispieldatei"
---

# B-1446 · Stundenplan aus Datei importieren

Als **Supervisor** möchte ich den Stundenplan meines Kindes aus einer Datei einlesen können, falls kein WebUntis-Zugang
besteht, damit die Tagesvorbereitung trotzdem funktioniert.

## Ist-Stand am Code

Geprüft am 2026-12-03 auf dem Branch `nachtlauf/2026-12-03-stundenplan` (nach B-1445).

- Gepflegt wird der Stundenplan von Hand über `TimetableController` (`backend/Pugling.Api/Controllers/Supervisor/TimetableController.cs`,
  `POST`/`DELETE` je Eintrag) und seit B-1445 aus WebUntis (`POST …/timetable/school-import`).
- Der gemeinsame Schreibweg steht: `TimetableEntry.Source` unterscheidet `Manual` und `WebUntis`
  (`backend/Pugling.Contracts/Common/TimetableBaseTypes.cs`); ein Import ersetzt nur die Einträge seiner Quelle
  (`backend/Pugling.Api/Services/Supervisor/SchoolTimetableService.cs`, `RemoveRange` nach Quelle). Ein Datei-Import
  bekäme einen eigenen Wert und denselben Weg.
- Ein **Dateiformat ist im Code und in der Doku nicht belegt**: kein Parser für CSV, iCal oder einen WebUntis-Export
  (`grep -riE "ical|\.ics|csv"` über `backend/Pugling.Api` und `frontend/src`: kein Stundenplan-Treffer), kein Upload eines
  Stundenplans. Auch der Plan (`docs/plan-stundenplan-tagesvorbereitung.md`, „Format nach Entscheidung") lässt es offen.

## Die echte Lücke

Ein zweiter Eingangsweg in dieselben Einträge, der eine Datei liest – welches Format, entscheidet der Vater.

## Entwurf der Akzeptanzkriterien

1. Eine Datei im vereinbarten Format wird hochgeladen und ergibt je Wochentag × Fach einen Eintrag mit eigener Quelle.
2. Ein zweiter Import ersetzt nur die Datei-Einträge; von Hand gepflegte und WebUntis-Einträge bleiben.
3. Nicht zuordenbare Fächer werden gemeldet, nicht geraten (wie B-1445).
4. Eine unlesbare Datei ändert nichts und meldet die Zeile.

## Offene Punkte

1. **Welches Dateiformat?** WebUntis-Export (welcher?), CSV (welche Spalten?) oder iCal. Ohne eine Beispieldatei des Vaters
   ist jede Wahl geraten.

## Entscheidungen

1. **Quelle des Stundenplans: beides, WebUntis zuerst.** Diese Datei ist der Ausweg, falls kein WebUntis-Zugang besteht
   (B-1445). Folge: Beide Wege schreiben in dieselben Einträge. Kosten: ein zweiter Eingangsweg.

## Verlauf

- **2026-12-03** — angelegt aus dem Plan `docs/plan-stundenplan-tagesvorbereitung.md`, Schritt 1 (N2) als Fallback zu B-1445. `unverifiziert` bleibt bis zum Ausformulieren.
- **2026-12-03** — Entscheidungen übernommen: alle fünf Empfehlungen aus `docs/fragen-vater-stundenplan-2026-12-03.md`, bestätigt durch den Nutzer (Quelle: Chat 2026-12-03). Stufe bleibt `idee`, bis ausformuliert.
- **2026-12-03** — Nachtlauf Stundenplan ([Protokoll](../pm-sitzung-2026-12-03-stundenplan.md)): **ausformuliert**, dann
  **angehalten**: das Dateiformat folgt aus keiner Entscheidung und ist im Ist-Stand nicht belegt (Auftrag: „nicht raten").
  Offener Punkt 1 geht als Frage an den Vater (`wartet_auf`).
