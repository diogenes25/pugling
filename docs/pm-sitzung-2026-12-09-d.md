# PM-Sitzung: Nachtlauf Spur d – Tipp, Formel, Lückentext

**Datum:** 2026-12-09  ·  **Moderation:** PM (autonomer Backlog-Lauf, Spur d von vier parallelen)
**Teilnehmer:** Creator · Vater (Supervisor) · Sohn (~11, Student) · Entwickler
**Ziel:** Fünf kleine Defekte und Aufräumer rund um Tipp-Abruf, Formeln und Lückentext am Code prüfen und bauen.
**Branch:** `claude/nachtlauf-2026-12-09-d-b6f52a` (Worktree), Basis `cefb46a4`.

Rahmen: Freigabe aus [docs/nachtlauf.md](nachtlauf.md) und [Backlog-README](backlog/README.md) „Der Backlog-Lauf" – nur
`Defekt`/`Aufräumen` allein grillen, nichts pushen, nicht nach `main`. Reviere der Nachbarspuren: a = `SohnPractice.tsx`,
Tagesliste, Truhe (B-1562/1563/1567/1568); b = B-586; c = Hausaufgaben-Fotos. Neue Story-Ids dieser Spur: B-1600–B-1609.

## Refinement — am Code reproduziert

Jede der fünf Stories stand auf `idee`; vor dem Grillen am Code nachgestellt (Memory „Backlog gegen Code prüfen").

| Story | Befund am Code | Ergebnis |
| --- | --- | --- |
| [B-1510](backlog/B-1510-gefuellte-luecke-zeigt-formel-roh.md) | `ClozePrompt.tsx:69-79` setzt `{answer}` roh und `aria-label` `${label}: ${answer}` | reproduziert (Lesen) |
| [B-1542](backlog/B-1542-tipp-abruf-raender.md) | Punkt 1: neuer Test `TippAbrufWettlaufTests` rot mit **500** (Regelaufgabe, keine Lernkarte schreibt die Zeile vorher). Punkt 2: der Client fragt nur die gezeigte Karte (`SohnPractice.tsx:554`), und der Cursor gewinnt (`PositionPracticeController.cs:609-610`) | Punkt 1 reproduziert, Punkt 2 nicht im echten Weg |
| [B-1530](backlog/B-1530-ziel-loeschen-gegen-vorstufe-anlegen.md) | neuer Test `ZielLoeschenWettlaufTests` rot: `DELETE T` neben `POST X {target: T}` antwortet **500** | reproduziert |
| [B-1541](backlog/B-1541-fachzuordnung-reihenfolge-einheitlich.md) | `SchoolHomeworkService.cs:235-238` Rohname zuerst, `SchoolTimetableService.cs:45-47` Langname zuerst | reproduziert (Lesen) |
| [B-1543](backlog/B-1543-tipp-und-formel-feinschliff-frontend.md) | Punkte 1–2 liegen in `SohnPractice.tsx` (Revier Spur a) → abgetrennt nach B-1600; 3–5 am Code bestätigt | verengt auf 3–5 |

Die Entscheidungen stehen je Story unter „Entscheidungen".

## Sprint 1 — Ziel & Umfang

**Sprint-Ziel:** Kein gleichzeitiger Klick endet in einem 500 (Tipp-Abruf des Sohns, Ziel löschen des Creators), und der
Vater sieht eine Formel in Lücke und Editor-Vorschau so gesetzt, wie das Kind sie sieht.
**Umfang:** B-1542, B-1530, B-1541, B-1510, B-1543 (fünf).

**Entwickler-Brief:**

- **Quelle der Wahrheit:** Fortschrittszeile `PositionItemProgress` (Unique Position/Übung/Item) für B-1542; FK
  `Exercise.BuildTargetExerciseId` (`NoAction`) und die Bau-Pfad-Sperre aus B-860 (`BuildPathLockAsync`) für B-1530;
  `SchoolHomeworkService.SubjectIdsByNameAsync` als gemeinsame Fachliste für B-1541; `MathText`/`spokenMath` für B-1510.
- **Senke B-1542:** der Stempel `HintedOn` – einziger Schreiber im Tipp-Weg ist `Hint`; zweiter Schreiber derselben Zeile ist
  `Review`/`ApplyReview` (dieselbe Klasse dort, nicht in dieser Story → eigene Story B-1601). Reparatur nach Vorbild
  `ExerciseRatingsController` (Tracker leeren, neu lesen, stempeln).
- **Senke B-1530:** `Delete` nimmt dieselbe Sperre wie Anlegen/Bearbeiten mit Ziel; Nachbar-Leser des Ziels: `BuildPathProblemAsync`
  (prüft Existenz des Ziels → `invalid_reference`). Nachbar mit derselben Form, nicht gesperrt: Positions-Anlage gegen
  `ExerciseUsageQueries` (eigene Story B-1602, ungeprüft).
- **B-1541:** eine gemeinsame Regel, Rohname zuerst (B-1444 Entscheidung 1); die Anzeige-Regel der Hausaufgabe bleibt.
- **Guards:** kein neuer Fehlercode, keine neue Route, kein neuer Routen-Parametertyp, keine Datumsangabe in Meldungen.
- **Migration:** keine. **Vertrag:** unverändert.
- **Testweg:** Integrationstests (Wettläufe in Runden wie `AufbauStufeWettlaufTests`), Vitest für `ClozePrompt`/
  `FormelVorschau`/`exerciseConfig`; Mutanten-Probe nach dem letzten Edit; Rollengang über E2E auf eigenen Ports.

## Verlauf

- Worktree eingerichtet, `frontend/node_modules` als Junction auf den Haupt-Checkout.
- Refinement committed (`7e28f7d6`); neue Stories B-1600 (Tipp-Knopf, abgetrennt aus B-1543, wartet auf Merge Spur a),
  B-1601 (Review doppelt auf frischer Karte), B-1602 (Übung löschen gegen Position anlegen), alle `idee`.

## Iteration 1 — umgesetzt

**Backend (API-First, kein Vertragsbruch, keine Migration):**

- B-1530: `ExerciseControllerBase.Delete` nimmt die Bau-Pfad-Sperre aus B-860 um Vorstufen-Prüfung und Löschen und
  bestätigt sie nach dem Speichern.
- B-1542: der Tipp-Stempel wandert nach `PositionPlayService.StampHintAsync`; ein verlorenes Einfügen leert den Tracker,
  liest die Zeile des Gewinners und stempelt sie.
- B-1541: eine Regel `SchoolHomeworkService.SubjectIdFor` (Kürzel/Rohname zuerst, dann Langnamen) für Hausaufgabe und
  Stundenplan.

**Frontend:**

- B-1510: `ClozePrompt` setzt die Antwort einer gefüllten Lücke mit `MathText`, ihr Name liest sie über `spokenMath`.
- B-1543 (3–5): `aria-describedby` an Lückentext/Anweisung/Lesetext/Schreibauftrag (Lückentext-Feld bekam dabei ein
  verbundenes `<label>`), `FormelVorschau luecken` zeichnet `{{n}}` als Lücke des Kindes, `engines.node >=22.12.0`.

**Verifikation:** `dotnet test Pugling.sln -c Release` → **3446 bestanden, 0 fehlgeschlagen**, `exit=0` (18 min 37 s, vier
Spuren parallel). Vitest → **1892 bestanden** (166 Dateien), `exit=0`; `tsc -b` sauber.

## Review

- `pugling-reviewer`: kein 🔴. 🟡 Kommentar zur Verwendungsprüfung außerhalb der Sperre (→ B-1602 genannt) und Vorbehalt
  am `ChangeTracker.Clear()` im geteilten Dienst (Summary + Warum-Kommentar) – beide nachgezogen. 🟢 Klassen-Summary des
  Stundenplans und Testdoku „stamped“ korrigiert; `deleteBuildLock is not null` (immer wahr) und der breite
  `catch (DbUpdateException)` bleiben als nicht blockierende Aufräumhinweise (Muster wie `ExerciseRatingsController`).
- `frontend-reviewer`: 🔴 die neue E2E-Zeile erwartete „Lücke 1: Formel“, die einzige Lücke bleibt aber die gefragte
  („gesuchte Lücke: Formel“) – im Test behoben, bevor sie lief. 🟡 `role="img"`/`button` verbergen das MathML der Lücke:
  bewusst so gelassen und am Code begründet (der Name sagt „Formel“, Wortbank und Ergebnisliste nennen welche). 🟢
  `FormelVorschau` nimmt den Lückennamen jetzt aus `t("play.gap")`; Fund außerhalb des Diffs → B-1603.
- Zähler Freigabe 3 (behebbare Funde im Increment): 1 (der E2E-Fund) – unter fünf.

**Mutanten-Probe** (nach dem letzten Code-Edit, Debug, Mutantendatei im Ordner `nachtlauf-2026-12-09-d` des Scratchpads,
Stand `7e28f7d6` + Arbeitsbaum, 2026-12-10 00:21, Grundlinie nach dem Zurückspielen grün):

| Mutante | Stelle | erwartet | gemessen |
|---|---|---|---|
| 1530-AK1-ohne-Sperre | `ExerciseControllerBase.cs:644` | red | red |
| 1530-AK2-ohne-Commit | `ExerciseControllerBase.cs:652` | red | red |
| 1542-AK1-ohne-catch | `PositionPlayService.cs:1160` (`if (itemIndex != 12345) throw;`; erste Fassung `throw;` war `ungemessen`, CS0162) | red | red |
| 1542-AK2-Stempel | `PositionPlayService.cs:1169` | red | red |
| 1541-AK1-Langname-zuerst | `SchoolTimetableService.cs:45` | red | red |
| 1541-AK2-ohne-Langname | `SchoolHomeworkService.cs:248` | red | red |
| 1510-AK2-Name-roh | `ClozePrompt.tsx:69` | red | red |
| 1510-AK1-Span-roh | `ClozePrompt.tsx:86` | red | red |
| 1510-AK3-Knopf-roh | `ClozePrompt.tsx:76` | red | red |
| 1543-AK1-Text / Anweisung / Lesetext / Schreibauftrag | `exerciseConfig.tsx:578/599/610/635` | red | red (je einzeln) |
| 1543-AK2-unzerlegt | `FormelVorschau.tsx:34` | red | red |
| 1543-AK2-Name | `FormelVorschau.tsx:37` | red | red |
| 1543-AK2-Cloze-ohne-luecken | `exerciseConfig.tsx:579` | red | red |

## Runde 2 — Rollengang / Abnahme

Server nach dem letzten Edit von Playwright selbst gestartet (Wegwerf-DB, Ports 5234/5184):
`formel`, `lueckentext-am-handy`, `nacharbeit`, `nacharbeit-bis-erledigt`, `uebungstypen` → **8 passed**, kein `failed`.

- **Vater/Creator — abgenommen:** „Ich tippe im Lückentext-Editor eine Formel, und darunter steht der Satz mit ‚…‘ statt
  `{{1}}`, die Formel gesetzt. Im Testmodus wähle ich ½, und in der Lücke steht ½ als Bruch.“ (`formel.spec` Schritte 1, 3.)
  Fachzuordnung (B-1541) nur über den Integrationstest mit dem WebUntis-Fake – an den echten Schulen kommt der Fall nicht vor.
- **Sohn — Regressionszeuge:** `formel.spec` (Formel-Karte), `lueckentext-am-handy`, beide Nacharbeits-Specs grün; der
  Doppelabruf des Tipps (B-1542) ist nicht klickbar, der Wettlauf-Test fährt ihn gegen den echten Server. Die gefüllte
  Formel-Lücke in der Nacharbeitsrunde (span-Form) ist nur per Vitest belegt – ein Mensch müsste eine Nacharbeit mit
  Formel-Lücke spielen.
- **Creator — Regressionszeuge:** `uebungstypen.spec` grün; der Löschen-Wettlauf (B-1530) läuft im Integrationstest.

## Retrospektive

**Nachschau:** B-638, B-223 und B-1461 (Herkunft der Funde dieses Sprints) nachgesehen, `nachgeschaut: "2026-12-10"`
gesetzt. Entkommen: B-638 → B-1510 und B-1603, B-223 → B-1542, B-700 → B-1530 (je `entgangen_bei`); B-1461 sauber.
Index: Nachgeschaut 638 von 735 abgenommenen.

- **Was unsere Tore verpasst hätten:** (1) Die neue E2E-Zeile erwartete den Namen „Lücke 1: Formel“; die einzige Lücke bleibt
  aber die gefragte. Der Vitest-Fall prüfte nur eine nicht gefragte Lücke – gefangen vom `frontend-reviewer`, bevor die Spec
  lief. (2) Ein Python-Heredoc schrieb `\f` (Form-Feed) in `formel.spec.ts`; das Tor `steuerzeichen.test.ts` deckt `e2e/`
  ab und hätte es im Vitest-Lauf gemeldet, gefunden habe ich es vorher beim Lesen. (3) Ich hatte „`onGap` hat keinen
  Aufrufer“ ins Protokoll geschrieben – ein `grep` auf den Komponentennamen traf die mehrzeilige JSX nicht; korrigiert,
  bevor es zählte. (4) Die volle Suite schrieb 16 Doku-Captures nur mit anderen Zeilenenden um; zurückgesetzt, nicht committet.
- **Von außen kam nichts** (keine Anmerkung, kein Nutzerbefund).
- **Prämisse geprüft:** `frontend/src/steuerzeichen.test.ts:11` liest `../e2e/**/*.ts` – das Memory „e2e prüft nichts“ war
  veraltet und ist korrigiert.
- **Eine Änderung an einem Mechanismus:** keine neue. Begründung: (1) hat der Review gefangen, und eine Regel „jede Lücke
  gefragt und nicht gefragt testen“ wäre eine Prosa-Regel für einen Baustein; (2) hält das bestehende Tor; (3) und (4) sind
  Werkzeug-Handgriffe ohne Wirkung auf das Increment. **Kein neues Tor → kein Halt aus diesem Grund.**

## Abschlussbericht Spur d

- **Abgenommen:** B-1530, B-1542 (Punkt 1; Punkt 2 entschieden „bleibt“), B-1541, B-1510, B-1543 (Punkte 3–5).
- **Neu angelegt (idee):** B-1600 (Tipp-Knopf, aus B-1543 abgetrennt, `wartet_auf` Merge Spur a), B-1601 (Review doppelt auf
  frischer Karte), B-1602 (Übung löschen gegen Position anlegen), B-1603 (Lernstand-Verlauf zeigt Formel roh).
- **Branch:** `claude/nachtlauf-2026-12-09-d-b6f52a`, Basis `cefb46a4`; letzter Commit siehe `git log` (je Story ein Commit
  nach `7e28f7d6`). Nicht gepusht, nicht gemergt.
- **Tests:** Suite 3446/3446 (`exit=0`), Vitest 1893/1893, E2E 8/8 ausgewählte Specs (nicht die volle E2E-Suite).
- **Migrationen:** keine. **Vertrag:** unverändert.
- **Reviere:** keine Datei der Spuren a–c angefasst; `SohnPractice.tsx` bewusst ausgespart (B-1600).
  Merge-Hinweis: `docs/backlog/INDEX.md` ändert sich in jeder Spur; `SchoolHomeworkService.cs` (B-1541) liegt nahe am
  Revier der Spur c (Hausaufgaben-Fotos), geändert nur `MatchSubject`/`SubjectIdFor`.
- **Offene Fragen an den Vater:** keine aus dieser Spur.
- **Halt:** nach Sprint 1 – die fünf Stories des Auftrags sind abgenommen; B-1601–B-1603 sind `idee` und wären der nächste
  Sprint.
