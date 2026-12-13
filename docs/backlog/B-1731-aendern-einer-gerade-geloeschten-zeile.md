---
tags: [typ/story, status/abgenommen, bereich/katalog, rolle/creator, rolle/vater]
aliases: [Ändern einer gerade gelöschten Zeile]
status: abgenommen
prio: P3
art: Defekt
groesse: S
wo: backend
migration: nein
vertragsbruch: nein
quelle: docs/pm-sitzung-2026-12-12-a.md
grund: ""
ersetzt_durch: []
entgangen_bei: []
wartet_auf: ""
nachgeschaut: "2026-12-13"
---

# B-1731 · Ein Ändern, dessen Zeile gerade gelöscht wird, endet in einem 500

**User Story:** Als Creator oder Vater möchte ich, dass ein Ändern oder Aufheben, das gegen ein paralleles Löschen
derselben Zeile verliert, mir „gleichzeitig geändert, neu laden" sagt statt eines Serverfehlers, damit ich weiß, dass
nichts kaputt ist.

## Ist-Stand am Code

Nachgestellt an `515597ff` (`SchreibsperreFensterTests`, Release):

- `PATCH textbook-series/{R}` (`TextbookSeriesController.cs:220ff`) liest die Reihe vor der Sperre (`:234`) und
  speichert darunter. Neben `DELETE textbook-series/R` trifft das `UPDATE` null Zeilen; EF wirft
  `DbUpdateConcurrencyException`, keiner fängt sie → **500** (`Reihe_Aendern_Neben_Reihe_Loeschen…`).
- `PATCH class-tests/{K}` (`KlassenarbeitenController.cs:176ff`) ebenso → **500** (`Klassenarbeit_Aendern_…`).
- Lösch-Form: `DELETE class-tests/{K}/exercises/{E}` (`:314ff`) neben `DELETE class-tests/K` – die Kaskade nahm die
  Verknüpfung schon mit, das `DELETE` trifft null Zeilen → **500** (`Zuweisung_Aufheben_…`).
- Behandelt wird die Ausnahme heute nur dort, wo ein Stempel-Konflikt erwartet ist (`MeController.cs:269`,
  `ChildrenController.cs:411`, `FeedbackController.cs:79`, `ShopController.cs:332`, `HomeworkService.cs:133/260`,
  `DailyBoxService.cs:152`, `ExtraTrainingService.cs:168/235`, `MixedReviewService.cs:140/306`,
  `MyInterestsController.cs:160`, `SubjectLevelService.cs:77`) – jeweils als `409 concurrency_conflict` bzw. still.
  Der globale Pfad kennt nur `ClientAbortExceptionHandler` (`Errors/ClientAbortExceptionHandler.cs`, 499).

**Die echte Lücke:** jeder Schreiber, der seine Zeile vor dem Speichern liest (praktisch jedes PATCH/PUT/DELETE auf
einer löschbaren Zeile), kann mit einem parallelen Löschen ein 500 auslösen. Per Action reparieren hieße Dutzende
Stellen; der Umfang ist per `grep` nicht abschließend bestimmbar.

## Entscheidungen

1. **Eine Senke statt eines Fixes je Action:** ein `IExceptionHandler` (`ConcurrencyExceptionHandler`) beantwortet
   jede unbehandelte `DbUpdateConcurrencyException` mit `409 concurrency_conflict` und loggt eine Warnung.
   Begründung: Die Ausnahme hat genau zwei Ursachen – Zeile verschwunden oder Stempel überholt –, und für beide ist
   „gleichzeitig geändert, neu laden" wahr. Die Befürchtung der Idee („verdeckt echte Stempel-Konflikte") trägt nicht:
   die gewollten Stempel-Konflikte fangen ihre Ausnahme selbst (Liste oben) und erreichen die Senke nie; ein
   vergessener Fang wird vom 500 zum 409 derselben Bedeutung. Kosten: ein Ändern einer eben gelöschten Zeile sagt 409
   statt des 404, das es nacheinander gesagt hätte; ein erneuter Versuch sagt dann 404.
2. **409 statt 404:** 404 wäre für einen vergessenen Stempel-Fang falsch (die Zeile gibt es). Der Code
   `concurrency_conflict` existiert, das Frontend kennt seinen Text. Kein neuer Fehlercode, kein Vertragsbruch.
3. Die Senke ändert nichts an `DbUpdateException` (Fremdschlüssel, Unique) – die bleiben Sache der Schreiber
   (B-1733, B-1742), weil dort die richtige Antwort 201/404/400 ist, nicht 409.

## Akzeptanzkriterien

1. `PATCH textbook-series/{R}` neben `DELETE R`: `409 concurrency_conflict` + `204`.
2. `PATCH class-tests/{K}` neben `DELETE K`: `409` + `204`.
3. `DELETE class-tests/{K}/exercises/{E}` neben `DELETE K`: `409` + `204`.
4. Bestehende Stempel-Konflikt-Pfade antworten unverändert (Suite grün).

## Angriffsplan

`Errors/ConcurrencyExceptionHandler.cs` neu (Muster `ClientAbortExceptionHandler`, Problem über
`ProblemDetailsStamping.StampSpecific`), Registrierung in `Program.cs` nach dem Abbruch-Handler. Testweg:
`SchreibsperreFensterTests` (drei Fälle), Rückspiel-Probe auf `Program.cs`, volle Suite.

## Verlauf

- **2026-12-12** — angelegt in Spur a ([Protokoll](../pm-sitzung-2026-12-12-a.md)), nicht nachgestellt.
- **2026-12-13** — ausformuliert, allein gegrillt (Freigabe 1, `Defekt`) und geschätzt (S) in Spur a
  ([Protokoll](../pm-sitzung-2026-12-13-a.md)); nachgestellt: AK 1–3 je **500** an `515597ff`.
- **2026-12-13** — AK 1 → `SchreibsperreFensterTests` Z. 283, AK 2 → Z. 304, AK 3 → Z. 321; AK 4 → volle Suite. Rückspiel `Program.cs` auf `HEAD` (Debug): genau diese drei rot (erwartet 3, gemessen 3), die übrigen acht grün; Grundlinie danach 11/11 grün.
- **2026-12-13** — `pugling-reviewer`: kein 🔴/🟡 an der Senke; 🟢 „die Senke maskiert einen vergessenen Stempel-Fang“ als Entscheidung 2 belassen. Volle Suite `dotnet test Pugling.sln -c Release` (1 h unter Last der Spuren b–d): 3588/3590; rot nur `ContractDocumentTests.Vertragsdokument_WirdGeschrieben…` und `OpenApiExampleTests.OpenApi_Enthaelt…` mit „client aborted“ nach 4–7 min, allein 5/5 grün.
- **2026-12-13** — abgenommen (Spur a, Sprint 210). Rollengang an der Kopie (:5211 statt :5201, um die Nachbarspuren nicht zu treffen; Server nach dem letzten Edit gestartet, danach per PID beendet): 36/36 Schritte: Reihe ändern `200`, Klassenarbeit ändern `200`, Zuweisung aufheben `204` im Normalfall.
