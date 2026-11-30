---
tags: [typ/story, status/abgenommen, bereich/auswertung, bereich/gamification, rolle/supervisor]
aliases: [Malus ruht, Plan nie geöffnet in der Auswertung]
status: abgenommen
prio: P1
art: Wunsch
groesse: "S"
wo: "beides"
migration: "nein"
vertragsbruch: "nein"
quelle: "[PM-Sitzung 2026-11-30, Runde 3](../pm-sitzung-2026-11-30.md) – Rollengang an der DB-Kopie"
unverifiziert: false
grund: ""
ersetzt_durch: []
entgangen_bei: []
nachgeschaut: ""
wartet_auf: ""
---

# B-1247 · Die Auswertung sagt, wenn eine verpasste Pflicht keinen Malus kostet, weil der Plan nie geöffnet wurde

An der Kopie der echten DB (2026-11-30): Friedrich hat seinen Mathe-Plan 19 seit dem Start am 19.11. nie geöffnet. Die
Tagespflicht der Position 211 (20 Münzen Malus, Pflicht seit 25.11.) ist an jedem Werktag verpasst, gebucht wurde nie ein
Malus. Die Auswertung des Vaters zeigt für Mathe trotzdem jeden Tag „❌ verpasst 1" – genau wie für Englisch, wo der
Malus wirklich abgeht. Der Vater glaubt, Friedrich zahle.

## User Story

Als *Vater* möchte ich in der Auswertung sehen, dass eine verpasste Pflicht keinen Malus gekostet hat, weil das Kind den
Plan bis dahin nie geöffnet hat, damit ich nicht auf einen Druck vertraue, der nicht wirkt, und selbst eingreifen kann.

## Ist-Stand am Code

- Der Malus beginnt mit dem ersten Spielen im Plan: `PositionProgressService.SettleClosedPeriodsAsync` überspringt einen
  Plan ohne ersten Spieltag (`if (!firstPlayDays.TryGetValue(plan.Id, out var firstPlay)) continue;`) und beginnt das
  Fenster sonst bei `max(firstDue, firstPlay, lookbackFloor)`. Erster Spieltag = früheste Einführung eines Items oder
  frühester eigener Test (`FirstPlayDaysAsync`, Tests des Betreuers zählen nicht).
- Entschieden in [B-535](B-535-belohnungen-erreichen-friedrich-nicht.md) Entscheidung 3, Kosten dort: „Ein Kind, das den
  Plan nie öffnet, bekommt nie Malus; das sieht der Vater nur an der Auswertung". Bestätigt in
  [B-1024](B-1024-drohung-vor-dem-ersten-spiel.md) (verworfen, 2026-11-26: die Drohung bleibt).
- Die Auswertung zählt Pflichten unabhängig davon: `DailyEvaluationService.AddDutiesAsync` addiert je Fach die
  geschuldeten Tagesziele als `DutiesMet`/`DutiesMissed`; `ListAsync` gibt gespeicherte Tage plus die heutige Live-Zeile aus.
- Die Oberfläche: `VaterAuswertung.tsx:168-170` schreibt `❌ verpasst n` (bzw. `offen n` für heute) ohne jeden Hinweis.
- Seit [B-539](B-539-ein-aktiver-plan-je-fach.md) ist ein aktiver Plan ein ganzes Fach – nie öffnen heißt, das Fach kostet nichts.

## Die echte Lücke

Nicht die Regel (entschieden), sondern dass die Auswertung ihre Kosten verschweigt: dieselbe Zelle steht für „hat 20
gekostet" und „hat nichts gekostet".

## Entscheidungen

1. **Sichtbar machen, Regel bleibt** (Nutzer, 2026-11-30, im Dialog). Begründung: B-535 E3 und B-1024 sind entschieden;
   es fehlt nur die Sicht. Kosten: Friedrichs Mathe bleibt bis zum ersten Öffnen malusfrei.
2. **Nur die Auswertung** (Nutzer, 2026-11-30). Nicht Plan-Detail, nicht Tagesübersicht. Kosten: wer nur die
   Tagesübersicht liest, sieht es nicht.
3. **Zur Lesezeit berechnet, nicht gespeichert** (PM). Der Zustand hängt am ersten Spieltag, den dieselbe Abfrage wie die
   Abrechnung liefert (`FirstPlayDaysAsync`) – so kann die Anzeige der Abrechnung nicht widersprechen. Keine Migration;
   gespeicherte Tage bleiben unverändert. Kosten: eine Abfrage mehr je Lesen.
4. **Fachgenau, wie die Pflichtzählung** (PM). Eine Zeile gilt als „Malus ruht", wenn sie verpasste Pflichten trägt und
   jeder Plan, den `AddDutiesAsync` für dieses Fach und diesen Tag liest (aktiv, Laufzeit deckt den Tag), am Tag noch
   nicht gespielt war (kein erster Spieltag oder einer nach dem Tag). Am ersten Spieltag selbst greift der Malus – dort
   ruht nichts. Kosten: Andere Malus-Ausnahmen (Einführungstag, B-432) bleiben ungezeigt.

## Akzeptanzkriterien

1. `GET supervisor/children/{id}/evaluations` liefert je Zeile additiv `penaltyDormant` (bool). *Rot, wenn* eine Zeile
   eines nie gespielten Plans mit verpasster Pflicht `false` trägt, oder eine Zeile eines gespielten Plans `true`.
2. Grenze erster Spieltag: ein Tag vor dem ersten Spieltag ruht, der erste Spieltag selbst nicht. *Rot, wenn* `<` und
   `<=` vertauscht sind.
3. Eine Zeile ohne verpasste Pflicht trägt `false`, auch für einen nie gespielten Plan. Die heutige Live-Zeile folgt
   derselben Regel.
4. Ein Test des Betreuers macht den Plan nicht „gespielt" (wie die Abrechnung).
5. Die Vater-Auswertung zeigt an einer solchen Zelle „Malus ruht" und erklärt einmal unter der Tabelle, warum (bis dahin
   nichts selbst geübt, Malus erst ab dem Tag des ersten eigenen Übens – „geöffnet" wäre falsch: eine Runde ohne Antwort
   startet die Uhr nicht).
6. (Review) Nie „ruhend", wo die Abrechnung doch bucht oder nie buchen würde: an einem Planer-Tag (Aufgaben-Malus ohne
   Erstspiel-Schranke, B-1037), für einen Plan, den die Abrechnung an dem Tag nicht liest (`PlanDueForPeriod`, z. B. nach
   Planwechsel mit früherem Start), und für einen Plan ohne Pflicht mit Malus.

## Schätzung

**Größe: S**, `migration: nein`, `vertragsbruch: nein` (additives Feld), `wo: beides`.

**Risiken:** Die Planauswahl weicht von `AddDutiesAsync` ab → Anzeige und Zählung sprechen über verschiedene Pläne. Darum
teilen beide eine Auswahl-Hilfe.

**Angriffsplan:** (1) `FirstPlayDaysAsync` in `PositionProgressService` öffentlich machen. (2) In `DailyEvaluationService`
eine gemeinsame Abfrage „laufende Pläne eines Tages" für `AddDutiesAsync` und `ListAsync`; `ListAsync` setzt das Feld
nach dem Mappen. (3) Vertrag `DailyEvaluationResponse` additiv. (4) Frontend-Typ, Zelle und Hinweis in
`VaterAuswertung.tsx`.

**Testweg:** Integrationstest in `Pugling.Api.Tests` neben den Auswertungs-Tests (nie gespielt / gespielt / Grenztag /
Test des Betreuers / heute), Vitest für die Zelle, Mutantenprobe, Rollengang an der DB-Kopie (Friedrichs Mathe).

## Verlauf

- **2026-11-30** — angelegt aus dem Rollengang (Runde 3), im Dialog entschieden (E1, E2), `geschaetzt`.
- **2026-11-30** — gebaut, `in-arbeit`. Backend: `PositionProgressService.FirstPlayDaysAsync` öffentlich (dieselbe Abfrage wie die
  Abrechnung); `DailyEvaluationService.MarkDormantPenaltiesAsync` setzt das Feld zur Lesezeit; `ActivePlansAsync` + `RunsOn` sind
  die eine Planauswahl für Zählung (`AddDutiesAsync`) und Markierung. Vertrag `DailyEvaluationResponse.PenaltyDormant` additiv,
  `docs/openapi/v1.json` neu geschrieben. Frontend: `pflichtText` + Hinweis unter dem Verlauf in `VaterAuswertung.tsx`.
- AK 1, nie gespielt → `true` an Do/Fr → `TagesauswertungTests.Nie_gespielter_Plan_…`, M6 → rot.
- AK 1, gespielt → `false` → `Gespielter_Plan_hat_keinen_ruhenden_Malus`, M4 → rot.
- AK 1, Fachfilter (gespielter Plan mit Malus, Fach `null`, daneben) → `Nie_gespielter_Plan_…`, M5 → rot.
- AK 2, Grenze erster Spieltag → `Erster_Spieltag_selbst_kostet_den_Malus`, M3 (`<=`) → rot.
- AK 3, Zeile ohne verpasste Pflicht (Sonntag) → `Nie_gespielter_Plan_…`, M1 → rot; Live-Zeile → dort, M2 → rot.
- AK 4, Test des Betreuers → `Test_des_Betreuers_weckt_…`, M7 → rot.
- AK 5, Zelle → `VaterAuswertung.test.tsx` (`pflichtText`), M9 → rot. Der Hinweis-Absatz: kein Komponententest, Rollengang.
- AK 6, Planer-Tag → `Planer_Tag_hat_keinen_ruhenden_Malus`, M10 → rot; Planwechsel → `Planwechsel_weckt_…`, M11 → rot;
  Plan ohne Malus → `Plan_ohne_Malus_…`, M12 (Filter weg) und M8 (`charged.Count > 0` weg) → rot.
- **Review** (`pugling-reviewer`, `frontend-reviewer`): ein Korrektheitsfund beider – an einem Planer-Tag sagte die Zeile
  „ruht", obwohl `AddMissedTaskPenaltiesAsync` ohne Erstspiel-Schranke bucht. Dazu: Planregel ohne `ActivatedAt`, Plan ohne
  Malus-Pflicht, Wortlaut „geöffnet". Alle eingearbeitet als AK 6 (Tests `Planer_Tag_…`, `Planwechsel_…`, `Plan_ohne_Malus_…`)
  und AK 5. Bewusst nicht gezeigt (E4): Einführungstag (B-432), 14-Tage-Rückblick der Abrechnung gegen 28 Tage Auswertung,
  ausgeschaltete Pläne – alle irren zur sicheren Seite („verpasst" ohne Zusatz).
- **Mutantenprobe** (`.claude/scripts/mutant-probe.py`, nach dem letzten Edit; ein erster Lauf zeigte M5 grün – der Fachfilter war im Test nicht getragen, Test korrigiert –, und M8 rot statt äquivalent):

  Gemessen an `4431ae17 + Arbeitsbaum geändert`, 2026-11-30 16:31.

  | Mutante | Stelle | erwartet | gemessen | Anmerkung |
  |---|---|---|---|---|
  | M1 Zeile ohne verpasste Pflicht | backend/Pugling.Api/Services/Supervisor/DailyEvaluationService.cs:347 | red | red |  |
  | M2 Live-Zeile übersprungen | backend/Pugling.Api/Services/Supervisor/DailyEvaluationService.cs:347 | red | red |  |
  | M3 Grenze erster Spieltag inklusiv | backend/Pugling.Api/Services/Supervisor/DailyEvaluationService.cs:354 | red | red |  |
  | M4 erster Spieltag ignoriert | backend/Pugling.Api/Services/Supervisor/DailyEvaluationService.cs:354 | red | red |  |
  | M5 Fach nicht gefiltert | backend/Pugling.Api/Services/Supervisor/DailyEvaluationService.cs:352 | red | red |  |
  | M6 Markierung nicht aufgerufen | backend/Pugling.Api/Services/Supervisor/DailyEvaluationService.cs:156 | red | red |  |
  | M7 Betreuer-Test zählt als Spielen | backend/Pugling.Api/Services/Shared/PositionProgressService.cs:1141 | red | red |  |
  | M8 kein Plan mit Malus heißt ruhend | backend/Pugling.Api/Services/Supervisor/DailyEvaluationService.cs:354 | red | red |  |
  | M10 Planer-Tag nicht ausgenommen | backend/Pugling.Api/Services/Supervisor/DailyEvaluationService.cs:351 | red | red |  |
  | M11 Planregel nur nach Datum | backend/Pugling.Api/Services/Supervisor/DailyEvaluationService.cs:353 | red | red |  |
  | M12 Malus-Position nicht verlangt | backend/Pugling.Api/Services/Supervisor/DailyEvaluationService.cs:344 | red | red |  |
  | M9 Zelle ohne Malus-ruht | frontend/src/vater/VaterAuswertung.tsx:133 | red | red |  |

  Grundlinie nach dem Zurückspielen: green.
- **Suiten:** `dotnet test Pugling.sln -c Release` 2991/2991, Vitest 1600/1600 (142 Dateien), `tsc -b` ohne Fehler,
  `dotnet format --verify-no-changes` für die vier C#-Dateien sauber.
- **Rollengang** (Vater, an der DB-Kopie, Server nach dem letzten Edit gestartet, Oberfläche `kopie-web` :5197): Friedrichs
  Auswertung zeigt Mathe am 25.–28.11. „❌ verpasst 1 · Malus ruht" und heute „offen 1 · Malus ruht", Englisch dieselben Tage
  „❌ verpasst 2" ohne Zusatz; der Hinweis steht unter der Tabelle; keine Konsolenfehler. Gegen das Ledger der Kopie geprüft:
  Mathe (Plan 19) hat keine einzige `PositionGoalPenalty`, Englisch (133/134) je Tag zwei. Theodor: Latein (Plan 14, erstes
  Üben 21.11.) ruht am 19./20.11., ab 23.11. gebucht und nicht markiert – stimmt mit dem Ledger.
- 2026-11-30 · in-arbeit → abgenommen ([Protokoll](../pm-sitzung-2026-11-30.md)), Commit siehe `git log --grep B-1247`.
