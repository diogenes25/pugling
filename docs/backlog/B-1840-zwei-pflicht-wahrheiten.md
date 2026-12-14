---
tags: [typ/story, status/verworfen, bereich/auswertung, rolle/supervisor]
aliases: [Zwei Pflicht-Wahrheiten]
status: verworfen
prio: P2
art: Frage
groesse: ""
wo: backend
migration: ""
vertragsbruch: ""
quelle: B-748 (Recherche 2026-12-12)
unverifiziert: true
grund: "gegenstandslos, nachgeprüft 2026-12-14: Kurs-Ampel und Tagesauswertung lesen dieselbe Regel `CadenceOn`"
ersetzt_durch: []
---

# B-1840 · Kurs-Ampel und Tagesauswertung können denselben Tag verschieden werten

Die Kurs-Ampel auf der Vater-Startseite misst die Pflicht eines Tages über Ziele (`TimelineDutyDone`, gelesen über
`ChildrenDashboardService.ChildDaysAsync`); die Tagesauswertung kann einen Tag im scharfen Modus nach den Planer-Aufgaben werten
(`DailyEvaluationService.cs:374`, ungeprüft). Ist der Planer scharf, könnte die Startseite „erfüllt“ zeigen, während die Auswertung
„verpasst“ sagt – oder umgekehrt. B-748 nimmt bewusst die Quelle der Ampel; welche Wahrheit gilt, entscheidet der Vater.

## Entscheidungen

1. **Es gibt nur eine Wahrheit: die Aufgaben des Tages.** Begründung: Die Ampel (`ChildrenDashboardService` → `TimelineDutyDone` →
   `DutyStateAsync` → `CadenceOn`) und die Tagesauswertung (`AddDutiesAsync` → `ComputeDayAsync` → `CadenceOn`) fragen im scharfen Modus
   beide über `TaskPositionsOn`, welche Position an dem Tag eine Aufgabe trägt. `DailyEvaluationService.cs:374` (`Dormant`) liest nur
   die Marke für ruhende Strafen und wertet keinen Tag. Kosten: keine – zwei Feinheiten bleiben bewusst (die Ampel zählt auch
   ausgeschaltete Pläne, wenn sie erfüllt sind; die Auswertung liest nur aktive Pläne, „Known limit“ an `AddDutiesAsync`).

## Verlauf

- **2026-12-12** — angelegt aus der Recherche zu B-748 (Entscheidung 2 dort).
- **2026-12-13** — Nachbarfall aus B-592: ein nie gespielter Plan zeigt dem Vater „droht −X“, gebucht wird nichts (B-535). Im Auftrag
  des Nutzers als Ist-Stand entschieden (Protokoll `docs/pm-sitzung-2026-12-13-g.md`, Runde 2); für diese Frage nur zur Kenntnis.
- **2026-12-14** — Nachgeschaut: Behauptung „die Auswertung kann nach den Planer-Aufgaben werten, die Ampel nach Zielen“ nachgerechnet: `PositionProgressService.cs:139-142` (`CadenceOn`, von `DutyStateAsync` `:776` und `ComputeDayAsync` gelesen) gegen `DailyEvaluationService.cs:355-362` (`AddDutiesAsync` über `ComputeDayAsync`); `:374` ist nur `Dormant`. Keine Abweichung → `verworfen`. Freigabe des Nutzers (Autonomer Modus) 2026-12-14, Entscheidung nach Empfehlung des Agenten (Nachtlauf b, [Protokoll](../pm-sitzung-2026-12-14-b.md)).
