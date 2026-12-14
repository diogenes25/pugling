# PM-Sitzung: Nachtlauf 2/F – Belohnungs-Ökonomie (Runde 2)

**Datum:** 2026-12-14  ·  **Moderation:** PM (autonom, Nachtlauf 2/F)
**Basis:** Worktree stand auf `1c6f01fe`, per `git merge --ff-only main` auf `590d9494` vorgespult (Runde 1 gemergt).
**Auftrag:** B-1154 abnehmen, danach Wunsch-/Frage-Stories der Spur selbst grillen (Position des Vaters, nach Empfehlung des
Agenten; Freigabe des Nutzers 2026-12-14), bauen, abnehmen. Keine Handy-/Geräteproben, keine Heimnetz-Läufe, kein Push/Merge.

## Ergebnis in einer Tabelle

| Story | Ergebnis | Beleg |
| --- | --- | --- |
| B-1154 Beute-Bildschirm | **abgenommen** | Spalten gestrichen (Migration `BeuteSerieSpaltenGestrichen`), Abzugs-Test, E2E `beute.spec.ts` grün (Ports 5461/5462) |
| B-1481 Zielbonus gesamt ↔ Punkte im Plan | **entschieden + abgenommen** | Vater-Karte heißt „Punkte im Plan“; Vitest `src/vater` 876/876 |
| B-1560 Rechenweg-Münzen am Einführungstag | **entschieden (b) + abgenommen** | `RechenwegTests` 16/16, breiter Lauf 235/235, rote Probe 1/16 |
| B-1157, B-773, B-779, B-1550, B-1032, B-594, B-1031, B-1201 | **unberührt** | Zeit/Zähler – siehe Offen |

## B-1154: was die Mutantenprobe fand

Die Runde-1-Notiz „M5: `LootStreakBefore/After` nur geschrieben, nie gelesen“ stimmte im Kern, aber breiter: `LootService`
liest die Spalten zwar (`session.LootStreakBefore ?? 0`), doch beide Controller setzen die Werte im Speicher unmittelbar nach dem
Schreiben, und die Antwort entsteht aus dem Speicher; die Serie wird bei jedem Schließen neu berechnet (Review-Fund 🟡1 der
Runde 1). Gelesen wurden die Spalten also nie aus der DB. Dasselbe gilt für `TestAttempts.LootChestEarned` (ein Versuch wird
einmal abgegeben). Mutanten (alle gegen `BeuteTests`, Debug, vor dem Umbau):

| Mutant | Ergebnis vorher |
| --- | --- |
| A: Test-Submit schreibt `LootStreakAfter` in die `Before`-Spalte | **überlebt** (7/7 grün) |
| B: Test-Submit schreibt `LootChestEarned = false` | **überlebt** (7/7 grün) |
| C: Beute summiert auch Abzüge (Positiv-Filter im `LootService` weg) | **überlebt** (7/7 grün) |
| D: `Before` rechnet ab dem Tag statt ab dem Vortag | rot (1/7) |

**Entscheidung nach Empfehlung des Agenten:** *Spalten streichen, nicht lesen.* Ein Lesepfad für etwas, das nur einmal beantwortet
wird, wäre toter Code, und „eingefrorene“ Serie widerspräche dem Fund 🟡1. Bleibt: `PracticeSessions.LootChestEarned` (das zweite
`end` liest es – Truhe geht sonst an der Idempotenz der Box verloren).

- Migration `20261214073121_BeuteSerieSpaltenGestrichen`: fünf Spalten weg (`PracticeSessions.LootStreakBefore/After`,
  `TestAttempts.LootStreakBefore/After/LootChestEarned`). Test `BeuteSerieSpaltenGestrichenMigrationTests` legt Altzeilen mit Werten in
  den gestrichenen Spalten an, migriert vorwärts, prüft Zeilen, behaltenes Flag und fehlende Spalten. Nur gegen eine Wegwerf-Datei
  geprobt, **nicht** an einer Kopie der echten DB.
- C: neuer Test `Beute_Zaehlt_Keine_Abzuege_Auch_Wenn_Sie_Die_Runde_Tragen` – mit Mutant rot (1/8), ohne grün.
- Test-Submit pinnt jetzt auch `streakBefore`.
- Gezielter Lauf `Beute|SchreibwegMessung|SchemaGuard|ConventionGuard|Migration|DocsCapture`: **110/110 grün**. E2E `beute.spec.ts`
  (Rollengang Sohn, Handy-Viewport 375): grün. `SchreibwegMessungTests` (Runde-1-Wächter) grün.
- Die von der Runde-1-Notiz genannten Mutanten M3/M4 standen nirgends mit Wortlaut; die obigen A–D sind die selbst gesetzten.

## B-1481 / B-1560 (Entscheidungen im Auftrag, nach Empfehlung)

Entscheidungen stehen in den Stories (`## Entscheidungen`, Vermerk „Freigabe des Nutzers (Autonomer Modus) 2026-12-14, Entscheidung
nach Empfehlung des Agenten“). Kurz: B-1481 ein Wort, eine Zahl → „Punkte im Plan“ mit Hover-Hinweis; B-1560 (b): am Einführungstag
zählt das Abtippen nur für die Box, nie für Münzen (Mischrunde und Vokabel-Lernkarte verhalten sich ebenso).

## Review (`pugling-reviewer`)

Kein Blocker. Eingearbeitet: Test für die falsche Antwort am Einführungstag (`RechenwegTests` 17/17) und Kommentar zur Nicht-Leitner-Position. Offen bleiben Tests für Supervisor-Nachtrag, Nicht-Leitner und `setMode` (🟡); die Gesamtsuite lief hier nicht (Auftrag).

## Offen

- B-1157 (Sammelkarten, XL, braucht Bildquelle und Schema), B-773 (Dad-Sequenz, Server-Signal „Vortag verfehlt“ + Frontend),
  B-779/B-1550/B-1032/B-594/B-1031/B-1201: nicht begonnen. B-1157 und B-779 sind Etappen-Epen und gehören je in einen eigenen Lauf.
- Migration `BeuteSerieSpaltenGestrichen` vor dem Heimnetz-Start an einer Kopie proben.
- `full-flow.spec.ts` (Zeile 182/188, „Punkte im Plan“) nicht gelaufen; ein Vitest für das Label der Vater-Karte fehlt.

## Retro (nur Vorschlag)

Eine Mutantenprobe gehört in die Abnahme jeder Story, die neue Spalten einführt: „wird die Spalte aus der DB gelesen?“ lässt sich
mit einem einzigen Mutanten (Wert falsch schreiben, Test grün?) in zwei Minuten beantworten, statt als Notiz zu überleben.
