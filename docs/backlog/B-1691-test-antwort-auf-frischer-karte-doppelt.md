---
tags: [typ/story, status/idee, bereich/training, rolle/student]
aliases: [Doppelte Test-Antwort auf frischer Karte]
status: idee
prio: P3
art: Defekt
groesse: S
wo: backend
migration: nein
vertragsbruch: nein
quelle: docs/pm-sitzung-2026-12-10-merge.md
grund: ""
ersetzt_durch: []
entgangen_bei: []
wartet_auf: ""
---

# B-1691 · Zwei gleichzeitige erste Antworten im Abschlusstest enden vermutlich in einem 500

Hinweis aus dem Review des Merges vom 2026-12-10 (`pugling-reviewer`, 🟢), am Code gelesen, nicht nachgestellt.
[B-1601](B-1601-review-doppelt-auf-frischer-karte.md) hat den Wettlauf zweier erster Antworten auf eine frische Karte
für Üben und Lernkarte behoben. Der Abschlusstest (`PositionTestsController.Answer`, Wege `IntroduceAnsweredAsync` und
`ImprintAnsweredAsync`) legt die Fortschrittszeile über `ProgressForAsync` an und speichert mit einem einzigen
`SaveChangesAsync` – zwei gleichzeitige Antworten treffen dort denselben eindeutigen Index.

Vor dem Bau nachstellen (Muster: `AntwortWettlaufTests`); Reparatur vermutlich wie bei B-1601 (`TrySaveAnswerAsync`).

## Verlauf

- **2026-12-11** — angelegt bei der Orchestrierung der Nachtläufe vom 2026-12-10 ([Protokoll](../pm-sitzung-2026-12-10-merge.md)).
