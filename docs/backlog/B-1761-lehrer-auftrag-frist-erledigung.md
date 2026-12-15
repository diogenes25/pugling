---
tags: [typ/story, status/abgenommen, bereich/training, bereich/backend, rolle/creator, rolle/supervisor]
aliases: [Lehrer-Auftrag, Auftrag mit Frist, Erledigungssicht]
status: abgenommen
prio: P3
art: Wunsch
groesse: ""
wo: ""
migration: "LehrerAuftrag"
vertragsbruch: ""
quelle: B-09
grund: ""
ersetzt_durch: []
---

# B-1761 · Lehrer erteilt der Klasse einen Auftrag mit Frist und sieht, wer ihn erledigt hat

Teil (b) der Teilung von [B-09](B-09-lehrer-hausaufgaben.md) (beschlossen 2026-11-05, vollzogen 2026-12-12): der
Auftrag (Fach/Unit + Frist), seine Materialisierung als punktfreie Positionen im aktiven Plan jedes Mitglieds und
die schmale Erledigungssicht des Lehrers. Setzt [B-1760](B-1760-lehrer-klasse-beitritt-auth-wand.md) (Klasse und
Mitgliedschaft) voraus.

## User Story

Als **Lehrer** möchte ich meiner Klasse einen Auftrag zu einem Fach und einer Unit mit Frist geben, dessen Übungen je
Kind nach dessen Interessen gewählt werden, und je Kind sehen, ob er rechtzeitig erledigt ist, damit jedes Kind sein
eigenes Set bekommt und ich die Erledigung prüfen kann – ohne in einen Plan des Kindes zu schreiben und ohne Punkte
oder Malus auszulösen.

## Ist-Stand am Code

(Nachgeprüft am 2026-12-12 im Worktree der Spur d.)

- Je Kind und **Fach** ist höchstens ein Plan aktiv (B-539): `StudyPlansController.cs:167` deaktiviert beim
  Aktivieren die anderen Pläne desselben Fachs (`backend/Pugling.Api/Controllers/Supervisor/StudyPlansController.cs`).
- Kapitel gibt es seit B-106 nicht mehr; der Katalog filtert über `subjectId`/`seriesUnitId`.
- Interessen-Passung ist gebaut (B-46): `ExerciseInterestLink` (`backend/Pugling.Api/Models/LearnEntities.cs:175`,
  `Models/InterestEntities.cs:62`).
- `Objective.DueDate` existiert (`backend/Pugling.Api/Models/ObjectiveEntities.cs:31`), wird nach der Entscheidung vom
  2026-11-05 für diesen Auftrag **nicht** benutzt.
- Ein **Auftrag** mit Frist, seine Materialisierung und eine Erledigungssicht: nicht vorhanden.
- Nachbar mit ähnlichem Namen: `Homework` (B-760) ist eine **vom Supervisor** gesetzte Schul-Hausaufgabe mit Foto-Abgabe
  und Malus (`backend/Pugling.Api/Models/HomeworkEntities.cs:9`) – nicht dasselbe wie der Lehrer-Auftrag.

## Die echte Lücke

Ein Auftragsobjekt mit Urheber und Frist, das je Mitglied punktfreie Positionen im passenden aktiven Plan
materialisiert, und eine auf diesen Auftrag beschränkte Erledigungssicht.

## Entscheidungen

Übernommen aus B-09, in der jüngsten Fassung:

1. **(Nutzer, 2026-10-23, G-7)** Der Auftrag landet **als Positionen mit Frist im aktiven Plan des Kindes**; die
   Invariante „ein aktiver Plan" bleibt unangetastet, der Vater sieht den Auftrag dort, wo er steuert. Kein eigener
   Hausaufgaben-Plan.
2. **(2026-11-05, 1)** Interessen-Passung sofort, deterministischer Rückfall über `ChildId`. (Ersetzt B-09 E11.)
3. **(2026-11-05, 2)** „Erledigt" heißt: jede materialisierte Position hat **vor der Frist** ihren Abschlusstest
   bestanden. `Objective.DueDate` wird nicht benutzt.
4. **(2026-11-05, 3)** Der Lehrer schreibt nie in einen Plan; nach dem Beitritt materialisiert der Server.
5. **(2026-11-05, 4)** Ohne aktiven Plan bleibt der Auftrag für dieses Kind „ausstehend"; kein automatischer Plan.
6. **(B-09, E4)** Die Frist sitzt am Auftrag, die Position bleibt ohne Taktung (keine neue `GoalCadence`).
7. **(B-09, E5)** Der Lehrer sieht je Kind nur erledigt/nicht erledigt samt Zeitpunkt, zu genau diesem Auftrag.
8. **(B-09, E7)** Der Supervisor darf eine materialisierte Position nachträglich bepunkten, der Lehrer nie.
9. **(B-09, E9)** Fristablauf setzt „überfällig", löst aber keinen Malus aus.
10. **(B-09, E12)** Kein Frontend in diesem Teil.

## Entscheidungen (Fortsetzung)

*Freigabe des Nutzers (Autonomer Modus) 2026-12-14, Entscheidung nach Empfehlung des Agenten.*

11. **Der Auftrag landet im aktiven, spielbaren Plan des Kindes im Fach des Auftrags** (Fach aus der Reihe der Unit). Begründung: seit B-539 hat ein Kind je Fach einen Plan – der des Auftrags-Fachs ist der einzige, den der Vater dort schon steuert. Kosten: ein Kind ohne spielbaren Plan im Fach bleibt „ausstehend" (Entscheidung 5), bis der Vater einen hat.
12. **Die materialisierte Position wird über eine Join-Tabelle `AssignmentPosition` (Auftrag, Kind, PlanPosition, unique) erkannt; `PlanPosition` bleibt unverändert.** Begründung: der Auftrag gehört dem Lehrer, die Position dem Plan des Vaters; eine Spalte an `PlanPosition` machte jede Plan-Abfrage zum Mitwisser. Kosten: ein Join mehr in der Erledigungssicht.
13. **Löscht der Vater die Position oder deaktiviert den Plan, zählt der Auftrag für das Kind als „ausstehend"; neu materialisiert wird beim Erteilen, beim Beitritt (B-1760) und auf Knopfdruck des Lehrers (`POST …/assignments/{id}/materialize`), nie von selbst im Hintergrund.** Begründung: kein Zeitgeber im Backend (B-739-Linie), jede Materialisierung ist idempotent über die Join-Tabelle. Kosten: ein Kind, das erst später einen Plan bekommt, erscheint beim Lehrer „ausstehend", bis der Lehrer neu anstößt.
14. **Je Kind werden bis zu 3 Übungen der Unit gewählt (Vorgabe 1), nach Zahl passender Interessen absteigend, bei Gleichstand nach einem festen Hash aus `ChildId` und `ExerciseId`.** Kosten: ein Kind ohne Interessen bekommt ein deterministisches, aber beliebiges Set.

## Offene Punkte

- **Welcher aktive Plan?** Entscheidung 1 spricht vom aktiven Plan des Kindes; seit B-539 kann ein Kind je Fach einen
  haben. Naheliegend ist der Plan des Auftrags-Fachs – das ist aber eine Lesart, keine Entscheidung.
- **Woran erkennt der Server eine materialisierte Position wieder?** B-09 E3 wollte `StudyPlan`/`PlanPosition`
  unverändert lassen und über `AssignmentCompletion.StudyPlanId` verweisen; mit Entscheidung 1 liegen die Positionen
  in einem fremden Plan, der Verweis muss also auf die Position zeigen (Spalte an `PlanPosition` oder eigene
  Join-Tabelle).
- **Was passiert, wenn der Vater eine materialisierte Position löscht oder der Plan deaktiviert wird?** Zählt der
  Auftrag dann als nicht erledigt, als ausstehend oder wird neu materialisiert?
- **Wann materialisiert der Server** für ein Kind, das erst nach dem Auftrag beitritt oder erst später einen aktiven
  Plan im Fach bekommt?
- **Freigabe:** wie bei [B-1760](B-1760-lehrer-klasse-beitritt-auth-wand.md) – die Freigabe vom 2026-11-05 steht in
  B-09; ob sie für diesen Teil gilt, entscheidet der Nutzer.

## Akzeptanzkriterien

Aus B-09 AK 3–5, an die Entscheidungen vom 2026-10-23 und 2026-11-05 angepasst (Entwurf, final mit `gegrillt`):

1. Der Lehrer erteilt der Klasse einen Auftrag aus **Fach/Unit + Frist** (`POST creator/classes/{id}/assignments`);
   für jedes Mitglied mit aktivem Plan im Fach entstehen Positionen in diesem Plan, ausgewählt nach Interessen, bei
   Gleichstand deterministisch über `ChildId`; zwei Kinder mit verschiedenen Interessen bekommen nachweisbar
   verschiedene Übungen.
2. Die Positionen buchen **keine** Punkte und **keinen** Malus.
3. Ein Mitglied ohne aktiven Plan im Fach steht als „ausstehend".
4. Der Lehrer sieht je Kind erledigt/nicht erledigt/überfällig samt Zeitpunkt
   (`GET creator/classes/{id}/assignments/{id}/completions`) – und nichts darüber hinaus.

## Verlauf

- **2026-12-12** — angelegt durch Teilung von [B-09](B-09-lehrer-hausaufgaben.md), Teil (b) (Nachtlauf d, Teilung
  beschlossen am 2026-11-05). Ist-Stand am Code nachgeprüft; Entscheidungen in der jüngsten Fassung übernommen (die
  Plan-Entscheidung des Nutzers vom 2026-10-23 ersetzt den eigenen Hausaufgaben-Plan aus B-09 AK 3; „Kapitel" heißt
  heute Unit). Vier offene Punkte benannt. Nichts gebaut.
- **2026-12-12** — nicht gegrillt; im Dialog zurückgestellt (P3, kein Lehrer-Konto wartet darauf, B-1761 trägt vier
  voneinander abhängige Punkte). Vorrang hatten B-1204 und B-1564.
- **2026-12-14** — Nachtlauf 2/D (Sonnet): gegrillt (Entscheidungen 11–14 nach Empfehlung, Freigabe des Nutzers, Autonomer Modus), **nicht gebaut**: B-1760 steht, aber die Materialisierung berührt `PlanPosition` (Punkte, Malus, Taktung, Frist ohne Pflicht) und braucht eine Join-Tabelle plus Migration – das war in dieser Nacht neben vier anderen Spuren nicht mehr sicher zu bauen und gehört in eine eigene Sitzung mit Plan-Kenntnis. Faktisch L; beim Schätzen nach dem Teilen-Mechanismus in (i) Auftrag + Join-Tabelle + Materialisierung, (ii) Erledigungssicht schneiden.
- **2026-12-14** — Nachtlauf 3/d: nachgeprüft, nicht gebaut (Freigabe des Nutzers (Autonomer Modus) 2026-12-14, Entscheidung nach Empfehlung des Agenten). Entscheidungen 11–14 gelten; die Materialisierung greift in `PlanPosition` ein (Punkte, Malus, Taktung) und braucht Join-Tabelle + Migration + Plan-Kenntnis – gehört in eine eigene Sitzung, beim Schätzen in (i) Auftrag + Join + Materialisierung und (ii) Erledigungssicht teilen. B-1762 hängt daran und bleibt `gegrillt`.
- **2026-12-15** — Nachtlauf Runde 4, Spur C (Sonnet): Freigabe des Nutzers (Autonomer Modus) 2026-12-14, Entscheidung nach Empfehlung des Agenten (Runde 4 am 2026-12-15 freigegeben). Entscheidungen 11–14 gelten. **Teil (i) gebaut** (f9982fdc): `TeacherAssignment` + `AssignmentPosition` (Join, `PlanPosition` unverändert), `AssignmentService` (Materialisierung idempotent, Auswahl nach Interessen/Hash, Satz 3), `ClassAssignmentsController` (`POST/GET creator/classes/{id}/assignments`, `POST …/{id}/materialize`, `GET …/{id}/completions`), Beitritts-Nachlauf in `ClassMembershipsController.Join`. Migration `LehrerAuftrag` (rein additiv: zwei neue Tabellen). Rote Probe: `all && DayOf<=DueDate` → `all` lässt 1 von 4 Tests fallen (erwartet „overdue", gemessen „done"). Tests `LehrerAuftragTests` (4) + `LehrerKlassenTests`/`SchemaGuardTests`/`ProblemTextGuardTests` grün (24). Wächter vorhergesagt und nachgezogen: `FullRunTouchedActions` 393→397 (+4 Routen), `SchemaGuardTests` +6 FK-Zeilen. **Bekannte Lücke zu AK 2:** `PointsGoalMet`, `NewContentPoints`, Combo-/Speed-Bonus und `PenaltyCoins` sind 0, aber die Wiederholungs-Basispunkte (`ScoringService.BasePoints`: `max(2, 8−box)`) buchen weiter – punktfrei ist die Position damit erst nach einem Schalter in `ScoringService` (siehe B-4500). **Teil (ii)** (Frontend/Lehrer-Oberfläche) nicht gebaut; Story bleibt `in-arbeit`, nicht abgenommen (kein Rollengang).
- **2026-12-15** — Teil (ii) gebaut (Freigabe des Nutzers (Autonomer Modus) 2026-12-14, Entscheidung nach Empfehlung des Agenten): `KlassenAuftraege.tsx` als zugeklapptes `<details>` je Klassenkarte (Fach, Lehrwerk, Unit, Frist, „Auftrag erteilen"; je Auftrag Zähler erledigt/offen/verpasst/ohne Plan, aufklappbare Erledigung je Alias, „Nachziehen" bei Kindern ohne Plan). Neue api-Methoden, Typen aus dem Vertrag (`docs/openapi/v1.json` nachgezogen – Teil (i) hatte es nicht mitgeschrieben). Test in `Klassen.test.tsx`, `tsc -b` und `lesefehler.test.ts` grün. **Nicht abgenommen:** kein Browser-Rollengang, AK 2 (punktfrei) weiter offen (B-4500).
- **2026-12-15** — Punktfrei (AK 2) geklärt und gebaut: `PositionPracticeController` bucht für eine Position in `AssignmentPosition` nichts (weder Wiederholungsbasis, Combo/Speed noch Claim oder Neu-Wort), Prüfung über die Join-Tabelle, keine neue Spalte. Test `LehrerAuftragPunktfreiTests` mit Kontrollposition (gewöhnlich zahlt 7, Auftrag 0); rote Probe: Prüfung auf `false` → „Expected 0, Actual 7". Mutantenprobe der Join-Tabelle: ohne den Idempotenz-Check (`AnyAsync`) fällt `Ohne_Plan_Ausstehend_Und_Materialize_Ist_Idempotent`. Migrationstest `LehrerAuftragMigrationTests` (eine Migration zurück und vor, Bestandsplan bleibt, Auftrag + Join speicherbar). **Rollengang im Browser** (Wegwerf-DB, API 55200, Vite 55201): Lehrerin legt Klasse an, erteilt über Fach → Lehrwerk → Unit + Frist einen Auftrag (0 Mitglieder), Vater tritt danach bei → Auftrag steht beim Kind, Anzeige „1 offen", Erledigung „Theo · offen · 0 / 3". Abgenommen; Sohn-/Vater-Sicht folgt in B-1762.
