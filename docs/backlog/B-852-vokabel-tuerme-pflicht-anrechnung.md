---
tags: [typ/story, status/idee]
aliases: []
status: idee
prio: P3
art: Wunsch
groesse: ""
wo: "beides"
migration: ""
vertragsbruch: ""
quelle: B-822
unverifiziert: true
grund: ""
ersetzt_durch: []
---

# B-852 · Vokabel-Türme: N bestandene Level erfüllen die Pflicht einer Position

Teil 3 von 4 aus B-822, setzt B-851 voraus. `PlanPosition` bekommt „Level je Test" (Vorgabe 0 = aus);
`IsGoalMetAsync` erkennt N bestandene Level im Zeitraum als bestandenen Test, nie bei `RequireTypedTest`.
Dazu die Vater-Web-Einstellungen für „Level je Test" und das Minutenlimit.
Entscheidungen und Akzeptanzkriterien: [B-822](B-822-vokabel-tuerme-natives-spiel.md); Spielidee und
Technik: [turm-spiel-plan.md](../turm-spiel-plan.md).

## Verlauf

- 2026-11-22 · `idee` angelegt beim Teilen von B-822 (Entscheidung 8).
- **2026-12-14** (Nachtlauf A, Triage) — nicht angefasst: „Level je Test“ wäre ein neues Feld an `PlanPosition` samt Migration und Änderung an `IsGoalMetAsync` (Planer-Kern, Spur B läuft parallel). Bau erst nach dem Merge der Spuren; vor dem Bau ist zu prüfen, ob die Spiel-Aufgaben (Trophäen/Truhe, Etappe 3) den Zweck schon tragen.
