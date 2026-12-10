---
tags: [typ/story, status/geschaetzt, bereich/turmspiel, rolle/student]
aliases: [Turm-Aufstieg wachsend]
status: geschaetzt
prio: P2
art: Wunsch
groesse: S
wo: beides
migration: nein
vertragsbruch: nein
quelle: Chat mit dem Vater, 2026-12-10 (Turmspiel-Wünsche)
grund: ""
ersetzt_durch: []
wartet_auf: "Vater"
---

# B-1622 · Turmspiel: Türme steigen nach 3, dann 4, dann 5 … Wörtern auf

## User Story

Als Kind möchte ich den ersten Turm-Aufstieg schon nach 3 richtigen Wörtern schaffen, damit der Anfang leichter ist –
und jeder weitere Aufstieg soll ein Wort mehr kosten, damit es mit der Zeit anspruchsvoller wird.

## Ist-Stand am Code

- Server: fest `UpgradeWordsNeeded = 4` (`backend/Pugling.Api/Services/Student/TowerGameService.Upgrade.cs:15`),
  geprüft beim Start der Schreibrunde (`:61-63`) und gemeldet je Turm (`:246`, `TowerSlotState(slot, level, words,
  UpgradeWordsNeeded, …)`). Die Stufe des Turms ist an dieser Stelle bekannt.
- Die Schreibrunde fragt **alle** Wörter ab, die der Turm seit dem letzten Aufstieg hält (`:52-76`).
- Spiel: nimmt `wordsNeeded` vom Server (`game/core/tower_level.gd:41-46`), Vorgabe 4 (`tower_level.gd:26`);
  die Spiel-Attrappe meldet fest 4 (`game/autoload/fake_api.gd:313`).
- Bestehende Server-Tests: `backend/Pugling.Api.Tests/TowerUpgradeTests.cs`.

## Entscheidungen des Vaters (2026-12-10)

1. Wörter je Aufstieg = **Stufe + 2**: von Stufe 1 auf 2 braucht es 3, von 2 auf 3 braucht es 4, dann 5 …
   *Kosten:* Server-Regel statt Konstante; die Schreibrunde wird anfangs kürzer (3 Wörter), später länger. Keine
   Migration – die Zahl wird aus der Stufe gerechnet, nicht gespeichert.
2. Keine Obergrenze – zurückgestellt, bis eine Handy-Runde zeigt, dass späte Aufstiege zu lang werden.
3. Ein Lauf, der beim Ausrollen schon läuft, rechnet ab dem nächsten Abruf nach der neuen Regel. *Kosten:* keine;
   ein Turm mit 3 Wörtern auf Stufe 1 wird sofort „bereit“.

## Akzeptanzkriterien

1. Server: `wordsNeeded` und `upgradeReady` je Turm folgen „Stufe + 2“; der Start einer Schreibrunde unter der Schwelle
   scheitert mit `tower_upgrade_not_ready` und nennt die neue Zahl.
2. Integrationstest in `TowerUpgradeTests.cs`: Turm auf Stufe 1 ist mit 3 Wörtern bereit, auf Stufe 2 erst mit 4 (rot,
   wenn die Konstante zurückkehrt – in beide Richtungen: 3 wäre bei der alten Regel nicht bereit).
3. Spiel und `fake_api.gd` zeigen „Wörter n/m“ mit der wachsenden Zahl.
4. Die Turm-Ränge (`TowerRank.min_words`) bleiben erreichbar; falls nicht, Befund im Verlauf, nicht still anpassen.

## Schätzung

- **Größe S**, beides: Server (eine Regel, Konstante wird Funktion der Stufe), Spiel nur `fake_api.gd` und Vorgabe.
  Keine Migration, kein Vertragsbruch (Feldnamen bleiben).
- **Risiken:** (a) die Stufe in `:246` muss die *aktuelle* Stufe sein, nicht die nach dem Aufstieg – Off-by-one prüfen;
  (b) `DocsCaptureTests` könnten `wordsNeeded: 4` festhalten – Capture neu schreiben lassen und Diff ansehen;
  (c) `ProblemTextGuardTests` prüft den Meldungstext.
- **Angriffsplan:** Backend zuerst: Test rot schreiben → Regel → `dotnet build Pugling.sln` → volle Suite → `pugling-reviewer`.
  Dann `fake_api.gd`, Regeltests, `smoke_writing`.
- **Testweg:** `TowerUpgradeTests`, volle Suite (bash, im Hintergrund), Godot-Regeltests + `smoke_writing`,
  `/smoke-test` bzw. `curl` gegen eine Wegwerf-API; Rollengang = Handy-/Emulator-Runde mit einem Aufstieg nach 3 Wörtern.

## Verlauf

- **2026-12-10** — angelegt; Regel vom Vater im Chat, damit direkt `gegrillt`.
- **2026-12-10** — `gegrillt` → `geschaetzt` (Entscheidung 3 als Vorschlag übernommen); Sprint 203.
- **2026-12-10** — Sprint 203: **angehalten vor dem Bau**, nichts gebaut. Mit „Stufe + 2“ braucht ein Turm auf Stufe 1
  drei Wörter, eine Runde gilt aber erst ab `UpgradePointsNeeded = 20` Punkten
  (`backend/Pugling.Api/Services/Student/TowerGameService.Upgrade.cs:17`), und ein Wort aus dem Gedächtnis bringt 5 –
  drei Wörter bringen höchstens 15. Der erste Aufstieg wäre damit unmöglich. Die Story sagt nichts zu den Punkten,
  also keine Wahl ohne den Vater. **Frage an den Vater:** Soll die Punkte-Schwelle mit der Wortzahl mitwachsen
  (z. B. 5 × Wörter, also 15/20/25), fest bei 20 bleiben (dann zählt erst das vierte Wort) oder anders?
  Keine Suite, kein Reviewer, kein Format-Lauf, weil kein Code entstand.
