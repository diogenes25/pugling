---
tags: [typ/story, status/abgenommen, bereich/tests]
aliases: [Abdeckungs-Ratsche rot]
status: abgenommen
prio: P1
art: Defekt
groesse: XS
wo: backend
migration: nein
vertragsbruch: nein
quelle: docs/pm-sitzung-2026-12-01-nachtlauf-abend.md
grund: ""
ersetzt_durch: []
entgangen_bei: []
nachgeschaut: "2026-12-02"
wartet_auf: ""
---

# B-1310 · Die Abdeckungs-Ratsche macht `dotnet test` rot, obwohl alle Tests bestehen

## User Story

Als **Entwickler** möchte ich, dass `dotnet test Pugling.sln -c Release` mit Exit 0 endet, wenn alle Tests bestehen, damit das Test-Tor
(Stop-Hook) und CI nicht an einer Zahl hängen, die niemand nachgezogen hat – und ein echtes Rot wieder als solches auffällt.

## Ist-Stand am Code

- `backend/Pugling.Api.Tests/EndpointCoverageGuard.cs:30` hält `FullRunTouchedActions = 341`; `DisposeAsync` (`:75-77`) wirft, wenn ein
  voller Lauf **mehr** Actions berührt („Erfreulich: … Bitte FullRunTouchedActions auf diesen Wert setzen“). Der Wurf kommt als
  `[Test Assembly Cleanup Failure] Xunit.Sdk.TestPipelineException` – nach „Passed: N, Failed: 0“, darum leicht zu übersehen.
- Gemessen am 2026-12-01 im Worktree des Abend-Nachtlaufs: schon die **Grundlinie auf `main` `b15e05d7`** (3025/3025 bestanden) trug die
  Cleanup-Meldung; der Lauf mit allen Tests dieses Nachtlaufs berührte **349** Actions (`--logger "console;verbosity=detailed"`,
  „Erfreulich: 349 Actions abgedeckt statt 341“). Den Wert auf `main` allein hat der Lauf nicht gemessen; die Lücke entstand in einem
  der Commits nach `40e69544` (zuletzt gesetzt: „Merge-Nacharbeit: Endpunkt-Abdeckung 341“).
- Warum es niemand sah: eine Pipe wie `dotnet test … | tail` meldet den Exit-Code von `tail` (0). Genau so stand die Grundlinie dieses
  Laufs zuerst fälschlich als „exit 0“ im Protokoll.

## Die echte Lücke

Die Zahl ist nachzuziehen. Ob die Ratsche ihr Rot sichtbarer melden soll (eigener Test statt Fixture-Dispose), ist eine Frage für die
Retro, nicht für diesen Defekt.

## Entscheidungen

Autonom gegrillt (Freigabe 1, `art: Defekt`):

1. **Wert auf die gemessene Zahl setzen, nicht die Ratsche lockern.** Begründung: die Ratsche ist das Mittel gegen eine abrutschende
   Teillauf-Erkennung (`:73-74`), sie meldet hier korrekt. Kosten: der Wert hängt am Teststand des Commits; wer Tests entfernt, sieht die
   Gegenrichtung (`untouched`-Prüfung) – gewollt.

## Akzeptanzkriterien

1. `dotnet test Pugling.sln -c Release` endet mit Exit 0 (gemessen mit `PIPESTATUS`, nicht über eine Pipe).
2. `FullRunTouchedActions` steht auf dem Wert, den der volle Lauf meldet.

## Schätzung

**XS** – eine Konstante. `wo: backend`, keine Migration, kein Vertragsbruch. Testweg: voller Lauf in Release, Exit-Code direkt gelesen.

## Verlauf

- **2026-12-01** — angelegt, autonom gegrillt und geschätzt (Nachtlauf Abend, [Protokoll](../pm-sitzung-2026-12-01-nachtlauf-abend.md)):
  Fund beim Bestätigungslauf von Sprint A, **außerhalb des Sprint-Diffs** (schon auf `main` rot) – darum ohne Zählung. Wert 341 → 349.
- **2026-12-01** — rote Probe mit Zahl: vorher meldete der volle Lauf „Erfreulich: 349 Actions abgedeckt statt 341“ (`EndpointCoverageGuard.cs:76`)
  und `dotnet test` endete mit **Exit 1** bei 3051/3051 bestandenen Tests (Lauf mit `--logger "console;verbosity=detailed"`, Exit direkt gelesen);
  nachher (Wert 349, `:30`) **3051/3051, Exit 0** – zweimal gemessen, zuletzt mit den Review-Fixes von B-681. AK 1 und 2 erfüllt. Kein Reviewer
  für eine Konstante; Rollengang entfällt (kein Verhalten). **Abgenommen.**
- **2026-12-02** — Nachschau im Nachtlauf 2026-12-02: sauber. Geprüft: `EndpointCoverageGuard.cs:30` 341→349 in `ff37ee56`, Wirkung über `:64-77` nachvollzogen; nur der Kommentar `:25` nannte noch „341“ (im selben Lauf beim Nachziehen auf 351 mitkorrigiert).
