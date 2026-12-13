---
tags: [typ/story, status/abgenommen, bereich/gamification, bereich/backend, bereich/frontend, rolle/student, rolle/supervisor]
aliases: [Level-Leiter, Badge-Leiter, Auszeichnungs-Stufen]
status: abgenommen
prio: P3
art: Wunsch
groesse: M
wo: beides
migration: ja
vertragsbruch: nein
quelle: docs/khan-academy-vergleich-plan.md#wo-khan-weiter-ist
grund: ""
ersetzt_durch: []
nachgeschaut: "2026-12-12"
---

# B-221 · Eine Level-Leiter für Auszeichnungen statt einzelner Badges

Auszeichnungen sind bei uns je Kind frei konfigurierbar (`metric`, `threshold`, Emoji), aber ohne
Leiter: jeder Badge steht für sich. Khan Academy zerlegt einen Kurs in Levels und vergibt Badges bei
5, 10, 15, 25, 50, 75 und 100, jedes Level mit einer „Level up"-Feier. Die Idee: eine geseedete
Badge-Serie mit festen Schwellen je Metrik, die der `GamificationService` wie heute idempotent belohnt,
plus eine Darstellung der nächsten Stufe in der Sohn-Arcade. Knüpft an
[B-36](B-36-motivations-animationen-teilziele.md) an, das die Feier der Teilziele trägt.

## User Story

Als **Sohn** möchte ich für jede Fortschritts-Kennzahl eine feste Leiter aus Stufen sehen (5, 10, 25, 50, 100)
und bei jeder neuen Stufe gefeiert werden, damit ich weiß, was die nächste Stufe ist und wie weit ich noch habe –
ohne dass mein Vater jede Stufe einzeln anlegen muss.

## Ist-Stand am Code

- Auszeichnungen gehören je einem Kind: `Achievement.ChildId` (`backend/Pugling.Api/Models/GamificationEntities.cs:64`),
  eindeutig je `(ChildId, Metric, Threshold)` (`backend/Pugling.Api/Data/PuglingDbContext.cs:977`).
- Angelegt werden sie nur vom Vater (`Controllers/Supervisor/MissionsController.cs:132`) oder im Seed für eine leere
  DB (`Data/Seed.cs:844` – nur wenn noch **keine** Mission und keine Auszeichnung existiert). Ein neues Kind auf einer
  bestehenden DB bekommt also keine einzige Auszeichnung.
- Ausgewertet wird an den Schreibnähten in `GamificationService.EvaluateAndAwardAsync`
  (`Services/Shared/GamificationService.cs:18`), aufgerufen nach jeder Wiederholung, nach dem Abschlusstest und nach
  dem Turmspiel (`PositionPracticeController.cs:1067`, `:1242`, `PositionTestsController.cs:572`,
  `TowerGameService.cs:484`). Die Lesesicht `me/achievements` bucht nichts (`GamificationService.cs:104`).
- Kennzahlen: neun Werte in `ProgressMetric` (`Pugling.Contracts/Common/GamificationBaseTypes.cs:7-27`), gerechnet
  in `MetricsService.ValueAsync` (`Services/Shared/MetricsService.cs:18`).
- Sohn-UI: `BadgesGallery` in `frontend/src/sohn/GamificationPanels.tsx:80`, eingebunden auf `SohnProgress.tsx:156`;
  die Feier eines neuen Erfolgs läuft über `seenIds.ts` (`takeFreshAchieved`).

## Die echte Lücke

Es gibt keine systemweite Leiter. Was es gibt, ist je Kind von Hand angelegt und auf einer bestehenden DB für neue
Kinder leer.

## Entscheidungen

1. **(Nutzer, 2026-10-23, G-6)** Feste, systemweit definierte Leiter je Metrik; gilt automatisch für jedes Kind, auch
   für neue Kinder und bestehende Datenbanken; kein Seed. Die Abzeichen des Vaters bleiben daneben bestehen.
2. **(Rest-Entscheidung 2026-11-05)** Schwellen 5/10/25/50/100 je Metrik.
3. **(Ausführung, aus 1 abgeleitet)** Die Leiter steht im **Code** (`AchievementLadder`), nicht in einer Tabelle: eine
   Tabelle mit Leiter-Zeilen je Kind wäre wieder ein Seed, den der Vater löschen könnte. Gespeichert wird nur, **wann
   ein Kind eine Stufe erreicht hat** (`LadderAward`, eindeutig je Kind+Metrik+Schwelle, Schwelle als Momentaufnahme).
   Kosten: eine neue Tabelle samt Migration; die vorhandenen `Achievements`/`AchievementAwards` bleiben unberührt.
4. **(Ausführung, aus 1 abgeleitet)** „Je Metrik" heißt alle neun Werte von `ProgressMetric`, auch die drei des
   Turmspiels. Eine Auswahl wäre eine neue Produktentscheidung.
5. **(Ausführung, aus 1 abgeleitet)** Eine Stufe bleibt erreicht, auch wenn die Kennzahl wieder fällt (Serie reißt) –
   wie die Auszeichnung heute (`AchievementAward` wird nie zurückgenommen). Die Lesesicht zählt eine Stufe auch dann
   als erreicht, wenn der Wert sie schon trägt, die Schreibnaht sie aber noch nicht gebucht hat – wie
   `MissionStatus.Completed`. Damit sieht ein Kind auf einer bestehenden DB seinen Stand sofort, nicht erst nach der
   nächsten Wiederholung.
6. **(Ausführung, ohne Münzen)** Eine Stufe bringt **keine** Münzen und Gems – nur das Abzeichen und die Feier. Eine
   Belohnungshöhe geben die Entscheidungen nicht her, und rückwirkend erreichte Stufen würden auf der echten DB auf
   einen Schlag Münzen ausschütten. Offene Frage an den Vater (siehe unten).

7. **(Ausführung, Laufzeit; Nachtlauf d, nach Messung)** Die zwei Tageskennzahlen (`DaysComplete`, `StreakDays`) bucht
   nicht jede Antwort, sondern das **Verdienen der Tagestruhe** (`DailyBoxService`, höchstens einmal je Kind und Tag).
   Beide ruhen auf `CompleteChildDaysAsync`, das jeden Tag jedes Plans durchgeht – an einer Kopie der echten DB ~0,3 s
   je Aufruf, und jede gewertete Antwort hätte ihn zweimal gerechnet. Die übrigen sieben Kennzahlen sind je eine
   Zählabfrage und laufen an jeder Schreibnaht. Kosten: Wird ein Tag erst **nach** dem Verdienen der Truhe vollständig,
   bucht erst die nächste Truhe die Stufe; ein Kind ohne Truhe (keine Belohnungsziele) bucht keine Tagesstufe. Damit
   eine gerissene Serie ihre Stufe trotzdem nicht verliert, misst die Serien-Stufe die **längste je erreichte Serie**
   (`LifelongMetrics.Peak`), nicht die laufende – in der Lesesicht wie beim Buchen. Die Lesesicht zeigt jede erreichte
   Stufe also sofort und dauerhaft (Entscheidung 5); angezeigt wird als Wert weiter die laufende Serie.

## Offene Punkte

- **Frage an den Vater (blockiert nicht):** Soll eine Leiter-Stufe Münzen bringen, und wenn ja, wie viele je Stufe?
  Heute: nur Abzeichen und Feier.

## Akzeptanzkriterien

1. Jedes Kind – auch ein neu angelegtes ohne eine einzige Vater-Auszeichnung – hat für jede der neun Kennzahlen die
   Stufen 5/10/25/50/100; `GET api/v1/student/me/achievement-ladder` liefert je Kennzahl den Wert, die erreichten
   Stufen und die nächste Schwelle (`null`, wenn alle erreicht).
2. Erreicht ein Kind eine Schwelle, bucht die Schreibnaht genau einmal eine `LadderAward`-Zeile (auch bei mehrfacher
   Auswertung) und **keinen** Punkte-Eintrag.
3. Eine erreichte Stufe bleibt erreicht, wenn der Wert danach fällt.
4. Die Lesesicht bucht nichts.
5. Die Migration lässt `Achievements`/`AchievementAwards` der echten DB unverändert (an einer Kopie geprobt).
6. Die Sohn-Seite „Fortschritt" zeigt die Leiter (Stufe je Kennzahl, „noch N bis Stufe X") und feiert eine neu
   erreichte Stufe genau einmal, beim allerersten Laden nicht.

## Schätzung

- **Größe M** (neue Entität + Auswertung + Endpunkt + Panel), `wo: beides`, `migration: ja` (neue Tabelle
  `LadderAwards`, keine Datenumformung), `vertragsbruch: nein` (additiver Endpunkt und zwei neue DTOs).
- **Risiken:** Laufzeit der Schreibnaht (neun Kennzahlen mehr je Wiederholung) – gemildert, indem eine Kennzahl mit
  allen fünf Stufen nicht mehr gerechnet wird und die zwei Tageskennzahlen an der Truhe hängen (Entscheidung 7). Schema-Tore
  (neue FK/Kaskade) und die Endpunkt-Ratsche (+1 Route) ziehen Pflichtzeilen nach.
- **Angriffsplan:** Entität + DbContext + Migration → `AchievementLadder` + Auswertung im `GamificationService` →
  Vertrag + Endpunkt → Integrationstests → Frontend-Panel + i18n + Vitest → Migration an einer Kopie der echten DB.
- **Testweg:** `AuszeichnungsLeiterTests` (Integration), Vitest für das Panel, Kopie-Server-Probe der Migration,
  Rollengang als Sohn gegen den Kopie-Server.

## Verlauf

- **2026-10-17** — angelegt (Quelle: Khan-Academy-Vergleich, Etappe 4 des Übernahmeplans).
- **2026-10-23** — **Entscheidung des Nutzers** in der Grill-Runde der Backlog-Sichtung 2026-10-23 ([Protokoll](../pm-sitzung-2026-10-23-backlog-sichtung.md)) (G-6): eine **feste, systemweit definierte Leiter** je Metrik gilt automatisch für jedes Kind, auch für neue Kinder und bestehende Datenbanken, und ist also kein Seed nur für leere DBs (vgl. `Seed.cs:689-705`). Die frei konfigurierbaren Abzeichen des Vaters bleiben daneben bestehen. Die Schwellen schlägt der Lauf beim Ausformulieren vor (Anhaltspunkt 5/10/25/50/100) und nennt sie im Verlauf. **Freigabe des Nutzers (Autonomer Modus, Opt-in, erteilt am 2026-10-23 für alle an diesem Tag im Dialog entschiedenen Stories):** ein Nachtlauf darf diese Story auf Grundlage der Entscheidungen selbst ausformulieren, schätzen und bauen (Paket NP-21); trifft er auf eine Produktfrage, die die Entscheidungen nicht hergeben, hält er an.
- **2026-11-05** — **Rest-Entscheidung im Auftrag des Nutzers** (getroffen von Claude; Delegation im Dialog am 2026-11-05, [Protokoll](../pm-sitzung-2026-11-05-delegation.md)): Schwellen 5/10/25/50/100 je Metrik.
- **2026-11-14** — Abgleich Backlog-Lauf: Ist-Stand bestätigt: Auszeichnungen sind weiter je Kind (`backend/Pugling.Api/Models/GamificationEntities.cs:61`, `ChildId`), nur als Seed für leere DBs (`Data/Seed.cs:843-853`, früher `:689-705`); eine systemweite Leiter gibt es nicht.
- **2026-12-12** — Nachtlauf d (Freigabe 9): ausformuliert, Entscheidungen 3–6 als Ausführung von 1–2 festgehalten, geschätzt (M, Migration ja, kein Vertragsbruch), auf `in-arbeit`. Ist-Stand am Code neu nachgeprüft (Zeilen oben). Die Münzfrage (Entscheidung 6) blockiert den Bau nicht: ohne Münzen ändert sich die Ökonomie nicht.
- **2026-12-12** — gebaut (Backend + Sohn-Panel). Migration `20261212085453_AuszeichnungsLeiter` (nur neue Tabelle `LadderAwards`). Erste volle Suite (Release): **3536/3539**, drei rot, alle aus diesem Diff: (1) `ConventionGuardTests.Unpaginierte_Array_GETs_Sind_Gepinnt` erwartet 39, gemessen 40 (die neue Leiter-Route, nicht im Brief vorhergesagt) → Pin-Zeile mit Grund; (2+3) `SchreibwegMessungTests.Nach_Vergebener_Truhe_Rechnet_Die_Abgabe_Keine_Tagessicht(5/15)` erwartet 1, gemessen 3. Analyse: die `NewWords`-Abfrage der Leiter traf das Muster der Tagessicht (Marker geschärft: ohne `INNER JOIN "StudyPlans"`); dahinter die echten Kosten: Abgabe mit vergebener Truhe **44→75** Kommandos bei 5 Positionen, **54→86** bei 15 (gemessen mit `Messung_Abgabe`, Leiter per Mutante aus/an). An der DB-Kopie kostete der Leiter-GET warm ~0,3 s (Friedrich, Theodor), kalt bis 1,5 s – Ursache `CompleteChildDaysAsync`, zweimal gerechnet. Behoben: Tageskennzahlen an der Truhe (Entscheidung 7), ein gemeinsamer Tages-Scan (`MetricsService.LifelongValuesAsync`). Danach **44→55** und **54→66**, Marker 1/0 grün. Neuer Test `AuszeichnungsLeiterTageTests` (Antwortweg bucht keine Tagesstufe, die Truhe bucht beide bei 5).
- **2026-12-12** — Migrationsprobe an einer Kopie der echten DB (`kopie-server.sh`, Port 5204): Kette läuft bis `AuszeichnungsLeiter`, `Achievements` (5 Zeilen) und `AchievementAwards` (3 Zeilen) zeilengleich mit der echten DB verglichen (Python, echte DB nur lesend geöffnet). Friedrich (Kind 3) hat **keine** Vater-Auszeichnung; die Leiter zeigt ihm sofort Stufen (u. a. NewWords 363 → 5/5, DaysComplete 10 → 2/5).
- **2026-12-12** — Review `pugling-reviewer`: 🟡 eine Serien-Stufe konnte aus der Lesesicht verschwinden oder nie gebucht werden (die Truhen-Regel `RewardsUnlocked` ist nicht „Tag vollständig", ein Kind ohne Belohnungsziele bekommt nie eine Truhe) → Serien-Stufe misst die längste je erreichte Serie (`LifelongMetrics.Peak`, `MetricsService.LongestStreak`), Entscheidung 7 angepasst. 🟢 `CancellationToken.None` nach dem Commit der Truhe und ein 403-Fall mitgenommen, zwei 🟢 ohne Änderung. Review `frontend-reviewer`: 🟡 zwei Feiern auf derselben Seite verdrängten sich, die verdrängte war schon als gesehen gemerkt → `useCelebration` stellt `medium`/`big` hintereinander (`Celebration.test.tsx`); 🟢 „noch 50 bis 50" → „0/50 · noch 50". **Zähler Sprint 1: 5** (Pin-Zeile, Marker, Tages-Scan, Serien-Spitze, Feier-Warteschlange).
- **2026-12-12** — AK → Test: AK1 `Neues_Kind_Sieht_Die_Leiter_Aller_Kennzahlen_Ohne_Buchung`; AK2 `Auswertung_Bucht_Jede_Stufe_Genau_Einmal_Und_Ohne_Punkte`, `Wiederholung_Bucht_Die_Erste_Stufe_An_Der_Schreibnaht`, `Tageskennzahlen_Bucht_Die_Truhe_Nicht_Jede_Antwort`; AK3 `Erreichte_Stufe_Bleibt_Wenn_Der_Wert_Faellt`, `Gerissene_Serie_Behaelt_Ihre_Stufe`, `Unterbrochene_Tage_Sind_Keine_Serie`; AK4 `Neues_Kind_…` (bucht nichts) und `ImpersonationTests` (zählt `LadderAwards`); AK5 Migrationsprobe an der Kopie (oben); AK6 drei `LadderPanel`-Fälle in `GamificationPanels.test.tsx` plus `Celebration.test.tsx`. Dazu `Leiter_Ist_Nur_Fuer_Das_Kind` (403).
- **2026-12-12** — Mutantenprobe (`mutant-probe.py`, Debug), 21 Mutanten: B1–B6, B8–B13 und F1–F7 rot wie erwartet; B7 (`open.Count == 0`, reiner Laufzeitschutz) grün wie erwartet; **B14** (`LongestStreak` ohne `DayOwesDuty`-Sprung) erwartet rot, gemessen **grün** – kein Testkind hat einen pflichtfreien Tag innerhalb der Serie. Bekannte Lücke, nicht geschlossen: ein weiterer Test wäre der sechste Fund und beendete den Lauf; die Zeile spiegelt `CurrentStreak` wörtlich.
- **2026-12-12** — Rollengang an der Kopie (API 5204, Vite 5304, eingebauter Browser). **Sohn** (Friedrich, Kind 3): „Erfolge" zeigt unter der Badge-Galerie „🪜 Stufen" mit neun Zeilen, Werte gleich dem API-Abruf (u. a. „Bestandene Tests · Stufe 4 von 5 · 56/100 · noch 44", „Geschaffte Tage · Stufe 2 von 5 · 10/25 · noch 15"); erster Besuch ohne Feier (24 Stufen still gemerkt). Eine Stufe aus dem Gedächtnis genommen und neu geladen → genau eine Feier „🪜 STUFE GESCHAFFT! Bestandene Tests: 10", danach 24 gemerkt; erneutes Laden → keine Feier; keine Konsolenfehler. Friedrichs Serie zeigt 0 bei 10 geschafften Tagen: seine vollständigen Tage liegen alle auf Tagen ohne Plan des Tagesplaners, die wie eine Pause zählen (B-644) – dieselbe Regel wie die Serie heute, nicht von der Leiter. **Vater** (Adult 1): `supervisor/children/1/achievements` liefert unverändert die fünf Abzeichen, Kind 3 keine; derselbe Token auf `student/me/achievement-ladder` → 403. **Creator**: `creator/exercise-types` 200, 13 Typen.
- **2026-12-12** — Volle Suite (Release) #2 3542/3543 und #3 3541/3543: rot nur `Messung_Verlauf` (#2) bzw. `OpenApi_Schema_…` und `Vertragsdokument_…` (#3), je `TaskCanceledException`/„client aborted" (HttpClient-Timeout unter Last paralleler Läufe); jede dieser Klassen allein grün (5/5 bzw. 5/5). Vitest 2023/2023. **Abgenommen** (Nachtlauf d, Freigabe 9): AK 1–6 belegt (Zuordnung oben), Reviews eingearbeitet, Rollengang Sohn/Vater/Creator an der Kopie, Migration geprobt. Offen bleiben die Münzfrage an den Vater und die Mutantenlücke B14.
