---
tags: [typ/protokoll, bereich/pm, lerntechnik/birkenbihl, lerntechnik/vokabeln]
---

# PM-Sitzung: Nachtlauf Spur c – Birkenbihl und Vokabel-Übungen

**Datum:** 2026-12-03 (Uhr der Shell: 2026-12-01, abends angestoßen)  ·  **Moderation:** PM
**Teilnehmer:** Creator · Vater (Supervisor) · Sohn (~11, Student) · Entwickler
**Ziel:** Die Satzkarte aus B-650 (Lücke mit Birkenbihl-Zeile, Zielwort ausgeblendet) baubar abliefern und die
Birkenbihl-Aufräumer B-1221/B-1243 mitnehmen; Sprint 2 (B-1222, B-631) nur ohne Halt.

Auftrag: Nachtlauf Spur c, einer von vier parallelen Läufen in eigenen Worktrees. Freigaben 1–12 aus
[nachtlauf.md](nachtlauf.md) gelten, vom Nutzer erteilt. Branch `claude/nachtlauf-2026-12-03-c-af11ce`, vor dem Start
per Fast-Forward auf `main` 46ae88ad gezogen (der Branch stand 37 Commits dahinter; Freigabe 12 liegt nur dort).
Neue Story-Ids nur aus B-1420 bis B-1429. Nicht pushen, nicht mergen.

## Runde 1 — Vorstellung & Feedback

Kein eigener Rollengang vor dem Sprint: der Lauf hat einen vorgegebenen Umfang (B-650 plus zwei Aufräumer), keine
offene Story-Findung. Der Ist-Stand jeder Story wurde stattdessen am Code nachgemessen (unten je Story).

## PM-Synthese & Priorisierung (→ Entwickler)

**Trägt B-650 technisch?** Ja, gemessen: Der Server-Teil (Feld `Gap.Decoding`, Ausblenden, AK 1–5, 7) braucht B-648
nicht; B-648s Code (Faltung `StoredSpellings`, Grundform-Vorschlag, zustandslose Dekodierung `POST creator/birkenbihl/decode`)
liegt auf `main` und dient dem Editor zum Ermitteln. Offen an B-648 ist nur AK 6 (Datenlauf) – nicht Aufgabe dieses Laufs.

**Halt an AK 6 von B-650** (KI-Creator wählt das Wort): Der Agent kann heute schwache Wörter (`--use-weak`) und
Schultest-Sätze (`--schultest`), aber keine Satzkarte erzeugen. Dafür bräuchte es einen Schalter in
`Pugling.Agent.Creator/AgentCommands.cs` (Revier von Spur d, die dort `--mode weakness` für B-739 baut – inhaltlich
eng verwandt) und das Anhängen der Dekodierung in `Drafting/ClozeStrategy.cs` (außerhalb meines Reviers). Dazu eine
Entscheidung, die die Story nicht hergibt: Bekommt jeder `--schultest`-Satz eine Dekodierung, oder gibt es einen eigenen
Schalter? → angehalten und notiert (siehe Abschlussbericht), B-650 bleibt nach dem Bau `in-arbeit`.

| Prio | Story | Größe | Wo | Bemerkung |
| --- | --- | --- | --- | --- |
| P2 | B-650 | L | beides | `geschaetzt` + `Wunsch`, Entscheidungen bestätigt → baubar (Freigabe 8); AK 6 angehalten |
| P3 | B-1221 | S | backend + `laden.py` | `idee` + `Aufräumen` → autonom gegrillt (Freigabe 1) |
| P3 | B-1243 | S | frontend | `idee` + `Aufräumen` → autonom gegrillt (Freigabe 1) |

**Roter Faden:** Die Wort-für-Wort-Zeile kommt beim Kind an, ohne die Lösung zu verraten, und jedes Wort darin hängt an
genau einer Vokabel.

## Sprint 1 — Ziel & Umfang

**Sprint-Ziel:** Der Sohn sieht unter einem Lückensatz die Wort-für-Wort-Zeile mit der deutschen Bedeutung der Lücke,
aber nie das gesuchte Wort – auf keiner Stufe, im Üben wie im Test; der Vater kann die Zeile im Übungsformular
ermitteln und pflegen.
**Umfang:** B-650 (ohne AK 6), B-1221, B-1243.
**Entwickler-Brief:**

- *Quelle der Wahrheit:* `ClozeGaps.WithDecodings` (`backend/Pugling.Api/Exercises/BuiltInExerciseTypes.cs`) ist die
  Senke – beide Cloze-Pfade (Inline-`ItemsOf`, Speicher-`ResolveClozeRefsAsync`) gehen hindurch, bevor
  `PositionPlayService.CardFacets` die Dekodierung bedingungslos ausgibt. Ausgeblendet wird jedes Paar, das eine
  anerkannte Antwort irgendeiner Lücke des Texts oder ein Wort davon schreibt; fehlt das Paar der eigenen Lösung,
  geht keine Dekodierung hinaus; kennt die Projektion die Lösung nicht (Speicherlücke ohne Satzform im Inline-Pfad),
  keine für alle (fail closed). Mit dem Wort geht sein Speicherverweis (der Eintrag nennt das Wort).
- *Guards:* `ValidateConfigAsync` des `ClozeController` prüft die `vocabularyId`s der Dekodierung (wie Birkenbihl,
  B-387); `NormalizeConfig` vergibt Wort-Ids 1..n und streicht `_self`.
- *Vorhergesagte Pflichtzeilen (Freigabe 12):* `docs/openapi/v1.json` (ContractDocumentTests, neues Feld `Gap.decoding`);
  `laden.py` FIELDS `gaps` + `gaps.decoding` (LadenFieldListTests). Keine neue Route (keine Ratsche in
  `EndpointCoverageGuard`), keine neue Beziehung, keine Migration.
- *Reihenfolge:* B-650 Backend → Frontend; B-1221 nach dem Review von B-650 (dieselbe Datei
  `ExerciseControllers.cs`, anderer Controller); B-1243 zuletzt.
- *Testweg:* `ClozeDecodingTests` (neu), `BirkenbihlAnchorTests` (neu), Vitest `BirkenbihlDecoding.test.tsx`,
  `exerciseConfig.test.ts`, `GapDecodingEditor.test.ts`; Rollengang als E2E-Spec.

**Fund-Zähler Sprint 1:** 8 (Halt, siehe unten)

## Iteration 1 — umgesetzt

- **B-650 Backend (API-First):** `Gap.Decoding` (Vertrag, additiv); Senke `ClozeGaps.WithDecodings`; `ClozeController`
  prüft und normalisiert die Dekodierung; `laden.py` FIELDS. Die vorhergesagten Pflichtzeilen trafen ein: `LadenFieldListTests`
  war rot, bis `laden.py` `gaps.decoding` führte (vorhergesagt, ohne Zählung); `docs/openapi/v1.json` zog per
  `ContractDocumentTests` nach.
- **B-650 Frontend:** `BirkenbihlDecoding` („___“ + vorgelesen „Lücke“), `GapDecodingEditor` im Lückentext-Formular
  (`exerciseConfig.tsx`, Hin- und Rückweg).
- **B-1221:** `AnchorAsync` (gefalteter Treffer mit gleicher Bedeutung vor dem Anlegen), Vergleich der Formen im Speicher,
  `laden.py` verknüpft die fehlende Grundform.
- **B-1243:** Vertragstypen im Barrel, eine Dekodier-Anfrage statt N.

**Funde und Zähler** (Freigabe 3/10/11, nur 🟡/🔴 mit Code-/Test-Änderung):

| # | Quelle | Fund | Stufe | Zähler |
| --- | --- | --- | --- | --- |
| 1 | pugling-reviewer | Paar mit Elision/Satzzeichen nicht ausgeblendet → Nachbarkarte verrät die Lösung | 🟡 | 1 |
| 2 | pugling-reviewer | Dekodierung neben dem Wortkasten nennt die zurückgehaltene Bedeutung (B-524) | 🟡 | 2 |
| 3 | pugling-reviewer | Vokabel-Löschen übersieht Lückentext-Dekodierungen (B-387-Muster) | 🟡 | 3 |
| 4 | frontend-reviewer | Knopfname „Zeile entfernen“ doppelt | 🟡 | 4 |
| 5 | frontend-reviewer | Editor-Zustand an `key={i}` | 🟡 | 5 |
| 6 | frontend-reviewer | Satzentwurf folgt geändertem Vorschlag nicht | 🟡 | 6 |
| 7 | frontend-reviewer | veraltete Zeile still (Kind bekommt keine) | 🟡 | 7 |
| 8 | frontend-reviewer | leerer Satz → lokale Meldung statt Sperre | 🟡 | 8 |
| – | Wächter `liveRegions.test.ts` | Hinweis-Region erst mit der Meldung gerendert (an Fund 7) | rot | (über der Grenze) |
| – | LadenFieldListTests | Feldliste ohne `gaps.decoding` | rot | vorhergesagt, ohne Zählung |
| – | Reviewer 🟢 | Kognaten-Satz, Feld-Namen „Bedeutung von …“ | 🟢 | ohne Zählung, behoben |
| – | Reviewer 🟢 | Karte beim Tippen gelöst, Sprache, Rückfrage, Speicher-Ids | 🟢 | ohne Zählung → B-1420 |

## Halt nach Freigabe 3

Mit dem sechsten gezählten Fund (Nr. 6) überschritt der Zähler 5; der Lauf endet mit Sprint 1. Die fünf Frontend-Funde
wurden noch behoben (wie im Präzedenzfall B-648 vom 2026-11-29), weil sie im unfertigen Increment lagen und billig waren;
danach lief nur noch Verifikation (Suite, Vitest, E2E, Mutanten), keine neue Arbeit. **Nicht gelaufen:** Re-Review über
die Fixes, Retrospektive mit Nachschau (`backlog-index.sh`), Sprint 2 (B-1222, B-631). Keine Story wird `abgenommen`.

## Runde 2 — Rollengang (Belege)

Der Rollengang lief als E2E-Spec `frontend/e2e/satzkarte-birkenbihl.spec.ts` gegen einen von Playwright frisch gestarteten
Server (Release, Wegwerf-DB, Ports 5233/5183) nach dem letzten Edit:

- **Vater (Creator/Supervisor):** öffnet den Lückensatz im Bearbeiten-Dialog, „Ermitteln“ füllt die Wort-für-Wort-Zeile aus
  dem Vokabelspeicher, fehlende Bedeutungen nachgetragen, „Übung speichern“ – gelaufen und grün.
- **Sohn (Student):** im Tagestest steht unter „Tom runs ___.“ die Zeile „Tom/Tom · runs/rennt · ___/heim…“, das gesuchte
  Wort nirgends auf der Seite – gelaufen und grün.
- **Regressionszeuge Creator (Birkenbihl):** `birkenbihl-unvollstaendig.spec.ts` grün (Marke, Glosse, Grundform-Vorschlag
  nach B-1243).

Abnahme gibt es trotzdem keine: der Lauf endete am Fund-Zähler, und das Re-Review über die Fixes fehlt.

## Retrospektive

**Nachschau:** nicht gelaufen – der Lauf endete nach Freigabe 3 am Fund-Zähler, bevor die Retro begann. Index-Zahl nicht
erhoben.

Was die eigenen Tore durchgelassen haben, ohne dass ein Mechanismus vorgeschlagen wird (die Retro landet nichts, Freigabe 3):

- Die drei Backend-Funde lagen alle an der **Grenze „was ist ein Wort“** (Elision, Satzzeichen) und an **zwei Nachbarregeln
  derselben Karte** (B-524 Wortkasten, B-387 Löschsperre), die der Brief nicht als Leser der neuen Senke aufgezählt hatte.
  pm-loop Step 4 sagt „grep every other reader of its source, guards included“ – das Greppen der *Leser* von `Decoding`
  fand `CardFacets`, aber nicht die Regel, die dort schon eine andere Größe zurückhält.
- Die fünf Frontend-Funde betrafen ein **neues Bauteil mit eigenem Zustand in einer Liste mit `key={i}`**. Die Liste war
  vorher zustandslos; die Konvention „Schlüssel an der Zeile“ (frontend/CLAUDE.md, B-170) war bekannt, der Brief nannte sie nicht.
- Eine Mutante (M6) war zuerst grün: der Test der Inline-Sperre prüfte einen Fall, den eine andere Bedingung schon abfing.

**Vorschlag (nicht gelandet):** Im Entwickler-Brief je neuer Senke nicht nur ihre Leser, sondern die Regeln nennen, die an
derselben Ausgabe schon etwas zurückhalten (hier: Wortkasten B-524, Löschsperre B-387). Entscheidung beim Vater.

## Abschlussbericht

**Branch:** `claude/nachtlauf-2026-12-03-c-af11ce` (Basis per Fast-Forward `main` 46ae88ad). Nicht gepusht, nicht gemergt.
Commits je Story, siehe `git log 46ae88ad..`.

| Story | Stand | Grund |
| --- | --- | --- |
| B-650 Satzkarte | `in-arbeit`, gebaut ohne AK 6 | Halt am Fund-Zähler (8 > 5); AK 6 wartet auf Spur d und den Vater |
| B-1221 Verankern faltet | `in-arbeit`, gebaut | gegrillt/geschätzt autonom; Halt am Fund-Zähler, kein eigener Reviewer-Lauf |
| B-1243 Editor-Vertragstypen | `in-arbeit`, gebaut | gegrillt/geschätzt autonom; Halt am Fund-Zähler |
| B-1420 (neu) | `idee` | 🟢-Hinweise aus den Reviews, zurückgestellt |
| B-1222, B-631 (Sprint 2) | unverändert | Sprint 2 nicht begonnen (Halt) |

**Testzahlen (echt, nach dem letzten Code-Edit):**

- `dotnet test Pugling.sln -c Release`: 3074/3074 grün (Pugling.Api.Tests). Danach nur noch eine Testdatei geändert
  (`ClozeDecodingTests`, M6-Schärfung), im Debug-Filter grün.
- Vitest voll nach dem letzten Edit: 147 Dateien, 1638/1638 grün (davor 1 rot: Wächter `liveRegions.test.ts`, behoben).
- E2E: `satzkarte-birkenbihl.spec.ts` + `birkenbihl-unvollstaendig.spec.ts` 2/2 grün.
- `test_laden.py`: 17/17 grün.
- Mutanten: 27/27 rot gemessen (M6, A2 im zweiten Lauf).

**Keine Migration.** Merge-Hinweise: Übergabenotiz im geteilten Ordner (`spur-c-uebergabe.md`); `docs/openapi/v1.json`,
`openapi-examples.generated.json` und `docs/api-examples/catalog.md` nach dem Merge neu erzeugen lassen.

**Offene Fragen an den Vater:**

1. **B-650 AK 6:** Soll jeder `--schultest`-Satz des KI-Creators eine Wort-für-Wort-Zeile bekommen, oder braucht die Satzkarte
   einen eigenen Schalter (etwa `--satzkarte`)? Und zählt „hat schon eine Satzkarte“ für jede Lücke mit Zeile zu diesem Wort im
   Katalog oder nur in einem Plan des Kindes? (Bau danach in `AgentCommands.cs`, also nach dem Merge von Spur d.)
2. **B-650, Wortkasten-Stufe:** Der Server schickt auf der Stufe „Wortkasten“ (B-524) bewusst keine Zeile, weil die Bedeutung
   dort das Gefragte ist. Passt das, oder soll die Zeile dort ohne die Bedeutung der Lücke erscheinen?
3. **Retro-Vorschlag** oben: landen oder verwerfen.

## Runde 3 — Antworten der Orchestrierung und Sprint 1b

Am 2026-12-02 beantwortete die Orchestrierungs-Sitzung die offenen Fragen stellvertretend auf Anweisung des Nutzers
(„Beantworte die offenen Fragen der 4 Läufe nach deinen eigenen Empfehlungen“):

1. B-650 AK 6: Kein eigener Schalter, jeder `--schultest`-Satz bekommt die Zeile. „Hat schon eine Satzkarte“ zählt im Katalog.
   Gebaut wird das nach dem Merge von Spur d durch die Orchestrierung → abgeteilt als B-1421.
2. Wortkasten-Stufe ohne Zeile: bestätigt.
3. Retro-Vorschlag: landet die Orchestrierung nach dem Merge in `pm-loop` (dieser Lauf fasst `pm-loop` nicht an).

Danach ein neuer Sprint auf Auftrag des Nutzers, mit neuem Fünfer-Zähler.

## Sprint 1b — Ziel & Umfang

**Sprint-Ziel:** Die Satzkarte, das Verankern und der Birkenbihl-Editor aus Sprint 1 bestehen ein vollständiges Re-Review
und werden abgenommen. Der Sohn sieht die Zeile ohne die Lösung, der Vater pflegt sie ohne Datenverlust.
**Umfang:** B-650 (ohne AK 6), B-1221, B-1243.
**Entwickler-Brief:** Re-Review über den ganzen Diff `46ae88ad..HEAD`: `pugling-reviewer` (B-650-Fixes und B-1221) und
`frontend-reviewer` (B-650-Fixes und B-1243), nacheinander. Funde beheben, dann volle Suite, Vitest, E2E. Pflichtzeilen
werden nicht erwartet: keine neue Route, keine Migration, kein neues Vertragsfeld.

**Fund-Zähler Sprint 1b:** 0
