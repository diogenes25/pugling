---
tags: [typ/story, status/abgenommen, bereich/tagesplaner]
aliases: [Mindestlernzeit, halbe Stunde Pflicht]
status: abgenommen
prio: P1
art: Wunsch
groesse: M
wo: "backend, frontend"
migration: ja
vertragsbruch: nein
quelle: "Sitzung 2026-12-16 (Vater, Handy-Test als Testjunge)"
unverifiziert: false
nachgeschaut: ""
grund: ""
ersetzt_durch: []
---

# B-5212 · Mindestlernzeit als tägliche Pflicht (Standard 30 Minuten)

## User Story

Als Vater möchte ich, dass jedes Kind täglich mindestens eine halbe Stunde in Pugling lernt, damit das Handy-Spielen nicht
mehr an der Schule vorbeigeht. Verpasst es die Zeit, kostet das Münzen wie ein verpasstes Tagesziel.

## Ist-Stand am Code

- Der Planer begrenzt nur Stückzahlen: `PlannerLimits(TasksMin, TasksMax, WordsMin, WordsMax)` in
  `Services/Supervisor/DailyPlanRules.cs:60`. Eine Zeit-Untergrenze gibt es nicht.
- Aktive Übungszeit wird schon gemessen: `PositionPracticeController.Heartbeat` addiert `ActiveSeconds` je `PracticeSession`,
  gedeckelt auf 120 s je Heartbeat (`PositionPracticeController.cs:32`, `:365`).
- Das Turmspiel zählt seine Spielzeit getrennt (`TowerGameService.PlayedSecondsAsync`/`LimitSecondsAsync`); das ist eine Obergrenze.
- `PlannerMode` steht je Kind standardmäßig auf `Off` (`Models/AdminEntities.cs:136`). Ohne `Enforced` gibt es weder Pflicht noch Malus.
- Abgerechnet wird lazy beim Login (`PositionProgressService.SettleClosedPeriodsAsync`), es gibt keinen Scheduler.

## Die echte Lücke

Die Pflicht kennt Aufgaben, aber keine Zeit. Ein Kind kann die Tagesziele mit wenigen Minuten erfüllen und danach
drei Stunden spielen. Es gibt weder Zeitkonto je Tag noch einen Malus dafür.

## Entscheidungen (Vater, 2026-12-16)

1. **Was zählt:** nur aktive Übungszeit in Pugling aus den Heartbeats, ohne Turmspiel, ohne Erklärtexte und Hausaufgaben-Foto.
   *Begründung:* messbar mit dem, was der Server schon clampt, und schwer zu umgehen. *Kosten:* Lesen von Stoffnotizen zählt nicht.
2. **Höhe:** 30 Minuten an allen 7 Tagen, je Kind einstellbar. *Begründung:* „jeden Tag", auch Wochenende und Ferien.
   *Kosten:* ein neues Feld je Kind (Migration), keine Wochentags-Tabelle.
3. **Folge einer verpassten Zeit:** Münz-Malus wie bei Tagesplan-Pflichten, abgerechnet lazy beim Login über den bestehenden Weg;
   Betrag je Kind einstellbar. *Begründung:* das Kernprinzip „verpasst kostet Münzen". *Kosten:* neuer Buchungsgrund im Ledger,
   Schuld erlaubt wie beim bestehenden Malus.
4. **Turmspiel bleibt immer frei,** keine Sperre bis zur erfüllten Zeit. *Begründung:* „Das Turmspiel muss immer funktionieren"
   ([B-5216](B-5216-turmspiel-immer-spielbar.md)). *Kosten:* Allein der Malus hält das Kind an der Pflicht.
5. **Freies Üben zählt mit** ([B-5215](B-5215-jederzeit-ein-fach-ueben.md)): jede aktive Übungszeit in Pugling.

## Zurückgestellt

- Zeitzählung offline: hängt an [B-5210](B-5210-turmspiel-offline-pakete-und-sync.md) (Heartbeats im Ausgangskorb).

## Akzeptanzkriterien

1. Pro Kind gibt es eine Mindestlernzeit je Tag (Standard 30 Min, per Supervisor-API einstellbar, 0 = aus).
2. Die Tageszeit ist die Summe von `ActiveSeconds` aller Übungs-Sitzungen des Lerntags (`LearningDay`); Turmzeit zählt nicht.
3. Das Kind sieht die Restzeit des Tages in Aufgabenliste und Startseite.
4. Ein Lerntag unter der Mindestzeit bucht beim nächsten Login einen Münz-Malus, idempotent je Kind und Tag.
5. Die Buchung bumpt `child.ConcurrencyStamp` (Wallet-Invariante).
6. Ein Integrationstest je Fall: Zeit erfüllt, Zeit verpasst, Turmzeit zählt nicht, zweite Abrechnung bucht nichts.

## Schätzung

**Größe M** (2–3 Arbeitstage): Backend allein, dazu eine Zeile Restzeit im Frontend.

- **Migration ja:** zwei Felder am `Child` (`DailyStudyMinutes`, `StudyTimePenaltyCoins`, Muster `HomeworkPenaltyCoins`) und eine
  Tabelle `StudyTimePenalty` mit Unique-Schlüssel `(ChildId, Day)` als Idempotenz, wie `HomeworkPenalty`. Schema-Tore G1–G9 brauchen
  je eine bewusste Zeile; Bestandszeilen bekommen den Standard per `UPDATE` in der Migration, kein DB-Default (G9).
- **Vertragsbruch nein:** neue Felder und ein neuer Lesewert (Tageszeit/Restzeit), alles additiv.

**Angriffsplan (Backend zuerst):**

1. Felder, Migration und `StudyTimePenalty`; Supervisor-API zum Einstellen (PATCH-Semantik, `ClearDailyStudyMinutes` falls null „aus" heißt).
2. `StudyTimeService`: Summe `ActiveSeconds` über die Übungs-Sitzungen des Lerntags; Abrechnung an denselben Nahtstellen wie
   `SettleClosedPeriodsAsync` (Login `AuthController.cs:90`, `MeController.cs:509`, `PlannerCutoffService.cs:51`).
3. Buchung als `PointKind.GoalPenalty`, `ConcurrencyStamp` bumpen, `DbUpdateException` wie `HomeworkService.SettleAsync` abfangen.
4. Restzeit in der Warteschlangen-Antwort und auf der Startseite.

**Risiken:**

- Es ist nicht belegt, welche Sitzungsarten `ActiveSeconds` tragen (Üben je Position ja; Mischrunde, Extra-Training, Aufwärmen
  nicht geprüft). Zählen sie nicht, verlieren Kinder Zeit, die sie gelernt haben. **Erster Schritt: je Sitzungsart prüfen.**
- Der Heartbeat kommt nur vom Frontend; ein Handy im Hintergrund schickt keinen. Gewollt (nur aktive Zeit), muss aber getestet sein.
- Rückwirkung: der erste Login nach Einführung darf nicht Tage davor abrechnen (Stichtag wie `DutySinceActivatedAt`).
- Malus allein hält die Kinder an der Pflicht (Turm bleibt frei, Entscheidung 4).

**Testweg:** Integrationstests in `Pugling.Api.Tests` je Fall (erfüllt, verpasst, Turmzeit zählt nicht, zweite Abrechnung bucht
nichts, Stichtag), Mutantenprobe auf Summe und Idempotenzschlüssel; danach `/smoke-test` für Login → Abrechnung. Migration vor dem
Heimnetz-Start an einer DB-Kopie proben.

## Umsetzung (Backend, 2026-12-16)

- **Wo:** `StudyTimeService` (Summe, Restzeit, lazy Abrechnung), Entität `StudyTimePenalty` (unique `(ChildId, Day)`), Felder
  `Child.DailyStudyMinutes` / `Child.StudyTimePenaltyCoins` (nullable = Serverstandard 30 Min / 5 Münzen, `Gamification:StudyTime`),
  Migration `StudyTimeMinimum`. Abgerechnet beim Login und beim Shop-Kauf, neben Pflicht- und Hausaufgaben-Malus.
- **Einstellen:** `PUT supervisor/children/{id}/study-time` ersetzt beide Werte als Ganzes (`null` = Standard, 0 Min = aus,
  0 Münzen = kostenlos); Lesen: `GET` am selben Pfad und `GET student/me/study-time`. Bewusst PUT statt PATCH: kein Clear-Schalter nötig.
- **Nicht aus der Story, aber so gebaut:** Gerechnet wird nur bei `PlannerMode == Enforced` und ab `PlannerSince` (der Tag der
  Umstellung zählt mit). Bis der Vater den Planer scharf stellt, kostet die Mindestzeit also nichts, und das Einschalten
  rechnet nie die Vergangenheit ab. Tage in einer Pause kosten nichts (wie bei der Hausaufgabe); Sonntag zählt mit (Entscheidung 2).
- **Risiko aus der Schätzung geklärt:** Es gibt genau eine Stelle, die Sitzungen anlegt (`PositionPracticeController`), und das
  Frontend schickt den Heartbeat aus `SohnPractice`; alle Sitzungsarten (Lern, Info, Frei) tragen also `ActiveSeconds`.
- **Probe:** 18 Tests, sieben Mutanten (Grenze, Pause, Stichtag, Wallet-Stempel, Kind-Filter, eigene Minuten, eigene Münzen) je von
  mindestens einem Test erkannt; Migration an einer Kopie der echten Sicherung geprobt (4 Kinder erhalten, FK-Prüfung leer).
- **Review (pugling-reviewer, kein Blocker):** Fund 1 behoben - der Heartbeat war nur je Schlag auf 120 s geklemmt, eine Schleife
  hätte die halbe Stunde in einer Sekunde gekauft. Jetzt gutgeschrieben wird höchstens die Echtzeit seit Rundenstart
  (`PositionPracticeController.Heartbeat`, ohne neue Spalte); sechs bestehende Tests, die Zeit ohne vergangene Zeit gutschrieben,
  datieren den Start jetzt mit `TestApi.BackdateSession` zurück. Fund 2 (Stellvertreter-Runden) war schon durch den globalen
  Query-Filter auf `PracticeSession` gedeckt, der Test hält das fest. Fund 3 (Tests) ergänzt: Shop-Kauf, Rollen, nur ein gesetzter Wert.
- **Bewusst offen:** Heartbeat auf eine bereits beendete Runde wird nicht abgelehnt (die Echtzeit-Grenze deckelt die Gutschrift
  auch dann nur grob, nämlich bis zum Zeitpunkt des Schlags); eine Runde über Mitternacht zählt ganz für ihren Starttag.
- **Frontend (Nachtlauf Spur C, 2026-12-16):** `MindestzeitKarte` (Restzeit über `student/me/study-time`, direkt über der
  Warteschlange der Startseite, mit und ohne Position) und `StudyTimeSection` im Reiter Einstellungen des Vater-Kindes. Die
  „Aufgabenliste“ aus AK 3 ist die Warteschlange der Startseite; eine eigene gibt es nicht. Bei Abruffehler und in der
  Vater-Vorschau „Ansicht als Kind“ (403) bleibt die Karte weg. Die Mindestzeit ist nur bei scharfem Planer ein Malus, die
  Karte nennt deshalb keine Münzen.
- **Belege:** Backend `StudyTimeTests` 23/23 grün (Release); Frontend vitest 2298 grün (201 Dateien, voller Lauf), danach
  `VaterKind.test.tsx` 12/12; Mutantenprobe je Test bestätigt (floor/round, 0 = aus, `met`, 0→null, Reset, Grenzen 600/1000);
  E2E `mindestlernzeit.spec.ts` grün auf Port 5203/5183 (Vater stellt 45 Min/3 Münzen ein → Kind liest „Noch 45 min üben“ →
  Vater stellt 0 ein → Kind sieht keine Karte); das ist der Rollengang Vater→Kind an der laufenden App. Reviewer:
  `pugling-reviewer` (Backend) und `frontend-reviewer` (kein Blocker, Kleinigkeiten behoben). Commits `48a4ab31` (Backend),
  `55ffb87a`, `49946380` (Frontend). **Nicht gelaufen:** die volle Backend-Suite in dieser Spur (Frontend-Commits berühren kein
  C#); sie läuft beim Merge des Koordinators.

## Verlauf

- **2026-12-16** — angelegt (Quelle: Handy-Test, Vater).
- **2026-12-16** — gegrillt (Entscheidungen 1–5).
- **2026-12-16** — geschätzt (M).
- **2026-12-16** — Backend gebaut (in-arbeit), Frontend und Rollengang offen.
- **2026-12-16** — Frontend gebaut, Rollengang per E2E, abgenommen (Nachtlauf Spur C).
