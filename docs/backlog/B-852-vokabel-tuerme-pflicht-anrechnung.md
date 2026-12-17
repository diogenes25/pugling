---
tags: [typ/story, status/in-arbeit]
aliases: []
status: in-arbeit
prio: P3
art: Wunsch
groesse: M
wo: "beides"
migration: ja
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

### Entscheidungen Nachtlauf 2026-12-15 (Spur E, Runde 4)

Der Nutzer hat Runde 4 freigegeben; die Entscheidungen 1–3 oben (2026-12-14: „jetzt nicht bauen“) sind damit **abgelöst**, weil ihre
Bedingung („nach dem Merge der Planer-Spur, mit B-851 gebaut“) eingetreten ist: B-851 steht, und der Auftrag der Runde legt den Schnitt
fest – Planer-Kernlogik bleibt bei Spur A, Spur E baut nur die Anrechnung. Am Code nachgeprüft: `IsGoalMetInAsync` hat genau einen Zweig für
prüfbare Typen (`TestAttempts … CountsAsPassed`), dort setzt die Anrechnung an; `TowerGameRun` kennt nur `Won`, keine Trefferzahl.

4. **Ein Feld, eine Zeile im Planer.** `PlanPosition.TowerLevelsPerTest` (int, 0 = aus, 0–5; sonst `400 validation_error`, nie 409). Im Planer
   steht nur ein `||` im Prüf-Zweig von `IsGoalMetInAsync`; das Zählen liegt in `TowerGameService.PassedLevelsAsync`. *Kosten:* ein Merge-Berührpunkt
   mit Spur A, auf eine Zeile verkleinert. Obergrenze 5: ab da wäre es eine Dauerspielpflicht (Minutenlimit 20, Münzdeckel 3 Level/Tag).
5. **„Bestandenes Level“ = gewonnen UND Trefferquote ≥ Schwelle** (`GoalThreshold ?? 80`), gerechnet aus zwei neuen Zählern am Run
   (`Assignments`, `Hits`, im `assign` hochgezählt) – nie aus `ItemReviewEvent`-Zeitfenstern (zerbrechlich) und nie aus der Meldung des Clients.
   Ein Run ohne Zuweisung (Altzeilen, `Assignments = 0`) zählt nie. *Kosten:* zwei Spalten, Altläufe vor der Migration helfen keiner Pflicht.
6. **Nie bei `RequireTypedTest`** und **nie auf einer Vorstufe des Bauwegs**: das Spiel spielt immer die Zielübung; solange die Position eine
   Vorstufe spielt (`PlayedBuildLevel < Ziel`), hebt ein Level keine Pflicht. Der Zeitraum ist der der Pflicht (`Run.Day` in `[from,to]`,
   beendet). *Kosten:* wer an einer Vorstufe hängt, spielt weiter nur Trophäen/Münzen.
7. **Anti-Cheat unverändert:** Der Lernstand bleibt wie in B-851 gedämpft (Quelle `Game`, eine Box-Hebung je Wort und Tag); ein Level kann also
   die Pflicht, aber den Lernstand nicht schneller heben als Üben. Das Minutenlimit je Kind gibt es seit B-851 im Vater-Web; neu ist nur
   „Level je Test“ am Positionseditor.
8. **Nicht hier:** Anzeige „Level für die Pflicht: 1 von 2“ im Spiel/Kinder-Web → neue `idee` (Spur E, Id siehe Verlauf).

## Verlauf

- 2026-11-22 · `idee` angelegt beim Teilen von B-822 (Entscheidung 8).
- **2026-12-14** (Nachtlauf A, Triage) — nicht angefasst: „Level je Test“ wäre ein neues Feld an `PlanPosition` samt Migration und Änderung an `IsGoalMetAsync` (Planer-Kern, Spur B läuft parallel). Bau erst nach dem Merge der Spuren; vor dem Bau ist zu prüfen, ob die Spiel-Aufgaben (Trophäen/Truhe, Etappe 3) den Zweck schon tragen.
- **2026-12-14** (Nachtlauf 3/a) — Freigabe des Nutzers (Autonomer Modus) 2026-12-14, Entscheidung nach Empfehlung des Agenten. Entscheidungen 1–3: nicht gebaut, Begründung am Code; bleibt `idee`.
- **2026-12-15** (Nachtlauf r4 / Spur E) — Freigabe des Nutzers (Autonomer Modus) 2026-12-14, Entscheidung nach Empfehlung des Agenten. Entscheidungen 4–8; `idee` → `in-arbeit` (ausformuliert, gegrillt und geschätzt in einem Zug, weil der Auftrag der Runde die offenen Punkte schon beantwortet).
- **2026-12-17** (Nachtlauf a) — Freigabe des Nutzers (Autonomer Modus) 2026-12-17, Entscheidung nach Empfehlung des Agenten. Nachgeprüft am Code: `PlanPosition.TowerLevelsPerTest` steht (Migration `20261215070951_TowerLevelsPerTest`, `PlanPositionsController`, `TowerLevelCredit`, `PositionProgressService`), `TowerLevelDutyTests` grün. Der Vermerk „gebaut“ fehlte bisher im Verlauf. Bleibt `in-arbeit` bis zur Handy-Abnahme (B-851).
