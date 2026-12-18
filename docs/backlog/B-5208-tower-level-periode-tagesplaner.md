---
tags: [typ/story, status/abgenommen, bereich/turmspiel, rolle/student]
aliases: []
status: abgenommen
prio: P3
art: Defekt
groesse: S
wo: backend
migration: nein
vertragsbruch: nein
quelle: "Review B-4701 (Spur g, 2026-12-15)"
unverifiziert: false
grund: ""
ersetzt_durch: []
wartet_auf: ""
---

# B-5208 · Level-Zähler des Spiels nimmt an Tagesplaner-Tagen die falsche Periode

`TowerLevelCredit.ProgressOnAsync` (B-4701) nimmt `DutyCadenceOn`; die Engine urteilt an einem Tag, den der Tagesplaner führt, über `CadenceOn` (Task zählt als Daily, B-1036). Eine Weekly-Position mit Tages-Task zeigt dem Kind „x von y diese Woche“, die Engine prüft nur den Tag; eine freie Position mit Task zeigt 0/0, obwohl Level gutgeschrieben werden. Fix: Periode aus derselben Quelle wie `IsGoalMetInAsync` (Cadence an `ProgressAsync` durchreichen), dazu ein Test Weekly + Tages-Task.

## Verlauf

- **2026-12-15** — gefunden vom Backend-Reviewer (🟡) in Spur g; nicht behoben: braucht `ChildDutyDays` im `TowerGameService` und gehört vor die Godot-Anzeige B-5201.
- **2026-12-16** — gegen den Code geprüft (Befund stimmt: `ProgressOnAsync` las `DutyCadenceOn`) und gebaut: `TowerLevelCredit.ProgressOnAsync/ProgressOnManyAsync` nehmen die Kadenz von außen, `TowerGameService` reicht `PositionProgressService.CadenceOn` (mit `ChildDutyDays`) durch; Übersicht und Level-Ende zeigen damit dieselbe Periode, die `IsGoalMetInAsync` urteilt. Test `An_Planer_Tagen_Zaehlt_Das_Spiel_Die_Periode_Der_Aufgabe` (rote Probe: Übersicht auf `DutyCadenceOn` zurück → freie Position mit Tages-Task zeigt 0 statt 2). `TowerLevelDutyTests`/`TowerFree*`/`TowerGame*` 59 grün. Keine Migration. Offen bis `abgenommen`: Reviewer, Rollengang.
- **2026-12-17** — Freigabe des Nutzers (Autonomer Modus) 2026-12-17 (Spur b). Reviewer-Lauf der Spur deckt nur B-5213/B-5206; B-5208 wartet weiter auf Reviewer und Rollengang (kein Reviewer-Befund bekannt) – Stand `in-arbeit`.

- **2026-12-18** — Freigabe des Nutzers (Autonomer Modus) 2026-12-18, Entscheidung nach Empfehlung des Agenten. Review `pugling-reviewer`: alle drei Aufrufer von `ProgressOn*` nehmen die Kadenz aus `CadenceOn`; kein 🔴/🟡. 🟢 Testlücke Weekly + Tages-Task (braucht einen Level-Lauf von gestern, in der UTC-Suite schwer zu setzen) → [B-7102](B-7102-tower-level-test-weekly-mit-tages-task.md). Rollengang-Ersatz: `TowerLevelDutyTests`/`TowerFree*`-Läufe (202 gefilterte Tests grün). **abgenommen.**
