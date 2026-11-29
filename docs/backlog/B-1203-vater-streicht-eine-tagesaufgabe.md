---
tags: [typ/story, status/geschaetzt, bereich/lehrplan, bereich/training, bereich/auswertung, rolle/supervisor]
aliases: [Tagesaufgabe streichen, Notbremse des Vaters, Eingriff Streichen]
status: geschaetzt
prio: P1
art: Wunsch
groesse: M
wo: beides
migration: ja
vertragsbruch: nein
quelle: B-738
grund: ""
ersetzt_durch: []
---

# B-1203 · Der Vater streicht eine nicht begonnene Tagesaufgabe

Erste Teilstory aus der Teilung von [B-738](B-738-eingriffe-bonus-und-sohn-begruendung.md) (Nachtlauf A, 2026-11-29). Der scharfe Planer
bekommt seine menschliche Notbremse: Der Vater streicht eine Aufgabe des heutigen Plans, die das Kind noch nicht begonnen hat. Der Eingriff
steht an der Aufgabe und in der Auswertung des Tages. Das Hinzufügen ist [B-1204](B-1204-vater-legt-eine-tagesaufgabe-dazu.md).

## User Story

Als *Vater* möchte ich eine Aufgabe, die mein Kind heute noch nicht angefangen hat, streichen können und später sehen, dass ich eingegriffen
habe, damit der Planer eine menschliche Grenze hat und seine Auswertung ehrlich bleibt.

## Ist-Stand am Code

Gemessen am 2026-11-29 auf `claude/2026-11-29-a-d027e9` (nach B-737). Pfade relativ zu `backend/Pugling.Api/`.

- `DailyTask` (`Models/DailyPlanEntities.cs`) hat weder Herkunft noch Streichzeit. Die Annahme in B-738, beides käme aus B-734, trifft
  nicht zu.
- Die Aufgaben eines Tages liest jede Pflicht-Regel über **eine** Senke: `DutyCalendar` (`ChildDutyDays.TaskPositionsOn`). Darüber laufen
  Tagessicht, Serie, Truhe, Zielpunkte und die Pflichtzählung der Auswertung (`DailyEvaluationService.AddDutiesAsync` über
  `ComputeDayAsync`). Weitere Leser der Aufgaben-Zeilen: die Dosis (`PositionPlayService`), der Stempel `DoneAt` und die Abrechnung des
  Aufgaben-Malus (`PositionProgressService`), „gestern offen“ im Planer (`DailyPlanner`) und die Vater-Liste
  (`ChildDailyPlansController`).
- `DailyTaskResponse` trägt keine Id der Aufgabe. Ein Endpunkt, der eine Aufgabe streicht, gibt es nicht.

## Entscheidungen (geerbt aus B-738 / B-644)

1. **Der Vater kann einzelne Aufgaben streichen, auch nachdem das Kind den Plan sieht; jeder Eingriff wird vermerkt** (B-644 Entscheidung 7,
   Vater).
2. **Eine Aufgabe ist begonnen, sobald es zu ihr heute eine Antwort oder Sitzung des Kindes gibt; begonnene Aufgaben sind nicht streichbar**
   (Entscheidung 20, stellvertretend, unbestätigt).
3. **Streichen ist Notbremse, keine Tagesmenge** (Entscheidung 22).
4. **Der Vater kann durch Streichen den Boden unterlaufen** (Entscheidung 7, Kosten): bewusste Ausnahme, kein Fehler.

### Schätz-Annahmen (stellvertretend, unbestätigt)

1. **Gestrichen wird nur im heutigen Plan.** „Begonnen“ ist an „heute“ gebunden (Entscheidung 2); eine Aufgabe eines vergangenen Tages zu
   streichen, nähme rückwirkend Malus zurück (B-738 AK 5 verbietet das). Ein anderer Tag: `409 task_not_today`.
2. **Der Vermerk ist `DailyTask.StruckAt` (Zeitpunkt), die Zeile bleibt.** Eine gestrichene Aufgabe zählt nirgends mehr als Pflicht: die
   Senke `DutyCalendar` und jeder andere Leser der Aufgaben-Zeilen lassen sie aus. Verworfen: die Zeile löschen (der Vermerk ginge verloren).
3. **Auswertungs-Zähler je Fach-Zeile:** `DailyEvaluation.TasksPlanned` (Aufgaben des Planers) und `TasksStruck` (davon gestrichen), beide
   nullable – Bestandszeilen bleiben leer (B-738 AK 9). „Vom Vater hinzugefügt“ kommt mit B-1204.
4. **„Begonnen“** heißt: heute eine `ItemReviewEvent`-Zeile, eine `PracticeSession` oder ein `TestAttempt` an der Position der Aufgabe,
   oder ihr Ziel ist schon erfüllt (`DoneAt`). Prüfung und Streichen laufen in **einer** Transaktion; der Verlierer bekommt `409 task_started`.
5. **Die Vater-Liste zeigt je Aufgabe Id, Streichzeit und „begonnen“** (additiv in `DailyTaskResponse`), damit die Maske eine begonnene
   Aufgabe nicht als streichbar anbietet.

## Akzeptanzkriterien

1. `DELETE supervisor/children/{childId}/daily-tasks/{taskId}` streicht eine **nicht begonnene** Aufgabe des heutigen Plans; eine begonnene
   liefert `409 task_started`, eine eines anderen Tages `409 task_not_today`, eine schon gestrichene `409 task_struck`. *Rot, wenn* das
   Streichen einer begonnenen Aufgabe gelingt.
2. Eine gestrichene Aufgabe schuldet nichts: Tagessicht, Serie, Truhe und Malus-Abrechnung lesen sie nicht mehr als Pflicht. *Rot, wenn* eine
   gestrichene Aufgabe den Tag offen hält oder Malus kostet.
3. Die Auswertung des Tages zählt je Fach die geplanten und die gestrichenen Aufgaben, und das Vater-Web zeigt den Vermerk an der Aufgabe.
   *Rot, wenn* ein Eingriff ohne Vermerk bleibt.
4. Der Endpunkt verlangt Supervisor-Claim und Eigentum: ein Konto nur mit Creator-Profil `403`, ein fremder Vater `404`, eine Aufgabe
   eines anderen Kindes `404`. *Rot, wenn* ein Gate fehlt.
5. Streichen ändert keine gebuchten Münzen und keinen gebuchten Malus. *Rot, wenn* ein Streichen eine Buchung verändert.
6. Das Vater-Web bietet „Streichen“ nur an heutigen, nicht begonnenen, nicht gestrichenen Aufgaben an, mit Rückfrage, und liest das Ergebnis
   vom Server zurück. *Rot, wenn* die Maske eine begonnene Aufgabe als streichbar anbietet.
7. Die Migration lässt `DailyTask` und `DailyEvaluation` mit allen Zeilen bestehen (neue Spalten leer). *Rot, wenn* Zeilen verloren gehen.

## Schätzung

**Größe: M** — ein Schreib-Endpunkt mit der Begonnen-Regel in einer Transaktion, ein Filter an der Senke und fünf weiteren Lesern, zwei
Zähler, eine Spalte in der Vater-Tabelle.

- **`migration: ja`** — `DailyTask.StruckAt`, `DailyEvaluation.TasksPlanned`/`TasksStruck` (nullable).
- **`vertragsbruch: nein`** — neuer Endpunkt, additive Felder.
- **`wo: beides`** — Backend, dann die Tabelle im Vater-Web.

### Testweg

`TagesplanEingriffeTests` (Integration): Streichen unbegonnen, begonnen (Antwort, Sitzung, Test, Ziel erfüllt) `409`, anderer Tag `409`,
zweimal `409`, Gates; gestrichene Aufgabe schuldet nichts (Tagessicht, Serie, Malus); Zähler in der Auswertung. Migrationstest per Roh-SQL.
Vitest für die Maske.

## Verlauf

- **2026-11-29** — angelegt durch Teilung von B-738 (Nachtlauf A) und `geschaetzt` mit den geerbten Entscheidungen und den Schätz-Annahmen
  oben, nach Muster der Teilung von B-736.
