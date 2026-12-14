---
tags: [typ/protokoll, bereich/pm]
---

# Nachtlauf 2/B, 2026-12-14 (Spur Tagesplaner, Pflicht-/Tageslast-Logik, Stichtag, Klassenarbeits-Anzeigen)

Branch `claude/nl-1214b-b-planer-cfea85`, Ausgangspunkt `main` 590d9494 (fast-forward). Freigabe des Nutzers vom 2026-12-14:
`Wunsch`/`Frage` dieser Spur durften nach Empfehlung des Agenten entschieden werden (Zeile im `## Verlauf` jeder Story).
Kein Push, kein Merge nach main, keine Datenläufe gegen die echte DB; Wegwerf-Server auf :5420/:5423, E2E auf :5421/:5422.

## Sprint (roter Faden: Was der Planer zählt und sagt, stimmt mit dem überein, was Vater und Kind sehen)

| Story | Ergebnis | Beleg |
| --- | --- | --- |
| B-1100 | gebaut: Planer-Texte und Vater-Beschriftungen sagen „Karten“ | 89 Planer-Tests grün; vitest; E2E `tagesplan-schatten`, `lerntage-und-pause` |
| B-1637 | gebaut: überfällige Karten in „Wenn du Lust hast“ | vitest `Warteschlange.test.tsx` (neue Fälle rot gegen Altcode) |
| B-1793 | gebaut: Regel in `frontend/CLAUDE.md` | – |
| B-1201 | gebaut, Migration `TowerTrophiesCarried` | StichtagTests (Übertrag 2, Leser zeigt 2); Migration an Kopie geprobt |
| B-1577 | gebaut: Grund `no_exercises`, Fensterfeld zieht nach | Backend-Test rot (erwartet `no_exercises`, gemessen `null`), vitest |
| B-1481 / B-1482 | gebaut: „Punkte im Plan“ beim Vater, „Münzen am Nachtragstag gebucht“ | vitest, E2E `full-flow`, `vater-zeitachse` (4 von 4 grün) |
| B-1205 | siehe Story: Bonusrunde als Vorschlag am Plan, Migration `DailyPlanBonus` | KindQueueTests (2 neu), Regeltest, vitest |
| B-1031 | verworfen (wächst sich bis 24.12. aus) | Rechnung 26.11. + 28 Tage |
| B-1553 | geteilt in B-3100, B-3101, B-3102 (gegrillt, nicht gebaut) | – |
| B-2301 | gegrillt (Vorschlag am Plan, Tabelle `PrepReminder`), nicht gebaut | – |
| B-1153 | angehalten: nicht messbar | `DailyPlans` der Kopie: 0 Zeilen |
| B-1032 | angehalten: die Story verlangt erst die Söhne zu fragen | – |

## Migrationen (Kette nur verlängert)

- `20261214072751_TowerTrophiesCarried` (`Children.TowerTrophiesCarried`, int, Default 0).
- `20261214074457_DailyPlanBonus` (`DailyPlans.BonusPositionId`, `BonusExerciseTitle`, `BonusReason`, alle nullable).
- Geprobt an der Kopie `pugling.db.bak-auto-20261214-081947` (nach `scratchpad/probe.db`, Wegwerf-Server :5420, :5423); die echte Datei wurde nie geöffnet.

## Fünfer-Zähler (Sprint)

1. Reviewer 🟡 B-1100: Fehlertext „neuen Wörtern“ übersehen (Code+Test, zählt).
2. Reviewer 🟡 B-1201: Leser `TrophiesAsync` ungetestet, Test ergänzt (zählt).
3. Selbst-Fund B-1205: Test `KindQueueTests` rot, weil ein scharfer Plan ohne Aufgabe keine Pflicht macht (Testaufbau, zählt).
Stand siehe Abschluss unten.

## Nachschau / nachgeschaut

- B-1637: Behauptung „überfällige Karten kosten nie etwas“ nachgerechnet: `ChildQueueService` legt jede Pflicht mit offenem Ziel nach Heute/Diese Woche (`late` ändert die Gruppe nicht), nur `cards` ohne offene Pflicht und Ziele landen in `Overdue`.
- B-1031: Rechnung 26.11. + 28 Tage = 24.12.
- B-1153: `DailyPlans`/`DailyTaskPenalties` der Kopie vom 14.12. leer.

## Retro (nur Vorschlag)

Ein Planer-Modus ändert, was „Pflicht“ heißt (`Enforced` macht nur Plan-Aufgaben zur Pflicht): Tests, die den Modus säen, sollten einen Helfer „Pflicht des Tages“ nutzen, statt DailyPlan/DailyTask von Hand zu bauen.
