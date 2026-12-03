---
tags: [typ/story, status/abgenommen, bereich/lehrplan, rolle/supervisor]
aliases: []
status: abgenommen
prio: P3
art: Aufräumen
groesse: XS
wo: backend
migration: nein
vertragsbruch: nein
quelle: "pugling-reviewer, Merge-Review merge-1129 (2026-11-29)"
nachgeschaut: 2026-12-03
grund: ""
ersetzt_durch: []
wartet_auf: ""
---

# B-1242 · Streichen einer unbekannten Tagesaufgabe: 404 mit Code statt nacktem NotFound

`ChildDailyTasksController` (B-1203) antwortet auf eine fremde/unbekannte Aufgaben-Id mit einem bloßen `NotFound()`.
Der benachbarte `school-account`-Endpunkt nimmt `this.ProblemWithCode(ApiErrors.NotFound, …)`. Den Code setzt zwar die
`CodeStampingProblemDetailsFactory` ohnehin, aber ohne `detail`. Einheitlich machen, wenn B-1203 abgenommen wird.

## User Story

Als Vater (bzw. als Client, der dessen Streichen ausführt) möchte ich auf eine Aufgabe, die es für dieses Kind nicht gibt,
dieselbe Antwortform bekommen wie auf jede andere Ablehnung des Streichens, damit die Meldung einen Satz trägt und kein
leeres Problem.

## Ist-Stand am Code

- `ChildDailyTasksController.cs:36`: `TaskStrikeRefusal.NotFound => NotFound()` – ohne `detail`.
- Dieselbe `switch`-Antwort, Zeilen 37–42: jede andere Ablehnung läuft über `this.ProblemWithCode(ApiErrors.…, "…")`.
- `ApiErrors.NotFound` (`Errors/ApiErrors.cs:38`) besteht: Code `not_found`, Status 404.
- `TagesplanEingriffeTests.cs:327` (fremder Betreuer → 404 aus dem `ChildOwnershipFilter`, nicht aus diesem Zweig) und
  `:329` (Aufgabe eines Geschwisterkinds → dieser Zweig) prüfen nur den Status.
- Im Repo sind nackte `NotFound()` die Regel (191 Treffer in `Controllers/`, `grep -c`); einheitlich gemacht wird hier nur
  diese eine `switch`-Antwort, deren Nachbarzweige alle einen Satz tragen.

## Die echte Lücke

Eine Ablehnung des Streichens trägt einen Satz – nur „gibt es nicht“ nicht.

## Offene Punkte

1. ~~Welcher Satz?~~ → Entscheidung 1.
2. ~~Auch die übrigen nackten `NotFound()` im Repo?~~ → Entscheidung 2.

## Entscheidungen

1. **Satz „Daily task not found.“ mit `ApiErrors.NotFound`.** Englisch wie alle Fehlermeldungen; kein neuer Code, also kein
   Eintrag in `GERMAN_PROBLEM_TEXT`. Kosten: keine.
2. **Nur diese Antwort.** Die 191 anderen sind Repo-Norm, nicht dieser Story; sie anzufassen wäre ein eigenes Vorhaben ohne
   Leser. Kosten: die Uneinheitlichkeit über Controller hinweg bleibt.

## Akzeptanzkriterien

1. Streichen einer Aufgabe eines anderen eigenen Kindes antwortet `404` mit `code: not_found` und `detail: "Daily task not found."`.
2. Streichen einer Aufgaben-Id, die es gar nicht gibt, antwortet ebenso.
3. Alle übrigen Antworten des Streichens bleiben unverändert (Suite grün).

## Schätzung

- **Größe XS**, `wo: backend`, keine Migration, kein Vertragsbruch (ProblemDetails hatte schon `code`; `detail` kommt hinzu).
- **Risiko:** keines.
- **Angriffsplan:** roter Test (AK 1, AK 2) in `TagesplanEingriffeTests` → Zweig umstellen.
- **Testweg:** Integrationstest; Mutante „Zweig zurück auf `NotFound()`“.

## Verlauf

- **2026-11-29** — angelegt aus dem Merge-Review `merge-1129` (Nachtläufe a–d + B-1158).
- **2026-12-02** — Nachtlauf g ([Protokoll](../pm-sitzung-2026-12-03-g.md)): am Code reproduziert, ausformuliert, autonom
  gegrillt (`Aufräumen`, Freigabe 1) und geschätzt.
- **2026-12-03** — Nachtlauf g, Sprint 1: gebaut und **abgenommen**. AK 1 (Aufgabe des Geschwisterkinds) und AK 2
  (`int.MaxValue`) → `TagesplanEingriffeTests.cs:382` (`Streichen_einer_unbekannten_Aufgabe_nennt_den_Grund`, prüft Status,
  `code` und `detail`); Mutante M1 (Zweig zurück auf `NotFound()`) rot genau dort (Debug, 2026-12-02 23:34). AK 3 → volle
  Suite 3168/3168 grün (Release). `pugling-reviewer`: keine 🔴/🟡 für diesen Teil; der 404 steht jetzt auch im `<summary>`.
  Rollengang: Fehlerpfad ohne Oberfläche – der Vater sieht ihn nur, wenn ein Kind-Hub mit veralteter Liste streicht; der
  Weg durch die Oberfläche ist in `tagesplan-eingriff.spec.ts` (B-1301) gegangen.
- **2026-12-03** — Nachschau (Nachtlauf Stundenplan, Retrospektive): gegen den Code geprüft, sauber – `ChildDailyTasksController.cs:36` antwortet mit Code und Text, `TagesplanEingriffeTests` hält beide Fälle.
