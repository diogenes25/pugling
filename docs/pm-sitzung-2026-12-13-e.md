---
tags: [typ/protokoll, bereich/pm, bereich/lehrplan]
---

# PM-Sitzung: Nachtlauf Spur e – Der Vater legt eine Tagesaufgabe dazu

**Datum:** 2026-12-12/13  ·  **Moderation:** PM (autonomer Nachtlauf, Spur e neben a–d und f)
**Teilnehmer:** Creator · Vater (Supervisor) · Sohn (~11, Student) · Entwickler
**Ziel:** genau eine Story, [B-1204](backlog/B-1204-vater-legt-eine-tagesaufgabe-dazu.md) (`geschaetzt`, M, `beides`, Migration ja).
**Branch:** `claude/nachtlauf-2026-12-13-e-105a70` (Worktree). Basis: der Worktree stand auf `1c6f01fe`; per
`git merge --ff-only main` auf `d9839bae` vorgespult (Hinweis von Spur c in den geteilten Notizen; erst dort steht B-1204
auf `geschaetzt`).

Rahmen: Freigaben 1–13 aus [docs/nachtlauf.md](nachtlauf.md). Nach Freigabe 8 ist B-1204 baubar, ihre Entscheidungen 1–9
stehen. Neue Story-Ids dieser Spur: B-1820 bis B-1829. Sprint-Nummer 250. Kopie-Server nur auf Port 5206.

## Sprint 250 — Ziel & Umfang

**Sprint-Ziel.** *Vater:* „Ich sehe heute Mittag, dass Englisch fehlt, lege die Position aus dem Tagesplan dazu und sehe vorher,
was sie verlangt – sie zählt wie jede andere Aufgabe, und ich sehe, dass ich sie dazugelegt habe.“ *Sohn:* „In meinem Tag steht
eine neue Aufgabe mit ‚Von Papa dazugelegt‘; sie zählt zur Pflicht wie die anderen.“
**Umfang:** B-1204 (eine Story).

**Entwickler-Brief.**

- **Modell/Migration:** `DailyTask.AddedByAdultId` (nullable, FK `Adult`, `SetNull`), Migration `VaterTagesaufgabe`; Altzeilen
  `NULL` = Planer-Aufgabe. Kein Unique-Index: der Doppeltipp wird wie beim Streichen über die Schreibsperre der Transaktion
  entschieden (erst schreiben, dann unter der Sperre prüfen) – kein Risiko, dass die Migration an Altzeilen scheitert.
- **Dosis:** `DailyPlanner.TodayCandidatesAsync` (schmaler Einstieg über dieselbe `CandidatesAsync`) + reine Regel
  `DailyPlanRules.AddedTask(candidate, budgetLeft, adultName)`: neue Wörter = min(`NewAvailable`, Rest), Stufe wie beim Planer,
  `null` ohne Wiederholungen und ohne neue Wörter.
- **Service:** `DailyTaskAddService` (Nachbar von `DailyTaskStrikeService`): `AddAsync` und `CandidatesAsync` (Vorschau).
- **Routen:** `POST supervisor/children/{childId}/daily-tasks` und `GET …/daily-tasks/candidates` in `ChildDailyTasksController`.
- **Vertrag:** `AddDailyTaskDto`, `DailyTaskCandidatesResponse`/`DailyTaskCandidateResponse`; `DailyTaskResponse` additiv um
  `AddedByAdultId`, `AddedByName`, `AddedByYou`. Neue Codes `task_exists_for_position`, `task_has_nothing_to_do`.
- **Client:** `AddDailyTaskAsync`, `ListDailyTaskCandidatesAsync`.
- **Frontend:** `vater/Tagesplaene.tsx` (Dazulegen im heutigen Plan, Auswahl mit Vorschau, Ausgrauen, Bestätigung ab 18 Uhr
  deutscher Zeit aus der Server-Antwort), `lib/api.ts`/`types.ts`. Kind-Sicht: der Name kommt über die vorhandene
  `TaskReason` (B-1206) – keine Kind-Datei nötig, im Rollengang zu belegen.

**Vorhergesagte Pflichtzeilen (Freigaben 12/13, ohne Zählung, wenn sie kippen):**

1. `SchemaGuardTests.cs:232` – Liste der Löschregeln bekommt `["DailyTask.AddedByAdultId"] = DeleteBehavior.SetNull`.
2. `EndpointCoverageGuard.cs:30` – `FullRunTouchedActions` 369 → **371** (zwei neue Routen).
3. `ConventionGuardTests.cs:415` – die Geheim-Typliste (Auswertung erreicht keinen Studenten) bekommt die neuen
   Vorschau-Typen; das ist eine gewollte Verschärfung, kein Kippen.
4. Vertrags-Schnappschuss: `frontend/src/lib/api-contract.gen.ts` (bzw. das Vertrags-Artefakt) wird neu erzeugt.

Bestandstests, die die gewollte Verhaltensänderung kippt: im Backend keine – `DailyTaskResponse` wird nirgends in Tests
positionell gebaut (gegrept), die Felder sind additiv.

*Nachtrag vor dem Frontend-Bau (nach dem Backend, vor jeder Frontend-Änderung):* `frontend/src/vater/Tagesplaene.test.tsx:28–31`
– die Fixture `plan.tasks[0]` ist ein `DailyPlan`-Literal; die drei neuen Pflichtfelder (`addedByAdultId`, `addedByName`,
`addedByYou`) machen sie für `tsc` unvollständig. Die Aufgaben der Streich-Fälle (`:204`) erben davon und brauchen nichts.

## Verlauf

### Bau (Backend → Client → Vater-Web)

- **Backend** (Commit `cd76bb48`): Migration `20261212152156_VaterTagesaufgabe` (nach `ProbeKlausur`), `DailyTask.AddedByAdultId`
  (nullable, FK `Adult`, `SetNull`); `DailyPlanRules.AddedTask` (neue Wörter = min(`NewAvailable`, Rest), `null` ohne beides);
  `DailyPlanner.TodayCandidatesAsync`; `DailyTaskAddService` (Vorschau + Anlegen: erst schreiben, dann unter der Schreibsperre
  prüfen – der Doppeltipp legt genau eine Zeile an, kein Unique-Index); `POST …/daily-tasks`, `GET …/daily-tasks/candidates`;
  Codes `task_exists_for_position`, `task_has_nothing_to_do`; `DailyTaskResponse` additiv um `addedByAdultId`, `addedByName`,
  `addedByYou`. Client: `AddDailyTaskAsync`, `ListDailyTaskCandidatesAsync`.
- **Vorhergesagte Pflichtzeilen** kippten genau wie angesagt (SchemaGuard, EndpointCoverage 369→371, ConventionGuard-Geheimliste,
  Vertrag neu erzeugt, `Tagesplaene.test.tsx`-Fixture) – ohne Zählung.
- **Vater-Web** (`vater/Tagesplaene.tsx`): „Eigene Aufgabe dazulegen“ nur am heutigen wirksamen Plan; Auswahl mit Dosis und Grund,
  gesperrte Positionen ausgegraut mit Grund; ab 18 Uhr deutscher Zeit (Server-Antwort `confirmLate`) Rückfrage mit Restzeit und
  Malus, vor `run`, aus frisch geladener Vorschau. Zeile trägt „von dir dazugelegt“ / „von ‹Name› dazugelegt“.
- **Kind-Sicht:** keine Kind-Datei angefasst – der Name kommt über den Grund der Aufgabe („Von ‹Name› dazugelegt; …“, B-1206).

### Rote Proben

Backend (Debug, `.claude/scripts/mutant-probe.py`, Filter `TagesaufgabeDazulegenTests`); Grundlinie nach dem Zurückspielen grün.
Jede Mutante fiel in dem Fall, für den sie gedacht war:

| # | Ort | Mutante | fällt in |
|---|---|---|---|
| M1 | `DailyPlanRules.cs:223` | Rest der Obergrenze ignoriert | `Neue_Woerter_nur_aus_dem_Rest…` |
| M2 | `DailyPlanRules.cs:224` | „nichts zu tun“ nie erkannt | `Neue_Woerter_nur_aus_dem_Rest…` |
| M3 | `DailyTaskAddService.cs:109` | auch die gestrichene Aufgabe sperrt | `Gueltige_Aufgabe_sperrt…` |
| M4 | `DailyTaskAddService.cs:109` | gültige Aufgabe sperrt nicht | `Gueltige_Aufgabe_sperrt…` |
| M5 | `DailyTaskAddService.cs:113` | Verbrauch zählt keine gültige Aufgabe | `Neue_Woerter_nur_aus_dem_Rest…` |
| M6 | `DailyTaskAddService.cs:114` | Aufgabe nicht ans Ende | `Vater_legt_Position_dazu…` |
| M7 | `DailyTaskAddService.cs:90` | dazulegender Erwachsener nicht gespeichert | `Vater_legt_Position_dazu…` |
| M8 | `DailyTaskAddService.cs:74` | Position eines inaktiven Plans angenommen | `Dazulegen_prueft…` |
| M9 | `DailyTaskAddService.cs:138` | Schattenplan nicht abgewiesen | `Dazulegen_prueft…` |
| M10 | `DailyTaskAddService.cs:55` | Vorschau graut nichts aus | `Vorschau_zeigt…` |
| M11 | `DailyTaskAddService.cs:63` | Spätwarnung verschoben | `Vorschau_zeigt…` |
| M12 | `ChildDailyPlansController.cs:85` | „von dir“ für jeden Leser | `Zweiter_Betreuer…` |
| M13 | `DailyPlanRules.cs:223` | (nach Review-Fund 4) ein neues Wort trotz erschöpfter Obergrenze, wenn Wiederholungen fällig | `Neue_Woerter_nur_aus_dem_Rest…` |

Frontend (Vitest, `Tagesplaene.test.tsx`), Grundlinien grün: F2 (Ausgrauen aus), F4 („von dir“ vertauscht), F5 (Auswahl nach dem
Dazulegen nicht neu geladen), F1b (Rückfrage ab 18 Uhr unterdrückt), F3b (Panel auch an einem anderen Tag), F6 (Auswahl hängt nicht
am Stand der Aufgaben), F7 (Rückfrage aus alten statt frischen Daten), F5b (wie F5 nach dem Umbau) – alle rot. F1/F3 in der ersten
Form kompilierten nicht und wurden als F1b/F3b neu geschrieben.

### Reviews und Zähler (Freigaben 3/10–13)

| Nr. | Fund | Quelle | Reparatur |
|---|---|---|---|
| 1 | Vorschau-Test erwartete deutsche Stunden, die Suite zählt UTC | eigener 🟡 | Erwartung 12/6 |
| 2 | `now.Date.AddDays(1)` verletzt `Tage_Entstehen_Nur_Im_Lerntag` | eigener 🟡 | `LearningDay.StartUtc(day+1)` |
| 3 | 🔴 `ProblemTextGuardTests` rot: deutsche Texte der zwei neuen Codes fehlten | pugling-reviewer | `GERMAN_PROBLEM_TEXT` |
| 4 | 🟡 AK 4 letzter Schritt trug die Obergrenze nicht | pugling-reviewer | Test umgeschrieben, M13 rot |
| 5 | 🟡 Auswahl blieb nach Streichen auf alter Vorschau stehen | frontend-reviewer | `stand` als Abhängigkeit + Fall |

Zähler **5** – an der Grenze, nicht darüber; der Lauf geht weiter. Ohne Zählung: 🟢 Controller-Lookups in den Service, frische
Vorschau vor der Spät-Rückfrage, E2E-Dialog/Regex, Kommentar; 🟡 „Position ohne Wörter / bekannte, nicht fällige Vokabel
dazulegen?“ **nicht repariert** – AK 4 und Entscheidung 6 sagen wörtlich `409 task_has_nothing_to_do`; als Frage an den Vater
[B-1820](backlog/B-1820-vater-aufgabe-ohne-woerter.md) angelegt.

### Migrationsprobe an der Kopie

`kopie-server.sh` auf eigenem Ordner, Port 5206; die echte `pugling.db` nur lesend gezählt, `:5200` nicht berührt.
Vorher (echte DB) = nachher (Kopie): Children 4, Adults 5, StudyPlans 16, PlanPositions 260, PositionItemProgress 933,
ItemReviewEvents 6019, ChildPointsEntries 2007, TestAttempts 177, DailyPlans 0, DailyTasks 0. Kette lief von `PenaltyNoticeSeen`
über `AuszeichnungsLeiter`, `ProbeKlausur` bis `VaterTagesaufgabe`; Spalte `AddedByAdultId` da, FK `Adults` `SET NULL`,
`integrity_check` ok, `foreign_key_check` leer. Live: Vorschau für Kind 1 → `409 task_not_enforced` (Planer aus), Kind 2 → 404.
Hinweis: die echte DB hat noch keine Tagespläne – das Dazulegen wird erst greifen, wenn der Planer dort scharf geschaltet ist.

### Rollengang Vater → Sohn (E2E)

`e2e/tagesplan-vater-dazulegen.spec.ts` (eigene Ports 5216/5186): Planer-Vater legt im heutigen Plan eine Position dazu (streicht
vorher per API, falls nichts wählbar ist), sieht die Zeile „von dir dazugelegt“, der Server liefert `addedByAdultId` 4 und
`addedByYou`; Planer-Kind sieht im Tagespfad „Von Planer-Vater dazugelegt“. Zusammen mit `tagesplan-eingriff`: **2 passed**
(beide namentlich ok), allein **1 passed**.

### Volle Suite

`dotnet test Pugling.sln -c Release` nach dem letzten Code-Stand (inkl. `dotnet format Pugling.sln`): **3588 / 3588 grün**, exit 0
(28 min, parallel zu anderen Spuren). Der Reviewer-Lauf am Backend-Commit `cd76bb48` hatte 3 rote unter Last gesehen
(`ProblemTextGuardTests` = Fund 3, dazu `ErrorCodeTests.OpenApi_CodeEnum…` und `ContractDocumentTests.Vertragsdokument_TraegtKeinQuelltextFormat`,
beide allein grün) – im Endlauf alle grün. Vitest `tsc -b` exit 0, volle Vitest-Suite 178 Dateien / 2072 Fälle grün (vor den
letzten Frontend-Fixes), danach `Tagesplaene.test.tsx` grün.

### Retro mit Nachschau

*Nachschau:* Die Vorhersage der Pflichtzeilen traf alle fünf (die Fixture als Nachtrag vor dem Frontend). Drei der fünf gezählten
Funde waren **Tore, die ich hätte vorher fragen können**: UTC-Kalender der Suite, `Tage_Entstehen_Nur_Im_Lerntag`, deutsche Texte
für neue 409-Codes. Der AK-4-Fund zeigte, dass ein Fall „Obergrenze ausgeschöpft“ trivial grün bleibt, wenn alle Wörter schon
eingeführt sind – genau die Falle „Zusicherung über den Ausgangszustand“.

*Vorschläge (nur Vorschläge, Freigabe 3 – nicht umgesetzt):*

- **(EE)** Der Entwickler-Brief bekommt eine Zeile „neue 409-Codes → `GERMAN_PROBLEM_TEXT` in `frontend/src/lib/api.ts`“ als
  feste Pflichtzeile; heute fällt es erst `ProblemTextGuardTests` in der vollen Suite auf.
- **(EF)** Für Zeitrechnungen im Service: im Brief vorab nennen, welche Lerntag-Funktion („Ende des Tages“ =
  `LearningDay.StartUtc(day+1)`) genutzt wird, statt den Wächter es finden zu lassen.

## Abschlussbericht

- **Abgenommen:** [B-1204](backlog/B-1204-vater-legt-eine-tagesaufgabe-dazu.md) – alle 9 AK belegt (Tests, Mutanten, E2E,
  Migrationsprobe). Nichts angehalten; Zähler 5 (an der Grenze, nicht darüber).
- **Branch:** `claude/nachtlauf-2026-12-13-e-105a70` (ungepusht, nicht nach `main` gemergt); Basis `d9839bae`; Commits `cd76bb48`
  (Backend) und der Abschluss-Commit dieser Sitzung (Frontend, E2E, Review-Fixes, Protokoll).
- **Tests:** volle Release-Suite 3588/3588 grün; Vitest 2072 grün; E2E 2 passed (eingriff + dazulegen).
- **Migration:** `20261212152156_VaterTagesaufgabe` (hängt hinter `20261212085752_ProbeKlausur` aus Spur c/Merge 12-12) – an einer
  Kopie der echten DB geprobt: alle Zeilenzahlen vorher = nachher, Integrität ok. Läuft beim nächsten Heimnetz-Start gegen die echte DB.
- **Offene Fragen an den Vater:** [B-1820](backlog/B-1820-vater-aufgabe-ohne-woerter.md) – darf er eine Position ohne Wörter bzw.
  mit bekannten, heute nicht fälligen Vokabeln dazulegen (heute `409 task_has_nothing_to_do`)? Am Rande: die echte DB hat noch keine
  Tagespläne (Planer aus) – das Dazulegen wirkt dort erst mit scharfem Planer.
- **Für den Merge:** die neue Spalte und zwei neue Routen; `EndpointCoverageGuard` 371 kann mit Routen anderer Spuren
  zusammenstoßen (Zahl beim Merge addieren).
