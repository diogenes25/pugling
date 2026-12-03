---
tags: [typ/protokoll, bereich/pm]
---

# Orchestrierung der Nachtläufe e–h (2026-12-02/03): Merge, Review, Fixes

Vier parallele Nachtläufe in eigenen Worktrees ab `main` 52001d4a, danach Merge in `merge-1203-efgh`, Review und Fixes.
Auftrag des Nutzers: „Starte wieder 4 Nachtläufe wie zuvor“, später „Ja, wie zuvor“ (offene Fragen nach Empfehlung der
Orchestrierung beantworten, angehaltene Läufe mit neuem Zähler fortsetzen). Gepusht wurde nichts.

## Spuren und Ergebnis

| Spur | Branch | Abgenommen | Sonst |
|---|---|---|---|
| e | `claude/nachtlauf-2026-12-03-e-12832e` (8c422f7e) | B-596, B-1450, B-1451, B-1452, B-1453 | B-1454 neu (`idee`) |
| f | `claude/nachtlauf-2026-12-03-f-f63c80` (5632133c) | B-625, B-1460, B-638 | B-1461 abgeteilt (Formeln im Vater-Web); neue Abhängigkeit `katex` 0.19.1 |
| g | `claude/nachtlauf-2026-12-03-g-652615` (466aee80) | B-1242, B-1301 | B-1101 verworfen, B-1153 angehalten (`Verbesserung`, nicht autonom grillbar), B-1470 neu |
| h | `claude/nachtlauf-2026-12-03-h-a5e0d2` (5ca923ee) | B-1241, B-1244, B-955 | B-1434 verworfen (schon behoben), B-1480–B-1482 neu |

e und f hielten im ersten Durchgang am Fünfer-Zähler (6 bzw. 9). Nach den stellvertretenden Antworten liefen beide einen
Sprint 1b mit neuem Zähler; f danach Sprint 2 (B-638). Die Antworten stehen jeweils im `## Verlauf` der Stories, beschriftet
als „stellvertretend auf Anweisung des Nutzers (Orchestrierung, 2026-12-03)“. Eine Antwort war falsch begründet: Die Mischrunde
schreibt den Leitner-Kasten (nicht nur der Bonus ist eine Belohnungsrunde). Berichtigt – eine Teilantwort zählt dort halb wie
im Üben; der Bonus bleibt binär.

## Merge

Reihenfolge e → g → h → f in `merge-1203-efgh`, je `--no-ff`, vor jedem Commit `git diff --cached --check`.

- `frontend/playwright.config.ts` (e gegen g): beide Einträge behalten – `Exercises__MinWordsOnAssignEnabled: "false"` und
  `Seed__PlannerChild: "true"`.
- `docs/backlog/INDEX.md` (f): per `backlog-index.sh` neu erzeugt. Keine doppelten Story-Ids.
- `i18n/de.ts`/`en.ts`, `docs/openapi/v1.json`, `HomeworkAgentTests.cs`: automatisch gemergt, im Review geprüft.
- **Keine Migration** in diesem Durchgang – keine Migrationsprobe nötig.
- `katex` liegt im Worktree-Root `node_modules` (kopiert aus dem Worktree von f), damit die Junction `frontend/node_modules`
  auf den Haupt-Checkout unberührt blieb. **Nach dem Fast-Forward braucht der Haupt-Checkout `npm install` in `frontend/`.**

## Review und Fixes

`pugling-reviewer` und `frontend-reviewer` parallel über `main..merge-1203-efgh`, danach Re-Review über die Fix-Commits.

| Fund | Stufe | Behebung |
|---|---|---|
| Akzentfehler einer einzelnen Form zählte auf einer Mehrfeld-Karte halb, die richtige Form nicht (B-624 × B-625 × B-1460) | 🟡 | `fix-1203-akzent` a52364a6: Ganzantwort-Akzentfehler nur auf Karten ohne Felder; rote Probe 2/4 und 2/4 |
| Assistent prüfte Kartenzahl statt Wortzahl (Liste „beide Richtungen“) → halber Plan | 🟡 | `fix-1203-wizard` e86c1adc + c7ef3147: `ExerciseSummary.WordCount`, `ExerciseTypeManifest.MinWordsToAssign`, eine Regel `ExerciseTypeRegistry.MinWordsToAssign`; Rückfall „fragen, einmal mit `allowShortList`“; rote Proben 3→6, `[1,7]`→`[1]`, `[7]`→`[]` |
| Re-Review: Fehlerart Accent/Typo der ganzen Antwort trug den Bug in den Wissensgrad | 🟡 | f5b8a1b0: `AnswerErrorClassifier.ClassifyAsync` bekommt die Feldteile, ab zwei Teilen kein Accent/Typo; rote Probe 4/31 und 6/31 |
| Zählung der Item-Zeilen zweimal je Katalogzeile | 🟢 | bc15be27: nicht änderbar ohne Materialisieren (EF erzeugt dasselbe SQL), Kommentar im Code |
| Feste „fünf“ im Assistenten-Kommentar und Fehlertext | 🟢 | mit dem Wizard-Fix und bc15be27 |

Abgelegt als Stories (`idee`): B-1490 (freies Erinnern nimmt eine Bedeutung, Frage), B-1491 (Turmspiel: eine Bedeutung genügt,
Frage), B-1492 (Kürzen unter fünf nach dem Zuweisen, Frage), B-1493 (Teilantwort im Wissensgrad, Frage), B-1494 (Rollenfall
in den Wortgrenzen-Tests), B-1495 („Meine Wörter“ ohne Formel), B-1496 (KaTeX-CLI verlangt Node ≥ 22.12, CI fährt 20).

## Testzahlen (gemessen, `merge-1203-efgh`)

- `dotnet test Pugling.sln -c Release`: 3246/3246 auf 55533ea1 (beide 🟡-Fixes), 3248/3248 im Fix-Worktree auf bc15be27
  (Fast-Forward, identischer Baum).
- `dotnet format Pugling.sln --verify-no-changes`: 0.
- `tsc -b` 0 Fehler (nach `gen-contract`), Vitest 1750/1750 (155 Dateien), `vite build` grün.
- Playwright voll (Ports 5241/5196): 220 passed, 1 skipped, 0 failed (auf 55533ea1; der Nachzügler bc15be27 ändert nur
  Backend-Klassifikation und einen Kommentar).

## Offen für den Vater

1. **B-1153** (`DutyCalendar` liest die ganze Malus-Historie): `Verbesserung`, Fragen im Protokoll von Spur g.
2. **B-1481/B-1482** (Begriffe aus B-955), **B-1460** ist gebaut – die übrigen Fragen aus den Läufen sind stellvertretend
   beantwortet; bitte die Einträge „stellvertretend“ in B-596, B-1451, B-1452, B-625, B-1460, B-955 gegenlesen.
3. **B-1490–B-1493**: vier Fragen zur Teilwertung aus dem Review.
4. **Retro-Vorschläge** (nicht gelandet, weil eine neue Verfahrensregel erst gezeigt wird): f – im Entwickler-Brief alle
   Aufrufer und Wertungsstellen einer geänderten Regel mit Datei:Zeile listen; h – H1 die Merge-Orchestrierung schließt eine
   vorhandene Story im selben Fix-Commit, H2 `exact: true` für E2E, die einen geänderten Namen prüfen; e – Mess-Lauf vor dem
   Entwickler-Brief, Fixture-Anpassungen einer vorhergesagten Änderung zählen nicht.
5. **TalkBack-Check B-1244**: „Meine Wörter“ durchwischen, ob „Lösung zeigen: <Wort>“ angesagt wird.
6. **Zeitzonen-Fallstrick B-1470**: E2E-Specs zählen den Tag in UTC; ein Lauf über deutsche Mitternacht kann rot werden.
