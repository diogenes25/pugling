---
tags: [typ/protokoll, bereich/pm]
aliases: [Nachtlauf Abend 2026-12-01]
---

# PM-Sitzung: Nachtlauf am Abend des 2026-12-01

**Datum:** 2026-12-01  ·  **Moderation:** PM (unbeaufsichtigt, Freigaben 1–11 aus [nachtlauf.md](nachtlauf.md))
**Teilnehmer:** Creator · Vater (Supervisor) · Sohn (~11, Student) · Entwickler
**Ziel:** die baubaren `geschaetzt`en Stories außerhalb der Sperrliste abarbeiten, je Sprint mit Rollengang und Retro.

**Rahmen:** Worktree `.claude/worktrees/nachtlauf-2026-12-01-abend-93c0d6`, Branch `claude/nachtlauf-2026-12-01-abend-93c0d6`, beim Start
per Fast-Forward auf `main` `b15e05d7` gezogen (der Branch stand auf `7f15f72a`, B-1302/B-1303 fehlten). Nichts gepusht, nichts nach
`main` gemergt. Neue Story-Ids ab B-1310. Echte `pugling.db` und `:5200` unberührt; Rollengänge an einer Kopie auf `:5206`.

## Sichtung beim Start

Vorgeschlagene Reihenfolge des Auftrags gegen die Story-Dateien geprüft (die Datei gewinnt):

| Story | Stand | Ergebnis |
| --- | --- | --- |
| B-761 | `geschaetzt`, `wartet_auf: Ablageweg der Foto-Dateien (mit B-684)` | **nicht gestartet** – Entscheidung fehlt |
| B-762, B-763 | `geschaetzt`, bauen laut Story nach B-761 (Foto-Ansicht bzw. Foto-Abgabe) | **nicht gestartet** – hängen an B-761 |
| B-656 | `geschaetzt`, `wartet_auf: B-654` | **baubar**: B-654 ist `abgenommen`, `school-homework` und `SchoolHomeworkResponse` liegen auf `main` (`SchoolAccountController.cs:54`, `SchoolDtos.cs`) |
| B-745 | `geschaetzt`, `wartet_auf: Nutzer-Entscheidung` | **nicht gestartet** |
| B-681, B-1303 | `geschaetzt` | baubar (Sprint C) |
| B-604, B-596, B-650, B-625 | `geschaetzt` | Sprint B, Überschneidung vorher prüfen |

## Sprint A — KI-Creator liest Hausaufgaben

**Sprint-Ziel:** Der Creator kann mit dem KI-Creator die offenen WebUntis-Hausaufgaben eines Kindes sehen und aus einer davon eine Übung im
Buch des passenden Fachs erzeugen, ohne Thema oder Reihe von Hand anzugeben.
**Umfang:** B-656.
**Entwickler-Brief:** Quelle der Wahrheit ist `GET supervisor/children/{id}/school-homework` (B-654, live, nichts gespeichert). Der Agent
bekommt eine Client-Methode, das Verb `homework` und den Schalter `create --homework`. Ort und Stoff entscheidet weiter genau eine Stelle
(`BuildRequestAsync`); die Reihe kommt aus dem Buch des Kindes im Fach der Aufgabe, das Profil wählt das Briefing wie bisher unter den
passenden (`ResolveProfileAsync` mit `subjectId`). Bedienfehler vor jedem Modellaufruf. Keine Migration, kein Vertragsbruch (Client additiv).
Testweg: `HomeworkAgentTests` gegen `SchoolWebAppFactory` (Fake-Connector) und `FakeChatClient`.

## Verlauf

- **Grundlinie** vor dem ersten Edit (Worktree, `dotnet test Pugling.sln -c Release`): 3025/3025 bestanden – aber **9 min 32 s** statt der
  üblichen gut 60 s und am Ende `[Test Assembly Cleanup Failure] Xunit.Sdk.TestPipelineException`. *Berichtigt:* zuerst stand hier „exit 0“;
  das war der Exit-Code von `tail` in meiner Pipe, nicht von `dotnet test`. Der spätere Lauf mit `PIPESTATUS` zeigt: die Cleanup-Meldung macht
  `dotnet test` **rot (Exit 1)**, obwohl alle Tests bestehen – schon auf `main` `b15e05d7`, also vor diesem Lauf.
- **B-656 gebaut** (`AgentCommands.cs`, `CommandLine.cs`, `SupervisorApi.cs`, Doku im Agent-README, Agent-`CLAUDE.md`, Skill `ki-creator`),
  Tests `HomeworkAgentTests` 10/10 grün (Debug). Mutanten-Probe: 15 von 15 rot am benannten Test, Grundlinie danach grün (Tabelle in der Story).
- **Live-Probe B-656** mit dem echten Agenten-Prozess (Release) gegen die Kopie auf `:5206`: `homework --child 1` → „Die Pugling-API antwortete
  mit 409 (school_account_missing) …“ (die echte DB hat keinen Schulzugang), `create --homework 5 --profile 1` → Bedienfehler „--homework
  braucht --child“, `--homework` mit `--topic` → Bedienfehler. Einen echten WebUntis-Abruf kann der Lauf nicht fahren (kein Zugang in der Kopie).
- **Review B-656** (`pugling-reviewer`): keine Blocker, AK 1–6 erfüllt; vier 🟡, alle behoben (Profil mit Reihe entscheidet das Buch bzw.
  Bedienfehler vor dem Briefing; `plan`/`exam` lehnen `--homework` ab; Fach-Sperre nennt einen gangbaren Ausweg, der Test geht ihn;
  Zweig „kein Buch im Fach“ getestet). 🟢 billig behoben ohne Zählung (`--to` in der Meldung, `homeworkChild` ohne `!`, Zeitraum-Test).
  **Fund-Zähler Sprint A: 4** (Grenze 5 nicht überschritten). Nachprobe der Fixes R1–R5: 5 von 5 rot, Grundlinie grün.

### Runde A — Rollengang

- **Creator (geänderte Rolle): abgenommen mit Ersatzbeleg.** Der Weg „Hausaufgaben sehen → Übung im Buch des Fachs“ läuft in
  `HomeworkAgentTests` durch den echten In-Process-Server (Fake nur für WebUntis und das Modell); dazu der echte Agenten-Prozess gegen die
  Kopie auf `:5206` (lesbare `409 school_account_missing`, Bedienfehler). „Ich muss weder Thema noch Reihe abtippen, und eine Aufgabe ohne
  Fach legt nichts an.“ Offen beim Vater: ein echter Abruf mit Friedrichs Zugang im Heimnetz.
- **Vater, Sohn (Zeugen):** kein Pfad ihrer Ebenen im Diff (nur Agent und Client); volle Suite siehe Iteration unten.

### Retrospektive Sprint A

**Nachschau:** B-647 (letzter Lauf, Sprint 2, bisher ungeprüft) – AK 3 „Artikel-Widerspruch wird abgewiesen“ gegen alle Schreiber von
`Vocabulary.Noun` gehalten (`VocabularyStoreController.cs:253` POST, `:343-345` PATCH, `VocabularyStoreService.cs:37` ohne `Noun`). Kein
Fund, `nachgeschaut: 2026-12-01`. Index vor der Nachschau: Nachgeschaut 613 von 673.

**Was die eigenen Tore durchgelassen haben:** Der eigene Entwurf hatte zwei Kombinationspfade nicht bedacht (`--profile` neben
`--homework`, `plan`/`exam` über dieselbe Senke) – gefunden vom Reviewer, nicht von meinen Tests. Beides ist die Familie „eine geteilte
Senke, neue Eingabe, nur der eigene Aufrufer bedacht“; pm-loop Step 4 benennt sie („A change to a shared helper is decided per caller“),
ich habe die Aufrufer von `BuildRequestAsync` erst nach dem Review gegreppt.

**Vorgeschlagener Mechanismus (nur Vorschlag, nicht gelandet):** Der Reviewer-Brief für eine Story, die einer geteilten Senke eine neue
Eingabe gibt, nennt die per `grep` gefundenen Aufrufer der Senke ausdrücklich (hier vier: `briefing`, `create`, `exam`, `plan`). Kosten: eine
Zeile im Brief; Nutzen gemessen an diesem Sprint: zwei der vier 🟡 wären vor dem Review aufgefallen.

**Werkzeug-Beobachtung:** `mutant-probe.py` reicht den Testbefehl unter Windows an `cmd.exe` – ein `|` im `--filter` wird zur Pipe, die
Grundlinie scheitert. Der Filter braucht Anführungszeichen (`\"…|…\"`). Und eine Ein-Zeilen-Mutante, die einen Typ **vor** einem
dokumentierten Typ einfügt, stiehlt dessen XML-Kommentar (CS1591) – an der schließenden Klammer einfügen.
