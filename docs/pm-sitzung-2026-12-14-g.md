# PM-Sitzung: Nachtlauf G 2026-12-14 – Lern-Level abschließen (B-1156)

**Branch:** `claude/nl-1214-g-level-a3462d` (Start auf dem ungemergten Nacht-j-Branch, danach `main` hineingemergt, sauber). Ports 5370/5371.
Freigaben 1–13 aus `docs/nachtlauf.md`; Auftrag des Nutzers vom 2026-12-14: Wunsch-/Frage-Stories dieser Spur selbst grillen (nach Empfehlung).

## Sprint 301 – Ziel (Sohn/Vater)

„Das Lern-Level fällt nie – auch nicht am Stichtag –, die Feier gehört dem Kind (nicht dem Vater in der Ansicht als Kind), und der Aufstieg wird auch angesagt.“

## Gebaut

- **B-1882–B-1885** (513a37c4): Hook `useLernLevel`; Ansicht als Kind feiert/schreibt nichts; `role=status`-Ansage; Hub-Karte auf `LadenOderAusfall`; Balken erst mit Level; Antworten überholen sich nicht; `t` nicht in Deps. Review kein 🟡/🔴.
- **B-1880** (dc4ebaa7, 1cd1943d): Entscheidung nach Empfehlung – Untergrenze am Kind. Migration **`LearnXpCarried`** (Spalte `Children.LearnXpCarried`, `INTEGER NOT NULL DEFAULT 0`), Vertrag `carriedXp`, Hub-Zeile. Rote Proben: B1 0 statt 50, B2 `0 vs 50`, B3 (Aufsummieren beim zweiten Stichtag) `100 statt 50`.
- **B-1881**: verworfen (bleibt, B-542). 
- **B-2700** (f42fc56a): Flackern von `SohnBonus.test.tsx` gemessen (9/30 → 0/40), echter Fokus-Rennfall in `SohnBonus.tsx`.
- **B-1156** abgenommen.

## Fünfer-Zähler Sprint 301

1: Backend-Review 🟡 (Test deckte zweiten Stichtag nicht) → Test erweitert (zählt). Frontend-Review nur 🟢 (ohne Zählung). Stand: **1**.

## Messungen (Testflackern)

- Release-Suite 53 min 50 s unter Parallellast: 3 rot / 3685 grün; dieselben drei allein 57/57 grün in 44 s → Lastflackern (B-1816/B-1852-Klasse); `SchreibsperreFensterTests` fiel diesmal nicht.
- Vitest voll: Lauf 1 2172/2172, Lauf 2 ein Fehlschlag = B-2700 (behoben).
- E2E `lern-level` + `ansicht-als-kind`: 2 passed.

## Nicht erreicht

B-1800, B-1801, B-1850 (nicht gemessen), B-1816, B-1443, B-1482, B-1841, B-882 – nicht angefasst (Zeit; die Suite brauchte 54 min unter Last). B-1852 und B-1850 haben Messnotizen im Verlauf.

## Retro (nur Vorschlag)

g1: Vor dem Löschen-Pfad einer abgeleiteten Zahl (Stichtag) immer „fällt sie?“ gegen Entscheidung „sinkt nie“ prüfen – B-1880 fiel erst im Review auf, nicht beim Bauen.
g2: Flackertest erst mit 30 Wiederholungen messen, dann beheben; ein Lastverdacht war hier falsch (echter Rennfall).
