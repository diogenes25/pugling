---
tags: [typ/story, status/geschaetzt, bereich/motivation, rolle/student]
aliases: [Lern-Level, XP-Balken]
status: geschaetzt
prio: P1
art: Wunsch
groesse: M
wo: beides
migration: nein
vertragsbruch: nein
quelle: docs/blox-fruits-motivationsplan.md#a-hoher-hebel-überschaubarer-aufwand-zuerst
grund: ""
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
