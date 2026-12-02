---
tags: [typ/protokoll, bereich/pm, bereich/katalog, lerntechnik/vokabeln]
---

# PM-Sitzung: Nachtlauf e 2026-12-03 (Größe einer Vokabelübung)

**Datum:** 2026-12-02 (Uhr des Rechners; Lauf „2026-12-03-e“)  ·  **Moderation:** PM (Nachtlauf, unbeaufsichtigt, Spur e von vier)
**Teilnehmer:** Creator · Vater (Supervisor) · Sohn (~11, Student) · Entwickler
**Auftrag:** [nachtlauf.md](nachtlauf.md#der-auftragstext), Freigaben 1–12 (13 steht ebenfalls im Text), Spur e: Sprint 1 = B-596,
danach Schluss. Worktree `.claude/worktrees/nachtlauf-2026-12-03-e-12832e`, Branch `claude/nachtlauf-2026-12-03-e-12832e`, Basis `main`
`52001d4a`. Nichts gepusht, nichts nach `main`. Neue Story-Ids nur aus B-1450 bis B-1459.

## Runde 1 — Tragfähigkeit von B-596

- Stufe `geschaetzt`, `art: Wunsch`, Entscheidungen 1–9 am 2026-11-19 bestätigt (Verlauf) → baubar nach Freigabe 8.
- Größe L laut Story; gegen den Code nachgesehen: vier Creator-Schreibwege (`ExerciseControllers.cs` POST/PUT über die Basis,
  `refs-from-tags`, `POST …/items`), ein Zuweisungsweg (`PlanPositionsController.Create`), zwei Erzeuger (`laden.py`, KI-Creator),
  eine Rückfrage im Vater-Web (`PlanPositions.tsx` → `AddPosition`). Jeder Teil S–M, zusammen L. **Nicht geteilt**: eine Teilung
  brächte genau den Zwischenstand, den Entscheidung 8 verbietet (Server scharf, Erzeuger alt).

## Sprint 1 — Ziel & Umfang

**Sprint-Ziel:** Der Creator kann keine Vokabelübung mehr über 10 Wörter wachsen lassen (an keinem der vier Schreibwege), und der Vater
weist eine Liste unter 5 Wörtern nur noch nach einer ausdrücklichen Rückfrage zu – ohne dass eine gespielte Bestandsübung unspeicherbar
wird oder die Wiederholung schwacher Wörter (bis 25) bricht.
**Umfang:** B-596.

**Entwickler-Brief** (vor dem ersten Edit):

- *Quelle der Wahrheit:* `VocabularyLimits.MinWords = 5`/`MaxWords = 10` neben `VocabularyConfig`
  (`Pugling.Contracts/Exercise/ExerciseConfigs.cs`); `laden.py` dupliziert mit Verweis, der KI-Creator liest die Konstanten.
- *Senke Obergrenze:* ein Prädikat `nachher > MaxWords && nachher > vorher` in `VocabularyController`; verdrahtet über einen neuen
  Basis-Haken (POST mit vorher = 0, PUT nur mit Payload-Items, vorher = Tabellenzeilen), `POST …/items` (vor dem Auflösen, damit kein
  Store-Eintrag entsteht), `refs-from-tags` (nach der Null-Treffer-Prüfung, Meldung nennt die Trefferzahl). `ExerciseItemService`
  bleibt unberührt (AK 9).
- *Drei Nachbarn je Senke:* weitere **Schreiber** der Item-Tabelle: `Seed.cs:143` (Seed, nicht Creator-Route → ausgenommen wie die
  Review), `WeakWordReviewService` (ausgenommen, Entscheidung 6), `PATCH …/items` (tauscht, ändert die Zahl nicht), `DELETE` (kürzt).
  Weitere **Schreiber von Positionen**: `WeakWordReviewService`, `ClassTestPrepService`, Seed – die Untergrenze greift laut
  Entscheidung 4 nur an `PlanPositionsController.Create`; der Plan-Assistent (`wizardFinish.ts`) geht über dieselbe Route und bekommt
  die Server-Meldung. Bestehende **Zurückhalter** am Zuweisen: `IsUnfilledAsync` (`exercise_empty`) läuft zuerst – eine leere Übung
  bleibt `exercise_empty`, nicht „zu kurz“; am Item-Weg die Doppel-Sperre und die Verschiebe-Sperre (409) – die Obergrenze prüft vor ihnen.
- *Fixtures:* Die Untergrenze trifft ~90 Zuweisungen in 32 Testdateien mit Zwei-Wort-Übungen. Statt jeder Datei: ein Schalter
  `Exercises:MinWordsOnAssignEnabled` (Vorgabe `true`), den die Test-Factory und die Playwright-Server auf `false` setzen – Vorbild
  `RateLimiting:LoginEnabled`. Die AK-7-Tests schalten ihn per `WithWebHostBuilder` wieder ein. Die **Obergrenze** hat keinen Schalter;
  Bestandstests mit mehr als 10 Wörtern über die Creator-Route werden einzeln nachgezogen (Zahl erst nach dem ersten Lauf bekannt –
  nicht vorhergesagt, zählen nach Freigabe 11).
- *Guard-Checkliste:* kein neuer Fehlercode (`validation_error`), keine neue Route, kein neuer Routenparameter-Typ → keine Ratsche
  (`FullRunTouchedActions` unverändert vorhergesagt). Neues Vertragsfeld `CreatePositionDto.AllowShortList` (letzter optionaler
  Parameter) → Frontend-Typen neu erzeugen; `DocsCaptureTests` können das Feld in `docs/api-examples` spiegeln (Pflichtzeile, vorhergesagt).
  `ConventionGuardTests`: Meldungstexte englisch.
- *Migration:* keine (Request-Feld, Konstanten).
- *Vater-Web:* Die Rückfrage kommt **nach** der Ablehnung des Servers: ist die gewählte Übung eine Vokabelübung mit `itemCount < 5`,
  bietet das Hinzufügen-Panel nach dem `400` „Trotzdem zuweisen (kurze Liste)“ an und sendet `allowShortList: true`. So bleibt der Server
  die einzige Stelle der Regel, und die E2E-Server (Schalter aus) laufen unverändert.
- *Reihenfolge:* Erzeuger (`laden.py`, KI-Creator) vor dem Server im selben Branch.

## Verlauf

### Iteration 1 — Bau

- Erzeuger zuerst: `laden.py` `sized_sections` (Teilen in ⌈n/10⌉ gleich große Teile „(Teil i/k)“, kurzen Abschnitt an den Nachbarn
  hängen, ganze Unit unter 5 bleibt); KI-Creator mit Grenzen je Typ. Dann Server (Obergrenze an vier Schreibwegen, Untergrenze am
  Zuweisen), Vertrag `AllowShortList`, Vater-Web-Rückfrage, Testnaht.
- Erster voller Lauf (Release): **62 rot von 3164** in acht Klassen (CreatorAgent 43, VierWochen 6, VorbereitungsPflicht 6,
  Foerder 2, Homework 2, ChildSubjectLevel 1, SubjectLevelEndpoint 1, TowerGame 1). Alle aus zwei gewollten Verhaltensänderungen,
  aber **nicht mit Datei und Zeile vorhergesagt** (Freigabe 13 greift nicht, der Brief nannte sie ausdrücklich „zählen nach 11“).

### Fünfer-Zähler (Freigaben 3/10/11/12/13)

Gezählt je Ursache, nicht je Test (die mildeste vertretbare Lesart; je Test stünde der Zähler weit höher):

| # | Fund | Herkunft | Behebung | Zählt |
|---|---|---|---|---|
| 1 | Bestands-Fixtures mit mehr als 10 Wörtern über die Creator-Route (VierWochen, VorbereitungsPflicht, TowerGame, ChildSubjectLevel, SubjectLevelEndpoint) | roter Bestandstest | `TestApi.CreateLongVocabExerciseAsync`/`AppendVocabItemsAsync`, Aufrufer umgestellt | ja (11) |
| 2 | Agent-Entwürfe und `--count 3` für Vokabeln unter der neuen Untergrenze (CreatorAgent, Foerder, Homework) | roter Bestandstest | Entwürfe auf 5 Wörter, `Request`-Vorgabe je Typ | ja (11) |
| 3 | Klausur/Plan teilen eine Anzahl über Typen – Vokabeln bekämen 3 | Selbst-Fund | `DraftRules.ClampCount` in Exam-/PlanPlanner | ja (11) |
| 4 | Schwelle der festen Buchliste auf 5 gehoben brach Wortlisten-Tests; zurückgenommen, statt dessen nur die Obergrenze für feste Listen (Entscheidung 5) | roter Test gegen eigenen Code | `VocabularyStrategy`/`DraftRules.Bounds(enforceMin)` | ja (11) |
| 5 | `PlanPlanner.BookListPosition` setzt `AllowShortList` nicht | `pugling-reviewer` 🟡 | nicht behoben → B-1450 | ja (10) |
| 6 | `PlanAssigner` bricht an kurzer Liste mitten im Lauf ab | `pugling-reviewer` 🟡 | nicht behoben → B-1451 | ja (10) |
| – | Testnaht verdeckt 5/6 | `pugling-reviewer` 🟡 | dieselbe Ursache wie 5/6 (fehlender Test), nicht doppelt gezählt | – |
| – | Meldung `refs-from-tags`, `IConfiguration`, Rückfrage-Heuristik, JSDoc, eigener Fehlercode | `pugling-reviewer` 🟢 | ohne Zählung → B-1452 | nein |
| – | `docs/api-examples`/`openapi` neu geschrieben | DocsCapture | vorhergesagt, ohne Zählung | nein |

**Stand 6 > 5 → der gesamte Lauf endet hier** (Freigabe 3). Nicht mehr gelaufen: Behebung von 5/6, Mutanten-Proben,
`frontend-reviewer`, Re-Review, Rollengang am Kopie-Server.

## Abnahme

Keine. B-596 bleibt `in-arbeit` (`wartet_auf` gesetzt). Ohne Rollengang und ohne rote Probe keine Abnahme – die Server-Regel ist
durch `VocabWordLimitTests` (13 Fälle) grün belegt, nicht rot.

## Retrospektive

- **Nachschau:** Die Untergrenze war die laute Hälfte (~90 Zuweisungen), die Obergrenze die leise: die Testnaht hat erstere
  entschärft, aber gerade dadurch die beiden Agent-Zuweisungswege (Funde 5/6) aus jeder Messung genommen. Eine Testnaht, die eine
  Regel global abschaltet, braucht im Brief eine Zeile „welcher Zuweisungsweg läuft jetzt ungeprüft“ – die drei-Nachbarn-Suche
  hatte die Schreiber von Positionen im **Server** gelistet, nicht die **Agent**-Aufrufer derselben Route.
- **Zähler:** Fixture-Anpassungen einer gewollten Verhaltensänderung haben den Lauf vor dem ersten Review auf 4 gebracht. Nach
  Freigabe 13 wären sie frei gewesen, hätte der Brief jede Datei und Zeile vorhergesagt – bei 62 Tests in 8 Klassen ist das erst nach
  einem Messlauf möglich. **Vorschlag (nur Vorschlag):** einen Mess-Lauf vor dem Brief erlauben, dessen rote Tests der Brief dann
  mit Datei und Zeile vorhersagt.
- **Werkzeug:** `./node_modules/.bin/eslint` fehlt im Worktree; Lint nicht gelaufen.

## Abschlussbericht

- **B-596** — **angehalten**, bleibt `in-arbeit`: Server-Regel, Erzeuger und Vater-Web-Rückfrage gebaut und grün; Halt nach dem
  ersten Review (Fünfer-Zähler 6). Offen: B-1450, B-1451 (🟡), B-1452 (🟢), Mutanten-Proben, `frontend-reviewer`, Rollengang.
- **Neu angelegt:** B-1450 (Planer weist kurze Buchliste nicht zu), B-1451 (`assign` bricht an kurzer Liste mitten im Lauf ab,
  Frage an den Vater), B-1452 (Feinschliff).
- **Branch:** `claude/nachtlauf-2026-12-03-e-12832e`, ein Commit auf `52001d4a` (Hash im Commit-Log). Nichts gepusht, nichts nach `main`.
- **Tests (gemessen):** `dotnet test Pugling.sln -c Release` 3178/3178 grün; Vitest 149 Dateien / 1679 Tests grün; `tsc -b` 0;
  `test_laden.py` grün (7 neue Fälle); `dotnet format whitespace --verify-no-changes` 0; Build 0 Warnungen.
  **E2E nicht gelaufen** (Halt); rote Proben keine.
- **Migration:** keine.
- **Offene Fragen an den Vater:**
  1. Darf der unbeaufsichtigte `assign` eine Liste unter 5 Wörtern selbst freigeben (`--kurze-liste`), oder nur der Vater im
     Vater-Web? (B-1451)
  2. Eigener Fehlercode für „Liste zu kurz“ statt `validation_error` (wiche von Entscheidung 4 ab)? (B-1452)
  3. Zähler-Lesart: Zählen die Fixture-Anpassungen einer gewollten Verhaltensänderung je Ursache (so hier) oder je Test? Und soll
     ein Mess-Lauf vor dem Brief erlaubt sein, damit Freigabe 13 auch bei vielen Tests greift?
  4. `laden.py` erneut über schon geladene Bücher laufen lassen ändert die Titel geteilter Abschnitte und legt neue Übungen an – nur
     bewusst starten.
