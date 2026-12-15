---
tags: [typ/story, status/idee, bereich/turmspiel, rolle/student]
aliases: []
status: idee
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
