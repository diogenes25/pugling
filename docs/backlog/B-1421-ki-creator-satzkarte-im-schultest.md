---
tags: [typ/story, status/gegrillt, bereich/ki-agent, rolle/creator, lerntechnik/birkenbihl]
aliases: [Satzkarte im KI-Creator]
status: gegrillt
prio: P2
art: Wunsch
groesse: ""
wo: backend
migration: nein
vertragsbruch: nein
quelle: "B-650 AK 6, abgeteilt im Nachtlauf c 2026-12-02"
grund: ""
ersetzt_durch: []
wartet_auf: "Merge von Spur d (AgentCommands.cs); Bau durch die Orchestrierungs-Sitzung"
---

# B-1421 · KI-Creator: jeder Schultest-Satz bekommt die Wort-für-Wort-Zeile

Abgeteilt aus [B-650](B-650-vokabel-im-satz-birkenbihl-karte.md) (dort AK 6), weil der Bau `Pugling.Agent.Creator`
(`AgentCommands.cs`, `Drafting/ClozeStrategy.cs`) braucht. Diese Dateien gehören im Nachtlauf vom 2026-12-03 zu Spur d.

## User Story

Als **Vater** möchte ich, dass der KI-Creator zu den schwachen Wörtern meines Kindes Lückensätze mit Wort-für-Wort-Zeile
entwirft, und zwar nicht für Wörter, die schon eine Satzkarte haben. **Damit** muss ich die Sätze nur noch durchsehen.

## Entscheidungen

*Stellvertretend auf Anweisung des Nutzers (Orchestrierung, 2026-12-02): „Beantworte die offenen Fragen der 4 Läufe nach
deinen eigenen Empfehlungen“.*

1. **Kein eigener Schalter:** Jeder `--schultest`-Satz bekommt eine Wort-für-Wort-Zeile (`Gap.Decoding`, ermittelt über die
   Dekodierung des Vokabelspeichers).
2. **„Hat schon eine Satzkarte“ zählt im Katalog:** jede Lücke mit Zeile zu diesem Wort, nicht nur eine in den Plänen des
   Kindes. So entstehen keine Dubletten, und vorhandene Karten werden wiederverwendet.
3. Die Auswahl schwacher Wörter bleibt die aus B-650 Entscheidung 3 (`child.WeakWords`, `BriefingBuilder.cs`).

## Akzeptanzkriterien

1. (= B-650 AK 6) Der KI-Creator wählt für den Satzkarten-Entwurf ein Wort mit `LastMissed` bzw. niedriger Beherrschung und
   kein sicheres, und er schlägt kein Wort vor, das im Katalog schon eine Lücke mit Zeile hat. Rot: Die Auswahl liefert alle
   oder keine Wörter (`CreatorAgentTests`).
2. Ein `--schultest`-Entwurf trägt je Lücke eine Zeile, in der das Wort der Lücke steht. Rot: Die Zeile fehlt oder ihr fehlt das Paar.

## Verlauf

- **2026-12-02** — abgeteilt aus B-650 (Nachtlauf c, Sprint 1b). Die Entscheidungen hat die Orchestrierung stellvertretend
  auf Anweisung des Nutzers getroffen; gebaut wird nach dem Merge von Spur d durch die Orchestrierungs-Sitzung.
