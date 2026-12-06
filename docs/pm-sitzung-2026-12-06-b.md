---
tags: [typ/protokoll, bereich/pm]
---

# PM-Sitzung: Nachtlauf b – KI-Creator erzeugt Vorstufen (B-703)

**Datum:** 2026-12-06  ·  **Moderation:** PM (unbeaufsichtigter Nachtlauf nach [nachtlauf.md](nachtlauf.md), Spur b)
**Teilnehmer:** Creator · Vater (Supervisor) · Sohn (Student) · Entwickler
**Ziel:** [B-703](backlog/B-703-ki-creator-erzeugt-vorstufen.md) bauen – das Verb `build` im KI-Creator.
**Arbeitsort:** Worktree `.claude/worktrees/nachtlauf-2026-12-06-b-7b25e4`, Branch `claude/nachtlauf-2026-12-06-b-7b25e4`
von `main` (`d1a29a15`). Parallel: Spur a (B-1551 Rechenweg), Spur c (B-1205 Bonusaufgabe im Planer).

## Runde 1 — Ist-Stand vor dem Bau

- B-700 steht: `BuildLevel` (1–2) und `BuildTargetExerciseId` am Katalog, geprüft in
  `ExerciseControllerBase.BuildPathProblemAsync` (gleiche Unit, keine Kette).
- Der Server nimmt **mehrere Vorstufen auf derselben Stufe** an; gespielt wird die mit der kleinsten Id
  (`PlanPositionsController.PlayedAt`, `MinBy(e => e.Id)`). Ein zweiter `build`-Lauf zur selben Ziel-Übung hat also
  sichtbare Folgen – je nach Regel entsteht eine Dublette, die nie gespielt wird.
- Das Verb `build` gibt es nicht; `PlanAssigner` ist das Vorbild für den Modus ohne Sprachmodell.

## Halt: zwei offene Produktfragen

Die `## Entscheidungen` der Story tragen zwei Regeln nicht, an denen schon die Läufe 2026-11-22-c und 2026-11-28-r
angehalten haben. Die Orchestrierung hat bestätigt: beides entscheidet der Vater, nicht der Lauf. B-703 bleibt
`geschaetzt`, `wartet_auf: Vater`. **Nichts gebaut, kein Code geändert.**

1. **Typ-Rangfolge für `build --existing`:** Nach welcher Reihenfolge werden vorhandene Übungen derselben Unit als
   Stufe 1 und 2 gewählt? *Empfehlung:* die aus der Schätzung – Auswahl vor Cloze vor Freitext, Stufe 1 die leichteste
   Spielform; die Ziel-Übung selbst und Übungen, die schon Vorstufe oder Ziel sind, nie. *Kosten:* die Regel kennt
   falsche Treffer (der Katalog hat keine Schwierigkeit); der Vater sieht sie erst im Editor (B-704).
2. **Zweiter `build`-Lauf zur selben Ziel-Übung:** abbrechen oder ergänzen? *Empfehlung:* ergänzen wie `assign` –
   freie Stufen füllen, auf eine belegte Stufe nie eine zweite Vorstufe legen; ist nichts frei, Exit 3 („nichts Neues“).
   *Kosten:* ein zweiter Lauf kann eine Stufe neben eine ältere, vom Vater nicht gewollte Vorstufe setzen; die
   Alternative „abbrechen“ zwingt ihn, erst von Hand zu lösen.

## Abschlussbericht

- **Abgenommen:** keine. **Angehalten:** B-703 (`wartet_auf: Vater`, Fragen 1 und 2 oben).
- **Branch:** `claude/nachtlauf-2026-12-06-b-7b25e4`; letzter Commit: der Protokoll-Commit dieses Laufs.
- **Tests:** keine gelaufen – kein `.cs` geändert, nur Markdown.
- **Migrationen:** keine.
- **Fragen an den Vater:** die zwei oben.
- **Kein Sprint, kein Rollengang, keine Mutanten-Probe, keine Retro** – es gab kein Increment.
