---
tags: [typ/story, status/abgenommen, bereich/tagesplaner, bereich/klassenarbeit]
aliases: []
status: abgenommen
prio: P3
art: Frage
groesse: ""
wo: backend
migration: ""
vertragsbruch: ""
quelle: docs/pm-sitzung-2026-12-11-a.md
grund: ""
ersetzt_durch: []
wartet_auf: ""
---

# B-1700 · Der Tagesplaner liest das Klausur-Bündel ohne Fach

`DailyPlanner` (`Services/Supervisor/DailyPlanner.cs:259` und `:268`, Stand `1c6f01fe`) fragt `Exam.Names(played.Id)` –
ob die gespielte Übung im Bündel einer kommenden Arbeit steht –, ohne das Fach der Arbeit mit dem Fach des Plans zu
vergleichen. Liegt dieselbe Übung im Bündel einer Arbeit in Fach X und als Pflicht im Plan von Fach Y, bekommt die
Position im Plan Y das Datum der Arbeit als Takt und `PrepBundle = true`. Die anderen Leser des Bündels prüfen das Fach
(`AlignSpansAsync`, `HandOverAsync`, `PreparationFirstAsync`, `NewContentFirstAsync`).

Offen ist, ob das ein Fehler ist: eine Übung, die eine Arbeit abfragt, bereitet sie vielleicht auch aus einem anderen Plan
vor. In der Praxis selten (gleiche Übung in zwei Fächern). Pflichtgebunden ist der Fall schon (`:233`), geschlossene
Positionen kommen nicht hinein.

## Verlauf

- **2026-12-11** — angelegt (Nachtlauf a, `pugling-reviewer` 🟢 zu Sprint 1, außerhalb des Diffs, ohne Zählung). Fundstelle
  am Code gelesen (`DailyPlanner.cs:259`, `:268`, `Exam.Names` `:318`); die Frage, ob das Fach dort zählen soll, ist
  eine Produktentscheidung.
- **2026-12-14** — Nachtlauf b: entschieden (Fach muss passen, wie bei den anderen Lesern) und gebaut; rote Probe erwartet `[17]`, gemessen `[19]`. Reviewer ohne Fund. Commit bb395175. **abgenommen**.
