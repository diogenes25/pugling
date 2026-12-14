---
tags: [typ/story, status/idee, bereich/training, rolle/supervisor]
aliases: [schon durchgenommen, Lehrwerk-Bezug im Lernstand]
status: idee
prio: P3
art: Wunsch
groesse: ""
wo: ""
migration: ""
vertragsbruch: ""
quelle: B-588 (Verfeinerung im Backlog-Lauf 2026-11-16)
unverifiziert: true
grund: ""
ersetzt_durch: []
---

# B-590 · Lehrwerk-Bezug und „schon durchgenommen" in Vater-Plan und Lernstand

[B-588](B-588-uebung-zeigt-ihren-lehrwerk-bezug.md) zeigt dem Sohn „Reihe · Unit · S. x" am Positions-Blatt.
Bewusst zurückgestellt wurden dort: das Merkmal „schon durchgenommen" (abgeleitet aus `CurrentUnitId` des
Kindes) und dieselbe Angabe im Vater-Plan und im Lernstand, damit der Vater sieht, welche Positionen zum
aktuellen Stoff der Schule gehören.

## Verlauf

- **2026-11-16** — angelegt als Folge aus der Verfeinerung von B-588 (dort Stakeholder-Entscheidungen 7–8).
- **2026-12-14** — Nachtlauf 2/D (Sonnet): nachgeprüft, nicht gebaut. Der Lehrwerk-Bezug im Vater-Plan ist Frontend der Vater-Ebene (nicht Creator); „schon durchgenommen“ braucht eine Produktentscheidung zum Stand des Kindes (`CurrentUnitId`).
