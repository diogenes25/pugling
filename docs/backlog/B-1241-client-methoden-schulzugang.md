---
tags: [typ/story, status/abgenommen, bereich/hausaufgaben, rolle/supervisor]
aliases: []
status: abgenommen
prio: P3
art: Aufräumen
groesse: XS
wo: backend
migration: nein
vertragsbruch: nein
quelle: "pugling-reviewer, Merge-Review merge-1129 (2026-11-29)"
grund: ""
ersetzt_durch: []
wartet_auf: ""
nachgeschaut: 2026-12-02
---

# B-1241 · Pugling.Client: Methoden für Schulzugang und Schul-Hausaufgaben

[B-654](B-654-webuntis-connector-backend.md) hat vier Endpunkte unter `supervisor/children/{childId}/school-account` (GET/PUT/DELETE)
und `…/school-homework` angelegt, aber keine Methoden in `backend/Pugling.Client/SupervisorApi.cs`. `backend/CLAUDE.md`
verlangt je neuem Endpunkt eine einzeilige Client-Methode. [B-656](B-656-ki-creator-uebung-aus-hausaufgabe.md) (KI-Creator:
Übung aus Hausaufgabe) wird mindestens den Hausaufgaben-Abruf brauchen – spätestens dort nachziehen, oder bewusst
festhalten, dass Agenten den Zugang nicht pflegen.

## User Story

Als **Entwickler eines Agenten** möchte ich den Schulzugang eines Kindes über `Pugling.Client` lesen, setzen und entfernen, damit kein
Agent und kein Test daneben eigenes HTTP schreibt (`backend/CLAUDE.md`: „nie HTTP-Plumbing duplizieren“).

## Ist-Stand am Code (2026-12-02, Nachtlauf h)

- Der Hausaufgaben-Teil ist erledigt: `SupervisorApi.GetSchoolHomeworkAsync` und `ImportSchoolHomeworkAsync`
  (`backend/Pugling.Client/SupervisorApi.cs:360-368`, aus B-656/B-1260).
- Es fehlen die drei Zugangs-Routen `GET/PUT/DELETE supervisor/children/{childId}/school-account`
  (`backend/Pugling.Api/Controllers/Supervisor/SchoolAccountController.cs:22-48`); Verträge `SetSchoolAccountDto`/`SchoolAccountResponse`
  stehen in `backend/Pugling.Contracts/Supervisor/SchoolDtos.cs:15,27`.
- Nicht-Browser-Schreiber heute: die Test-Helfer `HomeworkAgentTests.SchoolChildAsync` (`backend/Pugling.Api.Tests/HomeworkAgentTests.cs:73`)
  und `SchoolHomeworkImportTests.ChildWithAccessAsync` (`SchoolHomeworkImportTests.cs:39`, vom Reviewer gefunden) mit rohem `PutAsJsonAsync`.
  `SchoolHomeworkTests` bleibt roh: es prüft den Endpunkt selbst (Validierung, rohe Nutzlast).

## Die echte Lücke

Drei einzeilige Client-Methoden und ein Test, der sie gegen den echten Server fährt.

## Akzeptanzkriterien

1. `SupervisorApi.GetSchoolAccountAsync(childId)` liefert `SchoolAccountResponse` (`configured: false` ohne Zugang).
2. `SupervisorApi.SetSchoolAccountAsync(childId, SetSchoolAccountDto)` legt an bzw. ändert (PUT) und liefert die Antwort ohne Passwort.
3. `SupervisorApi.DeleteSchoolAccountAsync(childId)` entfernt den Zugang; ohne Zugang wirft sie `PuglingApiException` mit `not_found`.
4. Ein Test fährt den Rundlauf nur über den Client; die Helfer in `HomeworkAgentTests` und `SchoolHomeworkImportTests` legen den Zugang über den Client an.

## Entscheidungen (autonom gegrillt, Freigabe 1 – `Aufräumen`)

1. **Nur Client, kein Agenten-Verb.** Der KI-Creator bekommt kein `school`-Kommando zum Pflegen des Zugangs. Begründung: der Zugang trägt das
   Schul-Passwort des Vaters; ein Agent liest Hausaufgaben (vorhanden), er richtet keine Zugänge ein. Kosten: wer den Zugang skripten will,
   ruft die Client-Methode selbst.
2. **Methodennamen nach Ressource, nicht nach Verb der Oberfläche** (`Get/Set/DeleteSchoolAccountAsync`), wie die Nachbarn
   `SetDailySummaryAsync`/`DeletePauseAsync`. Kosten: keine.
3. **Ablageort des Tests: `HomeworkAgentTests`**, weil dort `SchoolWebAppFactory` (Fake-WebUntis) und ein Client-Zugang schon stehen; ein Fall
   in `PuglingClientTests` bräuchte die zweite Factory. Kosten: die Datei mischt Agenten- und Client-Fälle.

## Schätzung

- **Größe XS**, `wo: backend`, keine Migration, kein Vertragsbruch (nur neue Client-Methoden).
- **Risiken:** keine fachlichen; ein Tippfehler in der Route fiele in `ClientRouteGuardTests` auf, ein falsches Verb im neuen Test.
- **Angriffsplan:** 1. drei Methoden in `SupervisorApi.cs`; 2. neuer Test-Fall; 3. Helfer auf den Client umstellen; 4. volle Suite; 5. Mutanten.
- **Testweg:** Integrationstest gegen den In-Process-Server; keine UI, darum kein Browser-Rollengang (Ersatz benannt im Protokoll).

## Verlauf

- **2026-11-29** — angelegt aus dem Merge-Review `merge-1129` (Nachtläufe a–d + B-1158).
- **2026-12-02** — Nachtlauf h: gegen den Code geprüft (Hausaufgaben-Methoden schon da, Zugangs-Methoden fehlen), ausformuliert, autonom
  gegrillt (Freigabe 1), geschätzt XS. Protokoll [pm-sitzung-2026-12-03-h](../pm-sitzung-2026-12-03-h.md).
- **2026-12-02** — gebaut: drei Methoden in `backend/Pugling.Client/SupervisorApi.cs:361-370`; Test
  `HomeworkAgentTests.Client_Liest_Setzt_Aendert_Und_Loescht_Den_Schulzugang`; Helfer `HomeworkAgentTests.SchoolChildAsync` und (Reviewer-🟡)
  `SchoolHomeworkImportTests.ChildWithAccessAsync` auf den Client umgestellt.
  - AK 1 (Get, ohne/mit Zugang) → Test, Zeilen „`Configured` false“ zu Beginn und nach dem Löschen, „`StudentId` 815“ nach der Änderung; Mutante M1
    (Route `school-accounts`) → **rot** (Test + `ClientRouteGuardTests`).
  - AK 2 (Set anlegen/ändern, Passwort bleibt) → Test, `set.Configured`/`UserName`/`StudentId`, `LastLogin.Password == "Client-Pw-31"`; Mutante M2
    (PUT → POST) → **rot** (Test, `Homework_Listet_Offene…`, Import-Tests).
  - AK 3 (Delete, zweites Delete `not_found`) → Test, letzte drei Zeilen; Mutante M3 (DELETE → GET) → **rot**.
  - AK 4 (Helfer über den Client) → `HomeworkAgentTests.cs:73`, `SchoolHomeworkImportTests.cs:39`; ein Fehler dort ließe alle Fälle der beiden Klassen
    fallen (über M2 gemessen).
  - Mutanten nach der letzten Code-Änderung (`mutant-probe.py`, Debug, 2026-12-02 23:17): M1/M2/M3 erwartet rot, gemessen rot; Grundlinie danach grün.
- **2026-12-02** — Review `pugling-reviewer`: kein 🔴; 🟡 zweiter roher PUT im Import-Test → behoben (Zähler 1); 🟢 Abschnittsüberschrift, 🟢
  Verweis in Entscheidung 2 → behoben, ohne Zählung. Volle Suite (Release) **3165/3165 grün, exit 0**, nach dem Fix.
- **2026-12-02** — **Rollengang:** die Fläche hat keine Oberfläche; die Rolle ist ein Agent. Ersatz: der Client-Test fährt den echten
  In-Process-Server über `Pugling.Client` mit dem Vater-Konto (Konto 1) – genau der Weg eines Agenten. Kein Browser-Gang nötig, keiner gemacht.
  Vater/Sohn als Regressionszeugen: Suite grün, kein Pfad von ihnen im Diff. → **abgenommen**.
- **2026-12-02** — Nachschau (Retro Sprint 2): `grep -rl "school-account" backend --include=*.cs` nach `c3f5d8c4` – außer Controller, Service-Text und Client
  nur noch `SchoolHomeworkTests.cs`, das den Endpunkt selbst prüft (in der Story als gewollt roh benannt). Kein Agentencode schreibt den Zugang.
  Kein Defekt entgangen.
