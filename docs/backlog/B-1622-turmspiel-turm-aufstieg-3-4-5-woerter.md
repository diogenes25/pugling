---
tags: [typ/story, status/in-arbeit, bereich/turmspiel, rolle/student]
aliases: [Turm-Aufstieg wachsend]
status: in-arbeit
prio: P2
art: Wunsch
groesse: S
wo: beides
migration: nein
vertragsbruch: nein
quelle: Chat mit dem Vater, 2026-12-10 (Turmspiel-Wünsche)
grund: ""
ersetzt_durch: []
wartet_auf: "Handy-Runde"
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
4. (2026-12-10, nach dem Halt in Sprint 203) Die **Punkte-Schwelle wächst mit**: 5 × Wörter des Aufstiegs, also
   15 / 20 / 25 … – genau so viel, wie die nötigen Wörter aus dem Gedächtnis bringen.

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
- **2026-12-10** — Vater entscheidet: Punkte-Schwelle = 5 × Wörter (Entscheidung 4). `geschaetzt` → `in-arbeit`.
- **2026-12-10** — gebaut (Sprint 203, nach der Entscheidung des Vaters). Server: `UpgradeWordsNeeded(level) = level + 2`,
  `UpgradePointsNeeded(level) = Wörter × 5`; eine Runde wird nach der Stufe bewertet, auf der sie begann
  (`LevelAsync` zählt nur bestandene Runden mit kleinerer Id), sodass das Ergebnis nach dem Aufstieg seine 15 behält.
  Spiel: `fake_api.gd` rechnet gleich (`words_needed`/`points_needed`), Vorgabe `TowerLevel.words_needed` 3.
  AK 1/2 → `Turm_AufStufeEins_BrauchtDreiWoerter_Und15Punkte`, `Turm_AufStufeZwei_BrauchtVierWoerter_Und20Punkte`
  (Ablehnung nennt „2 of 3“ bzw. „3 of 4“; 15 Punkte bestehen auf Stufe 1, fallen auf Stufe 2). Rote Proben:
  Wörter fest 4 → 3 Fälle rot, Punkte fest 20 → 2 rot, Stufe ohne Rundengrenze → Stufe-1-Fall rot (Ergebnis zeigte 20).
  Angepasst: `NachFehlschlag_WartetDerTurm…` (WordsNeeded 3), `VierzehnPunkte_ReichenNicht…` (vorher 19 von 20).
  AK 3 → `test_the_game_double_asks_level_plus_two_words_and_five_points_for_each` (3 Proben rot an der Zusicherung,
  in `rote_probe.sh`); `smoke_writing` neu „stufe 1 spielt um 15“ („Punkte 0 / 15“), Türme 0/1 dort auf Stufe 2
  gesetzt, damit Fehlschlag (17 < 20) und „Ziel erreicht, ein Wort noch“ ihren Sinn behalten; „zu wenig Wörter“ jetzt 2.
  AK 4 → `test_every_rank_stays_reachable_when_each_rise_costs_a_word_more` (Probe 1 Wort je Aufstieg → rot):
  bis Stufe 3/5/8 hat ein Turm 7/18/39 Wörter, die Ränge verlangen 2/5/10 – erreichbar; **Befund:** die Wort-Schwellen
  der Ränge binden mit der neuen Regel nie mehr, der Rang folgt allein der Stufe.
  Verifikation: volle Suite **3475/0** (`dotnet test Pugling.sln -c Release`), `dotnet build Pugling.sln` grün,
  `dotnet format --verify-no-changes` für die geänderten Dateien ohne neue Meldung (zwei Zeilenende-Meldungen in
  `TowerUpgradeTests.cs:112-113` stehen genauso auf HEAD – Worktree-LF), Regeltests **150/0**, `smoke_writing` 0,
  `smoke_level` 0 (Waffen-Zeitchecks wackelten nur unter Emulator-/Review-Last, allein 3/3 grün), `smoke_screens` 0.
  Kein DocsCapture-Beispiel trägt Turmzahlen. Reviewer: `pugling-reviewer` – nichts Blockierendes; behoben: Swagger-Text der Start-Action („below four words“) und
  Vertragsnotiz, dass `PointsNeeded` die Schwelle der Startstufe ist (`docs/openapi/v1.json` neu erzeugt, nur diese zwei
  Texte). Offen gelassen (älter als B-1622): ein Rennen beim Start, wenn eine ältere Runde desselben Turms im selben
  Moment besteht; die Rundengrenze in `AnswerUpgradeAsync` hält kein Test (dort ohne Wirkung außerhalb dieses Rennens).
  **Rollengang:** Student-Sitz über HTTP gegen die Wegwerf-API (:5281, Kopie `pugling.db.bak-auto-20261210-121849`,
  Child 4): Lauf 51, drei richtige Wörter an Platz 0 → nach 2 `409 tower_upgrade_not_ready` „2 of 3“, nach 3 bereit;
  Runde um 15, drei Antworten frei 15/15 → bestanden, Turm Stufe 2, braucht 4. Im Emulator `pl-test` (APK aus diesem
  Stand): Lauf 50 gegen dieselbe API, ein Wort richtig an „Erstens …“, Server zählt für diesen Lauf 1/3. **Nicht im
  Spiel gegangen:** drei Wörter an denselben Turm und die Schreibmaske „Punkte 0 / 15“ am Gerät – die Turmfrage wechselt
  nach jedem Wort, per `adb input` nicht in einem Lauf zu schaffen (Maske im Smoke gedeckt).
  Bleibt `in-arbeit`, `wartet_auf: Handy-Runde`: ein Aufstieg nach drei Wörtern im Spiel, Maske „Punkte 0 / 15“.
