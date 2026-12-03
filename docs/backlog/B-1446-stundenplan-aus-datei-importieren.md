---
tags: [typ/story, status/idee, bereich/lehrplan, rolle/supervisor]
aliases: [Stundenplan aus Datei importieren]
status: idee
prio: P1
art: Wunsch
wo: beides
quelle: docs/plan-stundenplan-tagesvorbereitung.md (Chat 2026-12-03, Schritt 1 N2)
unverifiziert: true
grund: ""
ersetzt_durch: []
---

# B-1446 · Stundenplan aus Datei importieren

Als **Supervisor** möchte ich den Stundenplan meines Kindes aus einer Datei einlesen können, falls kein WebUntis-Zugang
besteht, damit die Tagesvorbereitung trotzdem funktioniert.

## Ist-Stand am Code (nicht ausformuliert)

- Ein Datei-Import des Stundenplans ist im Code nicht gefunden. Gepflegt wird er nur von Hand über `TimetableController`.
- Welches Dateiformat der Vater liefern kann (WebUntis-Export, CSV, iCal), ist nicht geklärt.

## Offen

- Ausformulieren: Format festlegen, Parser-Test mit Beispieldatei.
- Entscheidung des Vaters, welche Datei er exportieren kann.

## Entscheidungen

1. **Quelle des Stundenplans: beides, WebUntis zuerst.** Diese Datei ist der Ausweg, falls kein WebUntis-Zugang besteht
   (B-1445). Folge: Beide Wege schreiben in dieselben Einträge. Kosten: ein zweiter Eingangsweg.

## Verlauf

- **2026-12-03** — angelegt aus dem Plan `docs/plan-stundenplan-tagesvorbereitung.md`, Schritt 1 (N2) als Fallback zu B-1445. `unverifiziert` bleibt bis zum Ausformulieren.
- **2026-12-03** — Entscheidungen übernommen: alle fünf Empfehlungen aus `docs/fragen-vater-stundenplan-2026-12-03.md`, bestätigt durch den Nutzer (Quelle: Chat 2026-12-03). Stufe bleibt `idee`, bis ausformuliert.
