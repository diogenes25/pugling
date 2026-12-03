---
tags: [typ/story, status/idee, bereich/lehrplan, rolle/supervisor]
aliases: [Stundenplan aus WebUntis lesen]
status: idee
prio: P1
art: Wunsch
wo: backend
quelle: docs/plan-stundenplan-tagesvorbereitung.md (Chat 2026-12-03, Schritt 1 N1)
unverifiziert: true
grund: ""
ersetzt_durch: []
---

# B-1445 · Stundenplan aus WebUntis lesen

Als **Supervisor** möchte ich, dass Pugling den Stundenplan meines Kindes aus WebUntis liest, damit die Tagesvorbereitung
weiß, welches Fach an welchem Tag dran ist, ohne dass ich ihn von Hand pflege.

## Ist-Stand am Code (nicht ausformuliert)

- `backend/Pugling.Api/Services/Supervisor/WebUntisConnector.cs` ruft nur `api/homeworks/lessons` ab. Ein Abruf des
  Stundenplans ist dort nicht gefunden.
- Der manuelle Stundenplan liegt in `TimetableEntities.cs` und `TimetableController.cs` und wirkt über
  `DailyPlanRules.cs:200` („Fach laut Stundenplan heute oder morgen“).
- Ob WebUntis einen Stundenplan-Endpunkt mit dem Elternzugang liefert, ist nicht geprüft.

## Offen

- Ausformulieren: Endpunkt in WebUntis prüfen, Speicherung (eigene Tabelle oder vorhandene `TimetableEntry` mit Quelle).
- Ob die Einträge gespeichert oder je Abruf geladen werden.

## Entscheidungen

1. **Quelle des Stundenplans: beides, WebUntis zuerst.** Die Datei (B-1446) ist der Ausweg, falls kein Zugang besteht.
   Folge: Der Connector braucht einen zusätzlichen Abruf, und B-1446 muss denselben Datenweg bedienen. Kosten: ein
   zweiter Eingangsweg, der dieselben Einträge schreibt.

## Verlauf

- **2026-12-03** — angelegt aus dem Plan `docs/plan-stundenplan-tagesvorbereitung.md`, Schritt 1 (N1). `unverifiziert` bleibt bis zum Ausformulieren.
- **2026-12-03** — Entscheidungen übernommen: alle fünf Empfehlungen aus `docs/fragen-vater-stundenplan-2026-12-03.md`, bestätigt durch den Nutzer (Quelle: Chat 2026-12-03). Stufe bleibt `idee`, bis ausformuliert.
