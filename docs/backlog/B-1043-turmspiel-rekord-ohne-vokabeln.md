---
tags: [typ/story, status/idee, bereich/turmspiel, rolle/student]
aliases: [Turmspiel-Rekord ohne Lernen]
status: idee
prio: P2
art: Defekt
groesse: ""
wo: "game"
migration: ""
vertragsbruch: ""
quelle: "Emulator-Runde als Friedrich, 2026-11-28 (Gerätelog: ende CastleFallen 0/0 richtig, Welle 4, Punkte 1125)"
unverifiziert: true
grund: ""
ersetzt_durch: []
entgangen_bei: []
nachgeschaut: ""
---

# B-1043 · Turmspiel: ein verlorener Lauf ohne eine einzige Vokabel wird als „Neuer Rekord!“ gefeiert

Ein Lauf, in dem die Burg fällt und **keine** Vokabel zugeordnet wurde, endet mit dem Banner „Neuer Rekord!“ und
derselben Zeile zweimal auf dem Ergebnisbildschirm. Die 1.125 Punkte kamen nur aus Abschüssen (525) und Wellen
(600). Münzen und Trophäen zahlt der Server dafür richtigerweise nicht – aber das Spiel selbst lobt genau das
Verhalten, das der Vater nicht will: schießen statt lernen.

**Am Code:** `Level._end` (`game/level/level.gd`) meldet jeden Lauf mit mehr als 0 Punkten an `Records.submit`;
`RunScore` zählt Abschüsse und Wellen unabhängig von richtigen Wörtern.

**Zu entscheiden:** Zählt ein Lauf erst ab einer Mindestzahl richtiger Vokabeln als Rekord? Oder wiegen Wörter in
den Punkten so viel mehr, dass ein Lauf ohne Lernen keinen Rekord halten kann? Und soll „Neuer Rekord!“ nach einer
gefallenen Burg überhaupt gefeiert werden?

## Verlauf

- **2026-11-28** — Idee aufgenommen aus der Emulator-Runde.
