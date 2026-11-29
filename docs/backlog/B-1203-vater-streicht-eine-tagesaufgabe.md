---
tags: [typ/story, status/in-arbeit, bereich/lehrplan, bereich/training, bereich/auswertung, rolle/supervisor]
aliases: [Tagesaufgabe streichen, Notbremse des Vaters, Eingriff Streichen]
status: in-arbeit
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
- **2026-11-29** — Nachtlauf A, Sprint A2: **gebaut, nicht abgenommen**. Migration `20261129205859_TagesaufgabeGestrichen`
  (`DailyTask.StruckAt`, `DailyEvaluation.TasksPlanned`/`TasksStruck`, alle nullable). Eingebaut:
  - `DailyTaskStrikeService` und `DELETE supervisor/children/{childId}/daily-tasks/{taskId}` mit den Codes `task_started`,
    `task_not_today`, `task_not_enforced` und `task_struck`.
  - Filter an der Senke `DutyCalendar` sowie an Dosis, `DoneAt`-Stempel, Aufgaben-Malus und „gestern offen“.
  - Zähler in der Tagesauswertung; Spalten „Eingriff“ (Tagesplan) und „Tagesplan“ (Verlauf) im Vater-Web.
  - Tests: `TagesplanEingriffeTests` 11/11, Vitest grün. Suite (Release) **2833/2833 grün**.
- **2026-11-29** — Review `pugling-reviewer`: 0 🔴; zwei 🟡 behoben und getestet.
  - Die Test-Vorschau des Vaters (`BySupervisor`, Test-Antworten) zählte als „begonnen“ → ausgenommen.
  - Streichen im Schattenplan ging beim Umschalten spurlos verloren → nur im scharfen Plan (`task_not_enforced`).
  - Festgehalten: Eine Übungssitzung des Vaters zählt als begonnen; sie ist ein Nachtrag und trägt keinen Akteur.
- **2026-11-29** — Review `frontend-reviewer`: 0 🔴, vier 🟡. Damit überschreitet der Fünfer-Zähler des Sprints die Grenze. Nach
  Freigabe 3 **endet der Lauf**; diese Funde sind **offen** und vor der Abnahme zu beheben:
  1. Nach einer `409` liest die Tagesplan-Liste nicht neu, der Knopf „Streichen“ bleibt stehen (`Tagesplaene.tsx`, `if (ok) plans.reload()`
     → immer neu lesen; dazu ein Test mit scheiterndem `strikeDailyTask`).
  2. Der Knopf heißt in jeder Zeile „Streichen“. Gebraucht wird `aria-label` „„<Übung>“ streichen“; die Tests sollen danach per Rolle
     und Name wählen.
  3. „von dir gestrichen“ kann falsch sein, wenn ein zweiter Betreuer gestrichen hat; der Server speichert keinen Akteur. Neutral
     formulieren („gestrichen am …“, „… 1 gestrichen“) und `VaterAuswertung.test.tsx`/`Tagesplaene.test.tsx` anpassen.
  4. Der Vitest-Fall trennt Id und Rang nicht (`aufgabe(id)` setzt `order: id`). Eine Verwechslung `task.order`/`task.id` bliebe grün.
  - 🟢, ohne Zählung: der Fokus nach dem Streichen; die Meldung steht über allen Plänen.
- **Noch offen für die Abnahme:**
  - Mutanten-Probe nach den Fixes. Ungemessen bleibt der Dosis-Filter (`PositionPlayService.EnforcedTaskNewWordsAsync`), kein Test
    macht ihn rot. Der Filter im `DoneAt`-Stempel ist nicht beobachtbar.
  - Migrationsprobe an einer Kopie der echten DB.
  - Rollengang Vater (Kopie/E2E).
- **2026-11-29** — Merge `merge-1129`: `frontend-reviewer` bestätigte die vier offenen Funde. Behoben in `7f45504c`: Neu-Lesen auch nach Ablehnung, Knopfname je Zeile, Test trennt Rang und Id (rote Proben je am erwarteten Test). Der Vermerk „von dir gestrichen“ ist eine Entscheidung → [B-1240](B-1240-gestrichen-von-dir-bei-mehreren-betreuern.md). Migration `TagesaufgabeGestrichen` (neu erzeugt als `20261129214700`, hinter `SchulZugang`) an einer Kopie der echten DB geprobt. Weiter offen: Mutanten-Probe, Rollengang.
