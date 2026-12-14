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

## Entscheidungen

Entscheidet wie der Vater (Autonomer Modus), nach Empfehlung des Agenten:

1. **Jetzt nicht bauen.** Am Code geprüft: Spiel-Antworten zählen zum Lernstand (`KnowledgeCalculator`: Quelle `Game`, Stufe `AssignStage`), `DailyPlanner` (Zeile 267) liest sie bewusst nicht als gestriges Üben-Ergebnis (das Spiel zählt jeden Fehler, aber nur den ersten Treffer je Wort und Tag); `IsGoalMetAsync` kennt keine Spiel-Level. Eine Pflicht durch Spielen wäre eine neue Regel am Planer-Kern (`IsGoalMetAsync`) plus Spalte an `PlanPosition` samt Migration – und die Spur Planer läuft parallel. *Kosten:* wer spielt, erfüllt keine Pflicht; der Anreiz bleibt Trophäen/Truhe/Münzen.
2. **Wenn gebaut:** nach dem Merge der Planer-Spur, als eigene Story mit Vorbedingung, dass Spielen den Lernstand nicht schneller hebt als Üben (Anti-Cheat: Spielwörter gelten nur mit der Quelle `Game`, nie als Abschlusstest, nie bei `RequireTypedTest` – wie in B-822 entschieden).
3. **Der Zweck wird teilweise schon getragen:** die Spiel-Truhe (Vokabeln des Tages) und der Pfad belohnen das Spielen, ohne die Pflicht zu berühren; wie stark das trägt, zeigt erst die Heimnetz-Nutzung.

## Verlauf

- 2026-11-22 · `idee` angelegt beim Teilen von B-822 (Entscheidung 8).
- **2026-12-14** (Nachtlauf A, Triage) — nicht angefasst: „Level je Test“ wäre ein neues Feld an `PlanPosition` samt Migration und Änderung an `IsGoalMetAsync` (Planer-Kern, Spur B läuft parallel). Bau erst nach dem Merge der Spuren; vor dem Bau ist zu prüfen, ob die Spiel-Aufgaben (Trophäen/Truhe, Etappe 3) den Zweck schon tragen.
- **2026-12-14** (Nachtlauf 3/a) — Freigabe des Nutzers (Autonomer Modus) 2026-12-14, Entscheidung nach Empfehlung des Agenten. Entscheidungen 1–3: nicht gebaut, Begründung am Code; bleibt `idee`.
