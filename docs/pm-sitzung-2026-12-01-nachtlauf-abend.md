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

**Commit Sprint A:** `5de68416` (B-656, mit Nachschau B-647).

## Sprint B — Sprachübungen fragen nur Sprache

**Sprint-Ziel:** Der Creator (Vater, Lehrer, KI-Creator) bekommt an jeder Stelle, an der Übungen entstehen, dieselbe Regel „Sprachfrage statt
Sachfrage“, und der Lader weist auf eine Landeskunde-Zuordnung hin – ohne dass eine legitime Übung abgelehnt wird.
**Umfang:** B-604. Die übrigen Kandidaten des Auftrags (B-596, B-650, B-625, alle L) sind nicht gestartet: B-625 und B-650 greifen in die
Wertung bzw. die Satzkarte des Spielpfads der echten Kinder, B-596 zieht 185 Fixture-Aufrufe nach – je ein eigener Sprint, für den die
Nacht nach Sprint A und B nicht mehr gereicht hätte (ehrlich: der volle Testlauf dauert hier 6–9 min statt 1 min).
**Entwickler-Brief:** Vier Textstellen (Prompt-Regel 10 in `DraftPrompts.System`, Skill `lehrwerk-aufbereiten`, `FIELD_HELP.answerIsWord` am
Feld „Rechts“, Hinweis in `laden.py check()`), keine Server-Prüfung (Entscheidung 1). Bestand nur lesend auflisten. Keine Migration.

### Iteration B

- Gebaut wie geschätzt; Python 15/15, Vitest 12/12 in den betroffenen Dateien, Agent-Tests 181/181.
- Mutanten: Lader P1–P6 rot, Frontend F1–F3 rot, Prompt D1–D3 rot (nach den Review-Fixes neu gemessen: D2b–D5, P1–P6 an den verschobenen
  Zeilen, F3b – alle rot, Grundlinie jeweils grün).
- Bestandsliste AK 6 an der Kopie (read-only): sechs Landeskunde-Zuordnungen (#17, #18, #40, #95, #104, #162) für den Vater, Einzelheiten in
  der Story.
- **Reviews:** `frontend-reviewer` – ein 🟡 (Kommentar über dem falschen Eintrag, als Kommentar ohne Zählung). `pugling-reviewer` – zwei 🟡
  (Regel 10 widersprach Lückentext und Regel 9; Skill widersprach sich bei Grammatik-Lücken), beide behoben; dazu ein Selbst-Fund (mein Test fiel
  am klein geschriebenen „nur“). **Fund-Zähler Sprint B: 3.**
- **B-1310 (Defekt, außerhalb des Diffs, ohne Zählung):** die Abdeckungs-Ratsche `EndpointCoverageGuard` warf beim Dispose („349 statt
  341“) und machte `dotnet test` rot, obwohl alle Tests bestanden – schon auf `main` `b15e05d7`. Wert auf 349; danach volle Suite
  **3051/3051, Exit 0**.

### Runde B — Rollengang

- **Vater/Creator: abgenommen.** Echtes Vater-Web gegen die Kopie der echten DB (Vite `:5179` → API `:5206`, In-App-Browser, Desktop-Breite
  emuliert, weil das Pane verborgen war): „Neue Übung“ → Typ „Zuordnung“ → genau ein „ⓘ“ an „Rechts“, Popover mit dem Text. „Jetzt weiß ich
  beim Anlegen, warum die Tube-Farben nicht hineingehören.“
- **Sohn (Zeuge):** kein Pfad im Diff; Vitest 1627/1627, volle Suite grün.

### Retrospektive Sprint B

**Nachschau:** B-656 (Sprint A) – Prüfpunkt: kann `HomeworkTopic` an einem `null`-Text scheitern? Der Text entsteht nur in
`WebUntisHomeworkParser.cs:52` (`text.Trim()`), läuft über `SchoolHomeworkService.cs:151` in den Vertrag `SchoolDtos.cs:41` (nicht nullbar).
Kein Fund, `nachgeschaut: 2026-12-01`.

**Was die eigenen Tore durchgelassen haben:** Regel 10 war gegen Entscheidung 1 geschrieben, aber nicht gegen die **anderen Regeln desselben
Prompts** (Regel 9, Lückentext-Prompt) – beides stand im selben Ordner. Mein Test prüfte nur, dass die neuen Sätze da sind, nicht, dass sie
den alten nicht widersprechen; das kann ein Text-Test auch nicht.

**Vorgeschlagener Mechanismus (nur Vorschlag):** Für eine Story, die einem Prompt eine Regel hinzufügt, nennt der Reviewer-Brief die
Strategie-Prompts (`*Strategy.cs`) ausdrücklich als Gegenstück („widerspricht die neue Regel einer bestehenden?“). Kosten: ein Satz im Brief.
Kein Tor: ein Widerspruch zwischen zwei deutschen Sätzen ist nicht mechanisch prüfbar.

**Werkzeug-Beobachtung:** `dotnet test … | tail` verdeckt den Exit-Code; die Ratsche B-1310 stand dadurch unbemerkt rot – auch in meiner
eigenen Grundlinie. Vorschlag: im Protokoll nur Exit-Codes aus `PIPESTATUS` oder ohne Pipe notieren.

**Commits Sprint B:** `17bbc0ef` (B-604), `ff37ee56` (B-1310).

## Sprint C — Rollenschnitt festhalten, Doku nachziehen

**Sprint-Ziel:** Der Vater sieht in Doku und Toren, was heute gilt: er zieht Münzen ein (die Doku kennt es), und ein Lehrer-Konto kommt an
keinen Plan, keine Klassenarbeit und keinen Shop – mechanisch gehalten, nicht nur beschrieben.
**Umfang:** B-1303 (Doku, XS), B-681 (Gates als Tests, S). B-745 (Klausurnote → Notenstufe) wartet laut Story auf eine Nutzer-Entscheidung
(Anker, Migration?) – nicht gestartet.
**Entwickler-Brief:** B-1303 liest jede Doku-Aussage gegen `ChildrenController.cs:375-413` und `VaterKonto.tsx`. B-681 baut keinen
Produktcode: Integrationstests mit einem echten Lehrer-Konto je Routenfamilie plus ein Reflexions-Tor über Rollen und Zuordnungen; AK 4/5
gehören B-731/B-734 und werden dort nachgewiesen.

### Iteration C

- **B-1303:** Wiki (Überschrift, Einzug-Beispiel, Grenzen, Merksatz drei Bewegungen, Tabellenzeile `ManualGems`), Tutorial (Einzug-Beispiel,
  beide Meldungen wörtlich), Domänen-`CLAUDE.md` (ein Satz). `markdownlint` 0 neue Funde. Die Domänen-`CLAUDE.md` war schon vor dem Lauf über
  Budget (16 606 B / 13 000); nach Kürzen derselben Stelle netto **+225 B** – vermerkt, nicht ausgeglichen.
- **B-681:** `RollenschnittTests` (8 Routen + Leitplanken), `ConventionGuardTests.Rollen_Sind_Die_Drei_Ebenen_Ohne_Lehrer_Zuordnung`.
  Mutanten S1, S3, S4, S5b, S6c, S7, S8 rot; **S2 grün** (Positionen haben mit `PlanOwnershipFilter` eine zweite 403-Wand – benannt, nicht
  verschwiegen). Review: ein 🟡 mit Code-Änderung (Tor sah `ProfileRole` und das Vertragsprojekt nicht) → behoben, S9–S11 rot.
- **B-1311** (aus der Nachschau, siehe Retro): Review-🟡 (doppeltes „Form“) umformuliert, ein Selbst-Fund (Zusicherung fiel am neuen
  Zeilenumbruch). **Fund-Zähler Sprint C: 3** (B-681 eins, B-1311 zwei; der Nachschau-Fund selbst liegt außerhalb des Sprint-Diffs).
- **Volle Suite** nach allen drei Sprints: Release **3051/3051, Exit 0** (zweimal), `dotnet format --verify-no-changes` sauber, Vitest
  1627/1627, `tsc -b` sauber, Python 15/15.

### Runde C — Rollengang

- **Vater (geänderte Doku, Gates seiner Ebene): abgenommen mit Ersatzbeleg.** B-681 hat laut Testweg keinen Rollengang (keine Oberfläche); die
  Integrationstests fahren echte Lehrer- und Vater-Konten gegen den In-Process-Server. B-1303 ist Doku, gelesen gegen Endpunkt und Formular.
- **Creator (Lehrer-Konto), Sohn (Zeugen):** kein Produktcode im Diff; volle Suite grün.

### Retrospektive Sprint C

**Nachschau:** B-604 (Sprint B) – Prüfpunkt: verträgt sich Regel 10 mit den Strategie-Prompts? Gegen `ClozeStrategy.cs:35-44` gelesen: der
gewöhnliche Lückentext fragt Formen wie `[went] (go)`, deren Grundform kein Wort der Unit-Liste sein muss – Regel 10 („eine Lücke fragt ein
**solches** Wort“) widersprach dem, der Skill-Text nach dem Review nicht. **Fund → B-1311** (`entgangen_bei: [B-604]`), autonom gegrillt und
im selben Sprint behoben (Regel 10 übernimmt den Wortlaut des Skills, Zusicherung + Mutante G1 rot). Außerhalb des Diffs von Sprint C, ohne
Zählung. B-604 `nachgeschaut: 2026-12-01`.

**Was die eigenen Tore durchgelassen haben:** derselbe Fall wie in Sprint B, eine Stufe tiefer: der Review hat den Widerspruch gefunden, mein Fix
hat ihn nur für den Schultest aufgelöst. Ein Text-Test prüft, dass ein Satz da ist, nie, dass er zu den Nachbarn passt.

**Vorgeschlagener Mechanismus (nur Vorschlag):** Steht eine Regel an mehreren Textstellen (B-604: Prompt, Skill, Editor-Hilfe), nimmt ein
Test die **gemeinsamen Kernwörter** aller Stellen auf – hier etwa „Form zum Grammatik-Schwerpunkt“ in Prompt und Skill. Das hätte B-1311 beim
ersten Auseinanderlaufen rot gemacht. Kosten: ein Test, der zwei Dateien liest; er klammert Wortlaut, nicht Bedeutung (Risiko 1 von B-604
bleibt teilweise offen).

**Commits Sprint C:** `aabb9b91`, `e68e863c` (B-1303), `afdc7bec` (B-681), `c44d8ff0` (B-1311).

## Abschlussbericht

- **Branch:** `claude/nachtlauf-2026-12-01-abend-93c0d6` (Worktree `.claude/worktrees/nachtlauf-2026-12-01-abend-93c0d6`), beim Start per
  Fast-Forward auf `main` `b15e05d7`; **nichts gepusht, nichts nach `main` gemergt.** Letzter Commit: der Abschluss-Commit dieses Protokolls
  (davor `c44d8ff0`).
- **Abgenommen:** B-656 (Sprint A), B-604 und B-1310 (Sprint B), B-1303, B-681 und B-1311 (Sprint C).
- **Nicht gestartet (Story-Datei gewinnt):** B-761 (`wartet_auf`: Ablageweg der Fotos, mit B-684) und darum B-762/B-763; B-745
  (Nutzer-Entscheidung); B-596, B-625, B-650 (je L, eigener Sprint; B-625/B-650 greifen in Wertung bzw. Satzkarte der echten Kinder).
- **Neu angelegt:** B-1310 (Ratsche, Defekt, abgenommen), B-1311 (Nachschau-Fund zu B-604, abgenommen).
- **Testzahlen am Ende:** .NET Release **3051/3051, Exit 0 (direkt gelesen)**, `dotnet format --verify-no-changes` sauber, Vitest 1627/1627, `tsc -b` sauber,
  Python (`lehrwerk-aufbereiten`) 15/15, `markdownlint-cli2` ohne neue Funde (nur die zwei alten MD024 in `pm-sitzung-2026-11-30.md`).
  Mutanten: B-656 15+5, B-604 6 Python + 3 Frontend + 4 Prompt (nach Fixes neu), B-681 10 (S2 benannt grün), B-1311 2 – jeweils rot am
  benannten Test, Grundlinie grün.
- **Fund-Zähler:** Sprint A 4, Sprint B 3, Sprint C 3 – keiner über 5.
- **Migrationen:** keine. Die echte `pugling.db` und `:5200` blieben unberührt; Rollengänge an einer Kopie auf `:5206`/`:5179`.
- **Nachschau:** B-647 (sauber), B-656 (sauber), B-604 (**Fund → B-1311**). Index am Start: Nachgeschaut 613 von 673.
- **Retro-Vorschläge (keiner gelandet):**
  1. Reviewer-Brief nennt die per `grep` gefundenen Aufrufer einer geteilten Senke, die eine neue Eingabe bekommt (Sprint A).
  2. Reviewer-Brief für eine neue Prompt-Regel nennt die `*Strategy.cs`-Prompts als Gegenstück (Sprint B).
  3. Exit-Codes von `dotnet test` nur ohne Pipe bzw. über `PIPESTATUS` ins Protokoll (Sprint B, Anlass B-1310).
  4. Ein Test klammert die gemeinsamen Kernwörter einer Regel, die an mehreren Textstellen steht (Prompt + Skill), Sprint C, Anlass B-1311.
- **Offene Fragen an den Vater:**
  1. B-656: einmal `homework --child 2` und `create --child 2 --type Cloze --homework <id> --dry-run` im Heimnetz, sobald Friedrichs
     WebUntis-Zugang eingetragen ist – und passt es, dass `plan`/`exam` `--homework` ablehnen (der Lauf hat das konservativ entschieden)?
  2. B-604: sechs Landeskunde-Zuordnungen im Bestand (#17 Tube-Farben, #18 Sehenswürdigkeiten London, #40 Orte in Frankreich/Belgien/Schweiz,
     #95 Australien, #104 Neuseeland, #162 Aboriginal-Begriffe) – umschreiben, zurückziehen oder lassen?
  3. B-681: die Entscheidungen sind stellvertretend gegrillt; das neue Tor hält „keine Rolle `Teacher`, kein `TeacherLink`“ fest. Bestätigen?
  4. B-761: welcher Ablageweg für die Hausaufgaben-Fotos (gemeinsam mit B-684)? Daran hängen B-762 und B-763.
  5. B-745: Anker der Klausurnote gegen den Tageslauf (Migration?), Kommanote → Stufe, `ClearGrade`.
- **Beobachtungen ohne Story:** Die volle Suite dauert im Worktree 6–9 min (früher gut 1 min); die Domänen-`CLAUDE.md` liegt über Budget
  (16 831 / 13 000 B, davon +225 B aus diesem Lauf). `frontend/node_modules` im Worktree ist eine Junction auf den Haupt-Checkout – vor
  `git worktree remove` erst `cmd /c rmdir frontend\node_modules`.

