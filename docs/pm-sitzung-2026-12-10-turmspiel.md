# PM-Sitzung 2026-12-10: Turmspiel – Zielen, Lagern, Tragen (Sprint 203)

## Anlass

Der Vater hat am 2026-12-10 im Chat fünf Wünsche zum Turmspiel genannt: Ritter steigt durch Abschüsse auf und trägt
mehrere Wörter, Türme steigen nach 3/4/5 … Wörtern auf, der Zielstick nimmt den Daumen manchmal nicht an, abgelegte
Wörter sollen kürzer liegen, und in der Mitte soll ein Lagerhaus stehen, in dem Wörter nie verschwinden. Daraus
entstanden B-1620 bis B-1624; seine Antworten und die übernommenen Vorschläge stehen als Entscheidungen in den Stories.

## Refinement (nicht Teil der Sprintgröße)

| Story | Stufe | Größe | Wo | Migration |
|---|---|---|---|---|
| [B-1620](backlog/B-1620-turmspiel-zielstick-nimmt-daumen-nicht-an.md) Zielstick nimmt Daumen nicht an | `geschaetzt` | S | Spiel | nein |
| [B-1621](backlog/B-1621-turmspiel-lagerhaus-in-der-mitte.md) Lagerhaus in der Mitte, Lebensdauer | `geschaetzt` | M | Spiel | nein |
| [B-1622](backlog/B-1622-turmspiel-turm-aufstieg-3-4-5-woerter.md) Turm-Aufstieg 3/4/5 | `geschaetzt` | S | beides | nein |
| [B-1623](backlog/B-1623-turmspiel-ritter-stufe-traegt-mehrere-woerter.md) Ritter-Stufe, mehrere Wörter | `geschaetzt` | L | Spiel | nein |
| [B-1624](backlog/B-1624-turmspiel-lagerhaus-ausbauen.md) Lagerhaus ausbauen | `idee` | – | – | offen |

B-1624 bleibt draußen: der Auslöser des Ausbaus ist nicht entschieden (`wartet_auf`: Vater).

## Sprint 203 — Ziel & Umfang

**Sprint-Ziel:** Der Sohn zielt am Handy jedes Mal von dort, wo sein Daumen landet, lagert bis zu vier Wörter
dauerhaft in der Kartenmitte, bringt den ersten Turm schon mit drei Wörtern hoch und trägt ab der zweiten Ritter-Stufe
zwei Wörter, die er am Turm auswählt.

**Umfang:** B-1620, B-1622, B-1621, B-1623 (in dieser Reihenfolge).

**Entwickler-Brief:**

- **Ziel:** siehe Sprint-Ziel; widerlegbar in einer Handy- oder Emulator-Runde.
- **Quelle der Wahrheit:** Der Server entscheidet nur über Wörter und Turm-Aufstiege (B-1622: `wordsNeeded` = Stufe + 2
  in `TowerGameService.Upgrade.cs`). Lebensdauer, Lager, Zielstick und Ritter-Tragkraft sind reine Spielregeln in
  `game/` (`Balance`, reine Klassen in `core/`), der Server kennt sie nicht.
- **Reihenfolge:** B-1620 zuerst (P1, klein, berührt die Knopf-Zonen, die B-1623 mit der Auswahl erneut berührt).
  B-1622 als einziges Backend-Stück früh, damit Suite und Reviewer parallel zum Spielbau laufen. B-1621 vor B-1623,
  weil das Ablegen/Einlagern mit mehreren Wörtern auf dem neuen Lager aufsetzt.
- **Guards:** Godot-Regeltests nur gegen reine Klassen (keine Level-Szenen laden), GDScript-Warnungen sind Fehler,
  rote Probe muss kompilieren. Server: `ConventionGuardTests`, `ProblemTextGuardTests`, `DocsCaptureTests` (Capture-Diff
  ansehen).
- **Migration:** keine in diesem Sprint.
- **Testweg:** je Story im Abschnitt „Schätzung“; vor jeder Handy-Runde `game/tests/smoke_export.sh`.
- **Rollengang:** Handy-Runde mit dem Vater oder Emulator `pl-test` gegen eine Wegwerf-API. Ohne Rollengang bleibt
  eine Story `in-arbeit` mit `wartet_auf: Handy-Runde`.

## Iteration 203 — umgesetzt

_(füllt die Sprint-Sitzung)_

## Runde 203 — Abnahme

_(füllt die Sprint-Sitzung)_

## Retrospektive

_(füllt die Sprint-Sitzung)_
