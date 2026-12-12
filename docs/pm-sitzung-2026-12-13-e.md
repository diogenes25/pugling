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

Bestandstests, die die gewollte Verhaltensänderung kippt: keine erwartet – `DailyTaskResponse` wird nirgends in Tests
positionell gebaut (gegrept), die Felder sind additiv.

## Verlauf

