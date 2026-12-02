---
tags: [typ/story, status/idee, bereich/klassenarbeit, bereich/gamification]
aliases: [Notenstufe Lost Update]
status: idee
prio: P3
art: Defekt
groesse: ""
wo: backend
migration: offen
vertragsbruch: nein
quelle: B-745
grund: ""
ersetzt_durch: []
wartet_auf: ""
---

# B-1401 · Tageslauf und Klausurnote können sich bei der Notenstufe überschreiben

Gefunden vom `pugling-reviewer` beim Bau von [B-745](B-745-klausurnote-wirkt-auf-die-notenstufe.md) (🟢, Nachtlauf Spur a,
[Protokoll](../pm-sitzung-2026-12-03-a.md)); zurückgestellt, weil das Fenster Millisekunden beträgt und die Behebung eine
Nebenläufigkeitsprüfung an der Zeile braucht.

## Befund

`ChildSubjectLevel` trägt kein Concurrency-Token. Liest der erste Zugriff des Tages (Kind-Login → `EvaluateAndMeasureAsync`)
die Zeile, **bevor** die Transaktion des Vaters (`PATCH class-tests/{id}` mit Note → `ApplyExamAsync`) committet, und speichert
er danach, überschreibt `Apply` `Level`, `BestLevel` und `EvaluatedOn`. Weil EF nur geänderte Spalten schreibt, bleibt
`ExamAnchored = true` stehen: die Stufe kommt dann aus dem Lernstand, ist aber verankert – jeder Anstieg wartet sieben Tage.

## Mögliche Wege

- Concurrency-Token an `ChildSubjectLevel` (Migration) und im Tageslauf bei Konflikt neu lesen statt 500.
- Oder die Zeile im Tageslauf erst nach dem Schreib-Lock lesen (SQLite: `BEGIN IMMEDIATE`).

## Verlauf

- **2026-12-01** — angelegt als `idee` aus dem Review von B-745 (Nachtlauf Spur a), ohne Zählung.
