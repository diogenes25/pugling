---
tags: [typ/story, status/gegrillt, bereich/turmspiel, rolle/student]
aliases: [Turm-Aufstieg wachsend]
status: gegrillt
prio: P2
art: Wunsch
groesse: ""
wo: beides
migration: nein
vertragsbruch: nein
quelle: Chat mit dem Vater, 2026-12-10 (Turmspiel-Wünsche)
grund: ""
ersetzt_durch: []
wartet_auf: ""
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

## Entscheidungen des Vaters (2026-12-10)

1. Wörter je Aufstieg = **Stufe + 2**: von Stufe 1 auf 2 braucht es 3, von 2 auf 3 braucht es 4, dann 5 …
   *Kosten:* Server-Regel statt Konstante; die Schreibrunde wird anfangs kürzer (3 Wörter), später länger. Keine
   Migration – die Zahl wird aus der Stufe gerechnet, nicht gespeichert.
2. Keine Obergrenze genannt – zurückgestellt, bis eine Handy-Runde zeigt, dass späte Aufstiege zu lang werden.

## Akzeptanzkriterien

1. Server: `wordsNeeded` und `upgradeReady` je Turm folgen „Stufe + 2“; der Start einer Schreibrunde unter der Schwelle
   scheitert mit `tower_upgrade_not_ready` und nennt die neue Zahl.
2. Integrationstest: Turm auf Stufe 1 ist mit 3 Wörtern bereit, auf Stufe 2 erst mit 4.
3. Spiel und `fake_api.gd` zeigen „Wörter n/m“ mit der wachsenden Zahl.
4. Prüfen, ob die Turm-Ränge (`TowerRank.min_words`) mit den neuen Schwellen noch erreichbar sind.

## Verlauf

- **2026-12-10** — angelegt; Regel vom Vater im Chat, damit direkt `gegrillt`.
