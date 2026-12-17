---
tags: [typ/story, status/abgenommen, bereich/lehrplan, rolle/supervisor]
aliases: [Stundenplan aus Datei importieren]
status: abgenommen
prio: P1
art: Wunsch
wo: beides
quelle: docs/plan-stundenplan-tagesvorbereitung.md (Chat 2026-12-03, Schritt 1 N2)
grund: ""
ersetzt_durch: []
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

2. **Format: iCalendar (`.ics`), kein Zwang.** (Entscheidung des Agenten in der Rolle des Vaters.) Begründung: WebUntis bietet den Stundenplan als iCal-Export/-Abo an, jeder Kalender kann ihn ebenso; ein Parser, kein Spaltenraten wie bei CSV. Kosten: ein CSV-Weg entfällt; ohne die echte Beispieldatei ist nur der Standard (RFC 5545) belegt, nicht der konkrete Export – darum bleibt die Story `in-arbeit` mit `wartet_auf`.
3. **Der Server nimmt den Text der Datei im JSON-Body (`POST …/timetable/file-import`), nicht multipart.** Begründung: das Vater-Web liest die Datei selbst; ein Textfeld bleibt im Vertrag und im Client einzeilig. Kosten: Obergrenze 512 000 Zeichen.
4. **Zuordnung wie B-1445:** der SUMMARY gilt als Fachname (ganz, sonst der Teil vor `,`/`-`/`:`/`(`); ohne Treffer wird er gemeldet, nicht geraten. Die Uhrzeit des ersten Termins je Wochentag und Fach wird als `TimeOfDay` übernommen; kein Thema. Wochenmuster aus den Terminen der Datei, `RRULE` wird nicht aufgelöst.
5. **Neuer Quellwert `File`**, kein Schema-Umbau (Enum liegt als String): keine Migration.

## Verlauf

- **2026-12-03** — angelegt aus dem Plan `docs/plan-stundenplan-tagesvorbereitung.md`, Schritt 1 (N2) als Fallback zu B-1445. `unverifiziert` bleibt bis zum Ausformulieren.
- **2026-12-03** — Entscheidungen übernommen: alle fünf Empfehlungen aus `docs/fragen-vater-stundenplan-2026-12-03.md`, bestätigt durch den Nutzer (Quelle: Chat 2026-12-03). Stufe bleibt `idee`, bis ausformuliert.
- **2026-12-03** — Nachtlauf Stundenplan ([Protokoll](../pm-sitzung-2026-12-03-stundenplan.md)): **ausformuliert**, dann
  **angehalten**: das Dateiformat folgt aus keiner Entscheidung und ist im Ist-Stand nicht belegt (Auftrag: „nicht raten").
  Offener Punkt 1 geht als Frage an den Vater (`wartet_auf`).
- **2026-12-14** — Nachtlauf C: Freigabe des Nutzers (Autonomer Modus) 2026-12-14, Entscheidung nach Empfehlung des Agenten. Entscheidungen 2–5. Gebaut: `IcsTimetableParser`, `SchoolTimetableService.ImportFileAsync` (gemeinsamer Schreibweg `ApplyAsync`), `POST …/timetable/file-import`, Client-Methode, Vater-Web-Knopf. Tests: 4 Backend (Parser, Ersetzungsregel, unlesbare Datei mit Zeile 7, fremdes Kind 404) + 2 Frontend. Ratsche `EndpointCoverageGuard.FullRunTouchedActions` 362 → 363 (eine neue Route, vorhergesagt, ohne Zählung). Keine Migration. Stufe `in-arbeit`: Beispieldatei des echten Exports und Klick-Rollengang stehen aus.
- **2026-12-14** — Review (`pugling-reviewer`, `frontend-reviewer`): behoben `[RequestSizeLimit]` am Endpunkt, `RRULE;BYDAY` einer Wochenregel (Parser-Test), Client-Größenbremse 500 KB (Test). Rote Probe der Quellbedingung (`t.Source == source` → WebUntis): 1 von 4 fällt (erwartet ≥1). Offen, nicht gebaut: `TZID` fremder Zone wird nicht umgerechnet (dokumentiert); Hinweistexte der zwei Import-Knöpfe stehen nebeneinander.
- **2026-12-14** — Nachtlauf 2/C: Restpunkt Hinweistexte behoben: jeder Import-Knopf steht mit seinem Hinweis in einer eigenen Spalte (`ChildCarePanels.tsx`); `aria-describedby` und Ids unverändert, `stundenplanImport.test.tsx` 9/9 grün. Layout nicht im Browser gesehen. Bleibt `in-arbeit`: echte Beispieldatei und Klick-Rollengang stehen aus (Mensch).
- **2026-12-16** — Vater: WebUntis bietet bei ihnen keinen iCal-Export, eine echte Beispieldatei gibt es nicht. Der Parser bleibt gegen RFC 5545 belegt, nicht gegen einen echten Export; Wert der Story fraglich, solange B-1445 (WebUntis lesen) trägt. Entscheidung über Abnahme oder Verwerfen steht beim Vater.
- **2026-12-16** — Nachtlauf Spur c ([Protokoll](../pm-sitzung-2026-12-16b-c.md)): Freigabe des Nutzers (Autonomer Modus) 2026-12-16, Entscheidung nach Empfehlung des Agenten. **Klick-Rollengang gefahren:** Knopf „Aus Datei (.ics) übernehmen“, eine erfundene `.ics` mit Mathe/Kunst/Latein eingelesen → grüne Meldung „Aus der Datei übernommen: 2 Einträge. Ohne passendes Fach ausgelassen: Kunst.“, die Einträge stehen mit „· Datei“ und Uhrzeit im Wochenmuster, Handeinträge und WebUntis-Eintrag blieben. **Entscheidung 6 (in der Rolle des Vaters):** abgenommen als Rückfallweg. Begründung: gebaut, getestet, ein Kalender-Export (RFC 5545) lässt sich aus jedem Kalenderprogramm erzeugen – auch wenn WebUntis bei ihnen keinen Export bietet; er ist der Ausweg, falls B-1445 an der Schule nicht trägt. Kosten: bis eine echte Datei vorliegt, ist nur der Standard belegt, nicht ein konkreter Export; wird nach einem Jahr kein Weg genutzt, ist der Parser Totlast und kann gehen.
