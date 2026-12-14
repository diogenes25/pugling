---
tags: [typ/story, status/idee, bereich/planer, rolle/student]
aliases: [Vorab-Übung als Planer-Aufgabe]
status: idee
prio: P2
art: Wunsch
groesse: S
wo: backend
migration: ja
vertragsbruch: nein
quelle: docs/backlog/B-1448-hausaufgaben-check-vor-schulbeginn.md (Teilung Nachtlauf C 2026-12-14)
grund: ""
ersetzt_durch: []
wartet_auf: "Spur Planer: DailyPlanner/DailyPlanRules"
---

# B-2301 · Vorab-Übung als Aufgabe des Tagesplaners

Rest von [B-1448](B-1448-hausaufgaben-check-vor-schulbeginn.md) (Entscheidungen 2–4): Beim Öffnen der App am Vortag wird
die Vorab-Übung aus [B-2300](B-2300-vorab-uebung-in-der-tagesvorschau.md) als Aufgabe **des Tages von morgen** vorgemerkt, ohne
eigenen Malus. Problem: der Plan von morgen entsteht erst um 6 Uhr (`DailyPlanner.ComposeTodayAsync`) und ist danach eingefroren –
es braucht eine Vormerkung (neue Tabelle, Migration), die der Planer beim Zusammenstellen liest.

Gehört in den Planer-Kern (Nachtlauf-Spur Planer), darum hier nur als `idee` abgelegt, nicht gebaut.

## Verlauf

- **2026-12-14** — angelegt (Nachtlauf C, Teilung von B-1448).
