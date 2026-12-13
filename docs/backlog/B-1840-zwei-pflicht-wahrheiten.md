---
tags: [typ/story, status/idee, bereich/auswertung, rolle/supervisor]
aliases: [Zwei Pflicht-Wahrheiten]
status: idee
prio: P2
art: Frage
groesse: ""
wo: backend
migration: ""
vertragsbruch: ""
quelle: B-748 (Recherche 2026-12-12)
unverifiziert: true
grund: ""
ersetzt_durch: []
---

# B-1840 · Kurs-Ampel und Tagesauswertung können denselben Tag verschieden werten

Die Kurs-Ampel auf der Vater-Startseite misst die Pflicht eines Tages über Ziele (`TimelineDutyDone`, gelesen über
`ChildrenDashboardService.ChildDaysAsync`); die Tagesauswertung kann einen Tag im scharfen Modus nach den Planer-Aufgaben werten
(`DailyEvaluationService.cs:374`, ungeprüft). Ist der Planer scharf, könnte die Startseite „erfüllt“ zeigen, während die Auswertung
„verpasst“ sagt – oder umgekehrt. B-748 nimmt bewusst die Quelle der Ampel; welche Wahrheit gilt, entscheidet der Vater.

## Verlauf

- **2026-12-12** — angelegt aus der Recherche zu B-748 (Entscheidung 2 dort).
- **2026-12-13** — Nachbarfall aus B-592: ein nie gespielter Plan zeigt dem Vater „droht −X“, gebucht wird nichts (B-535). Im Auftrag
  des Nutzers als Ist-Stand entschieden (Protokoll `docs/pm-sitzung-2026-12-13-g.md`, Runde 2); für diese Frage nur zur Kenntnis.
