---
tags: [typ/story, status/abgenommen, bereich/motivation, rolle/student]
aliases: [Lern-Level, XP-Balken]
status: abgenommen
prio: P1
art: Wunsch
groesse: M
wo: beides
migration: nein
vertragsbruch: nein
quelle: docs/blox-fruits-motivationsplan.md#a-hoher-hebel-überschaubarer-aufwand-zuerst
grund: ""
wartet_auf: ""
ersetzt_durch: []
---

# B-1156 · Lern-Level je Kind mit XP-Balken auf jeder Sohn-Seite

Kernidee des Plans: Friedrichs Lernstand ist sein Held. Ein Lern-Level je Kind, serverseitig aus echtem Lernen
berechnet (richtige Karten, erledigte Pflichten, bestandene Klausuren; Anti-Farming wie bisher), mit XP-Balken
oben auf jeder Sohn-Seite und einer Level-Up-Feier. Offen für die Recherche: Verhältnis zur bestehenden
Helden-Stufe aus Trophäen im Turm-Spiel (Stufe aus Lernen oder aus Spiel?), ob eine Schemaänderung nötig ist
(Migration an die Kette, die Bestandsdaten der echten DB mitnimmt), und Verhältnis zur Notenstufe je Fach aus dem
Leitbild Privatlehrer. Ist-Stand am Code steht aus.

## User Story

Als *Sohn* möchte ich eine Zahl sehen, die mit jedem echten Lernschritt wächst und nie sinkt – mein Lern-Level mit Balken oben auf jeder
Seite –, damit ich merke, dass ich vorankomme, auch an einem Tag ohne Münzen.

## Ist-Stand am Code

(Recherchiert am 2026-12-12, main `1cbd4d35`, Kernbelege nachgeprüft.)

- **Auszeichnungs-Leiter** (B-221): neun Kennzahlen mit Schwellen 5/10/25/50/100 (`backend/Pugling.Api/Services/Shared/AchievementLadder.cs:8-24`),
  gespeichert nur `LadderAward`; sichtbar nur auf der Fortschritts-Seite (`frontend/src/sohn/GamificationPanels.tsx:161`, `SohnProgress.tsx:159`).
- **Helden-Stufe im Turmspiel:** nur im Godot-Client aus Spiel-Trophäen, dreieckige Kurve `30·(n−1)·n/2` (`game/core/hero_level.gd:8-23`,
  `game/data/balance.gd:48`), sichtbar nur im Spiel.
- **Notenstufe je Fach** (B-682): 1–6, kann sinken (`Models/SubjectLevelEntities.cs:10`) – kein Fortschrittsbalken.
- **Rohdaten mit eingebautem Anti-Farming:** `ItemReviewEvent` mit `ChildId` (`Models/ItemProgressEntities.cs:79-83`) bzw. `ReviewEvent.WasCorrect`
  (nur gewertet: fällig, einmal am Tag, Tipp-Regel; `Controllers/Student/PositionPracticeController.cs:895`, `:932`),
  `PositionGoalReward` (erfüllte Pflicht, eindeutig je Position und Zeitraum, `Models/PlanPositionEntities.cs:236`),
  `TestAttempt.CountsAsPassed` (`Models/StudyPlanEntities.cs:308`). Münzen taugen nicht (Handbuchungen, Malus, Zeitfenster-Faktor).
- **Kopfzeile:** `.sohn-hud` mit Avatar und Chips 🪙 💎 🔥 (`frontend/src/sohn/SohnApp.tsx:172-180`), Feier-Ebene `CelebrationLayer` (`:205`),
  „schon gesehen“ über `seenIds.ts`.

## Die echte Lücke

Es gibt keine eine, überall sichtbare Zahl, die aus dem Lernen wächst: die Leiter ist neunfach zersplittert und versteckt, die
Helden-Stufe lebt nur im Spiel, die Notenstufe kann sinken. Die Rohdaten liegen vor.

## Entscheidungen (im Auftrag des Nutzers, 2026-12-12)

Delegation des Nutzers im Dialog am 2026-12-12 (wörtlich in [B-1564](B-1564-luecketext-gesamttext-nur-einmal.md) und im Protokoll
`docs/pm-sitzung-2026-12-12-grillen.md`): Entscheidungen nach der vorgelegten Empfehlung, zur Nachprüfung durch den Vater gesammelt.

1. **Ableiten statt speichern:** XP und Level werden beim Lesen aus den Rohdaten gerechnet; keine Migration, der Bestand der echten DB
   zählt sofort. Die Level-Up-Feier merkt sich das gesehene Level am Gerät (Muster `seenIds`). Begründung: einfach, rückwirkend fair.
   Kosten: eine Feier kann auf einem zweiten Gerät noch einmal laufen – hingenommen.
2. **XP-Quellen:** gewertete richtige Antwort 1, erfüllte Pflicht (`PositionGoalReward`) 10, bestandener Test 25. Keine Münzen, keine
   Turm-Trophäen, keine Bonus-/Mischrunden-Antworten außerhalb der Wertung. Begründung: nur echtes Lernen, das Anti-Farming kommt aus
   der Wertung mit. Kosten: die Gewichte sind gesetzt, nicht gemessen – nach zwei Wochen am Bestand nachschauen.
3. **Getrennt von der Helden-Stufe im Turmspiel und neben der Leiter.** „Held aus dem Lern-Level“ (Motivationsplan A3) wird eine eigene
   Idee. Begründung: zusammenlegen hieße Balance und Kraftkurve des Spiels umbauen. Kosten: zwei Level-Begriffe für das Kind – die
   Beschriftung heißt darum „Lern-Level“, im Spiel „Helden-Stufe“.
4. **Kurve:** dieselbe dreieckige Form wie die Helden-Stufe mit Schritt 100 XP (Level 2 bei 100, 3 bei 300, 4 bei 600 …), serverseitig;
   das Level sinkt nie (es folgt aus einer wachsenden Summe). Begründung: früh schnelle Erfolge, später langsamer. Kosten: S.
5. **Ein Level-Up bringt Fanfare und Animation, keine Münzen.** Begründung: rückwirkend erreichte Level würden auf der echten DB auf einen
   Schlag ausschütten (dasselbe Argument wie B-221 E6). Kosten: keine Ökonomie-Änderung.
6. **Der Vater sieht Level und XP im Kind-Hub, nur lesend.** Und die Beute von [B-1154](B-1154-beute-bildschirm-nach-jeder-sitzung.md)
   bekommt „XP dieser Runde“ aus derselben Rechnung, sobald beide gebaut sind (nicht Teil dieser Story).

## Akzeptanzkriterien

1. `GET student/me/level` (bzw. am vorhandenen Me-/Today-Pfad) liefert `xp`, `level`, `xpIntoLevel`, `xpForNextLevel`; der Vater liest
   dasselbe für sein Kind (Besitzfilter).
2. Tests: nur gewertete richtige Antworten zählen (nicht fällige Wiederholung zählt nicht), Pflicht und Test mit ihren Gewichten, die
   Kurve an ihren Grenzen (99/100/299/300).
3. Kopfzeile jeder Sohn-Seite: Level-Chip mit dünnem Balken nach dem Avatar, `ready`-Muster (kein Schein-Level-Up beim Laden).
4. Level-Up-Feier einmal je Level und Gerät über `CelebrationLayer`.
5. Kind-Hub des Vaters zeigt Level und XP.
6. Keine Buchung entsteht (Regressionstest Ledger unverändert). Rollengang Sohn: Runde → XP steigt, bei Schwelle Feier (E2E).

## Schätzung

- **Größe M** (Anker B-03); **wo** `beides`, Backend zuerst; **migration** nein; **vertragsbruch** nein (neuer Endpunkt/neue Felder).
- **Risiken:** Lesekosten bei jedem Seitenwechsel (vier Zählabfragen; Index auf `ItemReviewEvent.ChildId` prüfen, sonst kurz cachen);
  die Wertungsregel muss aus derselben Stelle kommen wie die Münzen, keine zweite Fassung.
- **Angriffsplan:** XP-Rechnung + Tests → Endpunkt(e) → Client → Kopfzeilen-Chip → Feier → Kind-Hub → Rollengang.
- **Testweg:** neue Klasse `LernLevelTests`, Vitest für Chip und Feier, E2E Sohn. Reviewer `pugling-reviewer`, `frontend-reviewer`.

## Verlauf

- **2026-11-29** — angelegt aus `docs/blox-fruits-motivationsplan.md` (Maßnahme A1).
- **2026-12-12** — ausformuliert gegen den Code (Recherche-Agent, Kernbelege `ItemProgressEntities.cs:79-83`, `hero_level.gd:8-23`,
  `SohnApp.tsx:172` nachgeprüft); `unverifiziert` entfernt.
- **2026-12-12** — gegrillt **im Auftrag des Nutzers** (Delegation vom 2026-12-12): Entscheidungen 1–6 nach Empfehlung, AK final.
- **2026-12-12** — geschätzt: M, beides, keine Migration, kein Vertragsbruch.
- **2026-12-13** — in Arbeit, Nachtlauf j, Sprint 300 (Protokoll `docs/pm-sitzung-2026-12-13-j.md`). Gebaut in
  4ed2c92a, Tests nachgeschärft in c21562e3/ba4a33b1 und dem Folgecommit.
- **2026-12-13** — Belege je AK-Fall (Mutanten in Debug, gemessen an `ba4a33b1` bzw. `c21562e3`, Tabelle unten):
  - AK 1, Sohn liest `xp/level/xpIntoLevel/xpForNextLevel` → `LernLevelTests.cs:122` (`Neues_Kind_Steht_Auf_Level_Eins`).
  - AK 1, Vater liest dasselbe, fremder Vater 404, Sohn-Pfad für den Vater 403, Geschwister zählt nicht →
    `LernLevelTests.cs:190`; Mutanten B10 (Zählung ohne Kindfilter) und B11 (ohne `ChildOwnershipFilter`) → rot.
    Client: `PuglingClientTests.cs:480`.
  - AK 2, nur gewertete richtige Antworten (zweite Antwort derselben Karte am selben Tag und falsche zählen nicht) →
    `LernLevelTests.cs:141`; B1 (Gewicht 2) und B7 (jede Antwort statt `CorrectReviews`: 3 statt 1) → rot.
  - AK 2, Pflicht 10 und Test 25, Korrektur wie die Pflicht (B-768) → `LernLevelTests.cs:163`; B2 (15), B3 (20),
    B8 (nur gespeichertes `Passed`: 2 statt 3 Tests), B9 (`Passed` oder Korrektur: 4 statt 3) → rot.
  - AK 2, Kurve an 99/100/299/300 (+0, 599, 600) → `LernLevelTests.cs:107`; B4 (Schritt 90), B5 (`<` statt `<=`: 100 →
    Level 1), B6 (Spanne = Startwert des nächsten Levels) → rot. Gewichte zusätzlich `:112`.
  - AK 3, Chip nennt Level und Fortschritt, Balken anteilig → `LernLevel.test.tsx:18`; F4 (Faktor 10 statt 100) → rot.
  - AK 3, `ready`-Muster: vor dem Laden kein Level → `LernLevel.test.tsx:26`; F5 (Platzhalter „1“) → rot.
  - AK 4, erstes Laden merkt still → `LernLevel.test.tsx:36`, F1 → rot; dasselbe Level nicht noch einmal → `:46`, F2
    (`>=`) → rot; Marke sinkt nicht → `:51`, F3 → rot. In der App: E2 (Feier auch beim ersten Laden) → rot an
    „erstes Laden feiert nicht“, E3 (Marke nach einer Feier nicht geschrieben) → rot an „dasselbe Level feiert nicht
    zweimal“ (`e2e/lern-level.spec.ts`).
  - AK 5, Kind-Hub zeigt Level, XP, Rest und Herkunft, Balken `aria-hidden` → `VaterKindUebersicht.test.tsx:77`; F6
    (XP gesamt statt im Level) → rot.
  - AK 6, Lesen bucht nichts, auch über eine Levelgrenze → `LernLevelTests.cs:215` (Ledger-Zeilen vorher = nachher).
    Rollengang als E2E `e2e/lern-level.spec.ts`: Runde → Chip Level 2, Feier „Lern-Level 2!“; E1 (Level nur beim
    ersten Laden lesen) → rot an `/^Lern-Level 2,/`.

| Mutante | Stelle | erwartet | gemessen |
|---|---|---|---|
| B1 | `LearnLevelService.cs:13` | rot | rot |
| B2 | `LearnLevelService.cs:16` | rot | rot |
| B3 | `LearnLevelService.cs:19` | rot | rot |
| B4 | `LearnLevelService.cs:25` | rot | rot |
| B5 | `LearnLevelService.cs:41` | rot | rot |
| B6 | `LearnLevelService.cs:42` | rot | rot |
| B7 | `LearnLevelService.cs:57` | rot | rot |
| B8 | `LearnLevelService.cs:58` | rot | rot |
| B9 | `LearnLevelService.cs:58` | rot | rot |
| B10 | `LearnLevelService.cs:60` | rot | rot |
| B11 | `ChildrenController.cs:21` | rot | rot |
| F1 | `LernLevel.tsx:18` | rot | rot |
| F2 | `LernLevel.tsx:19` | rot | rot |
| F3 | `LernLevel.tsx:19` | rot | rot |
| F4 | `LernLevel.tsx:47` | rot | rot |
| F5 | `LernLevel.tsx:53` | rot | rot |
| F6 | `VaterKindUebersicht.tsx:152` | rot | rot |
| E1 | `SohnApp.tsx:150` | rot | rot |
| E2 | `SohnApp.tsx:143` | rot | rot (zweiter Lauf; im ersten „abweichend“, siehe unten) |
| E3 | `SohnApp.tsx:142` | rot | rot (`if (!decision.celebrate) writeSeenLevel(…)`) |

- **2026-12-13** — Rote Proben mit Zahl (Auflage 5): `Vater_Liest_Dasselbe…` erwartet 404, gemessen 200 beim ersten
  Lauf (Testfehler: beide Väter waren Adult 1, behoben). E2 im ersten Probenlauf „abweichend“: die Spec prüfte beim ersten
  Laden nur „Lern-Level 2!“ und mit `toHaveCount(0)`, das bis zum Verschwinden der 4-s-Feier wartet – Debug-Lauf zeigte
  Zähler 1 („Lern-Level 1!“) und trotzdem grün. Spec zählt jetzt sofort jede Level-Feier; E2 danach rot am richtigen Ort.
- **2026-12-13** — `pugling-reviewer` (Suite im Worktree in Debug 3621/3621, ratchet 373): kein 🔴.
  - 🟡 1 Stichtag (B-737) löscht die Quellzeilen, das Level fällt dort zurück → Entscheidung nötig (Untergrenze mit
    Migration oder gewolltes Zurücksetzen), nicht selbst entschieden: [B-1880](B-1880-lern-level-ueber-den-stichtag.md).
    Vertrag und Service-Doku nennen den Stichtag jetzt als einzige fallende Stelle (nur Doku, ohne Zählung).
  - 🟡 2 `TestsPassed` zählt Nachtrags-Tests des Vaters und Selbstcheck-Tests mit – dieselbe Zählung wie Missionen und
    Leiter, Nachtrag zählt nach B-542 für das Kind → dokumentiert, Frage [B-1881](B-1881-nachtrags-tests-im-lern-level.md)
    (nur Doku, ohne Zählung).
  - 🟢 Client-Test `Supervisor_liest_das_Lern_Level…` hatte eine Zusicherung, die nicht fallen kann (`Level >= 1`) →
    vergleicht jetzt jedes Feld mit dem Roh-JSON der Route (behoben, ohne Zählung nach Freigabe 10).
  - 🟢 bekannt, dokumentiert: eine erfüllte Pflicht mit `PointsGoalMet = 0` schreibt keine `PositionGoalReward`
    (`PositionProgressService.cs:959`) und bringt darum keine 10 XP; die Ansicht als Kind (B-1442) zählt nicht (globale
    Abfragefilter, nicht eigens getestet).
- **2026-12-13** — `frontend-reviewer`: 🔴1 die Kopfzeile lief mit dem Level-Chip auf 375 px seitlich über (gemessen mit
  Playwright an `index.css`: Dokumentbreite 436–454 px je Schrift und Münzstand; ohne Chip 375–386). Behoben in
  `frontend/src/index.css` (`.sohn-hud` umbricht, unter 420 px dichtere Chips): 360/375/393 px ohne Überlauf, bei üblichem
  Münzstand eine Zeile. Beleg: `frontend/e2e/lern-level.spec.ts:110` (Dokumentbreite ≤ 375). Rote Probe: ohne die CSS-Zeilen
  402 > 375 an genau dieser Zeile, mit ihnen 1 passed (2.4m). **Zähler 5.**
  - 🟡2–🟡5 bewusst **nicht** behoben, als Defekte angelegt: jede weitere Code-Behebung risse die Grenze von Freigabe 3
    (> 5) und beendete den ganzen Lauf. [B-1882](B-1882-ansicht-als-kind-verbraucht-level-feier.md) Ansicht als Kind
    verbraucht die Feier, [B-1883](B-1883-level-aufstieg-ohne-ansage.md) Aufstieg ohne Ansage,
    [B-1884](B-1884-lern-level-karte-laden-oder-ausfall.md) Kind-Hub-Karte ohne `LadenOderAusfall`,
    [B-1885](B-1885-level-balken-waechst-beim-laden-von-null.md) Balken wächst beim Laden von 0 %; die 🟢 6–8 stehen in
    B-1885.
- **2026-12-13** — **angehalten, bleibt `in-arbeit`**: alle AK sind belegt (Tabelle oben, E2E grün), aber vier 🟡 des
  Frontend-Reviews sind offen (B-1882–B-1885), davon zwei sichtbar für Kind bzw. Vater (B-1882, B-1883). Abnahme erst,
  wenn sie behoben sind oder der Vater sie ausdrücklich nachrangig stellt; dazu die Fragen B-1880 und B-1881.
- **2026-12-14** — abgenommen (Nachtlauf G, Sprint 301, `docs/pm-sitzung-2026-12-14-g.md`): B-1882 bis B-1885 behoben (513a37c4,
  `frontend-reviewer` ohne 🟡/🔴), B-1880 entschieden und gebaut (Stichtag trägt die XP über, Migration `LearnXpCarried`, dc4ebaa7/1cd1943d),
  B-1881 verworfen. Belege: Release-Suite 3685/3688, die drei Roten (`SchreibwegMessungTests.Messung_Verlauf`, `ImpersonationTests.Lesegang…`,
  `ProbeKlausurTests.Antwort_Neben_Uebung…`) allein 57/57 grün (Last, siehe B-1816/B-1852); Vitest 2172/2172 (ein Lauf), E2E
  `lern-level.spec.ts` + `ansicht-als-kind.spec.ts` 2 passed (Ports 5370/5371). Rollengang: die E2E (Sohn-Runde → Level 2 → Feier einmal);
  Handy nicht geprüft.
