---
tags: [typ/story, status/idee, bereich/frontend, rolle/student]
aliases: [Arcade-Datum ohne Jahr]
status: idee
prio: P3
art: Wunsch
groesse: S
wo: frontend
migration: nein
vertragsbruch: nein
quelle: docs/backlog/B-1415-warteschlange-kleinigkeiten.md
grund: ""
ersetzt_durch: []
entgangen_bei: []
wartet_auf: ""
---

# B-1417 · Ein kurzes Datum ohne Jahr in der Arcade

Ausgelagert aus B-1415, Punkt 3 (🟢-Hinweis des `frontend-reviewer` zu B-220).

## Ist-Stand am Code

`frontend/src/lib/datum.ts` `arcadeDatum` formatiert ein Datum mit Jahr („bis 20.11.2026“). In der Warteschlange
(`sohn/Warteschlange.tsx`) und an anderen Arcade-Stellen (`KlassenarbeitKarte`, `MyObjectives`, `Lektion`) steht es in
schmalen Zeilen; ein Kind braucht das Jahr bei Fristen der laufenden Woche nicht.

## Offene Punkte

1. Soll `arcadeDatum` eine Kurzform ohne Jahr anbieten (etwa für Tage im laufenden Jahr), und wo gilt sie? Das berührt den
   Wächter `src/lib/datum.test.ts` (B-447) und jede Arcade-Stelle – eine Produktfrage (Lesbarkeit für das Kind), keine
   Reparatur.

## Verlauf

- **2026-12-02** — angelegt (aus B-1415, Nachtlauf Spur b).
