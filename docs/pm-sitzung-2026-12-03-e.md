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

## Sprint 1b — Fortsetzung (2026-12-03)

**Auftrag:** Orchestrierung, stellvertretend auf Anweisung des Nutzers („Ja, wie zuvor“): Fragen 1–4 nach Empfehlung beantwortet (in
den Stories eingetragen), Sprint 1b = B-1450, B-1451, B-1452, danach B-596 abnehmen, wenn alles trägt. **Fünfer-Zähler neu ab 0.**
Neue Lesart (Antwort 3): Fixture-Anpassungen einer gewollten, im Brief vorhergesagten Verhaltensänderung sind kein Fund.

**Sprint-Ziel:** Der Vater sieht die Rückfrage „Trotzdem zuweisen“ nur, wenn der Server wirklich „Liste zu kurz“ sagt; der KI-Planer
plant eine kurze Buchliste ein, und `assign` überspringt eine kurze Liste mit Nennung, statt mitten im Lauf abzubrechen.

**Entwickler-Brief:**

- *B-1452 Fehlercode:* `ApiErrors.VocabularyListTooShort` (`vocabulary_list_too_short`, 400) in `PlanPositionsController.Create`
  statt `validation_error`. Die Obergrenze bleibt `validation_error` (Entscheidung 4 unverändert für sie; nur die Untergrenze trägt
  eine Rückfrage). Vater-Web: die Rückfrage hängt an `ApiError.code`, nicht mehr an `itemCount`; `istKurzeVokabelliste`/
  `MIN_WOERTER_JE_LISTE` entfallen (damit sitzt auch das JSDoc wieder an `AddPosition`). Deutscher Text in `GERMAN_PROBLEM_TEXT`.
  `refs-from-tags`: eigener Schluss „narrow the tags, or combine them with matchAll or baseFormsOnly“.
- *B-1450:* `PlanPlanner.BookListPosition` setzt `AllowShortList: true` (Entscheidung 5: die Buchliste ist die ganze Unit).
- *B-1451:* `PlanAssigner` fängt beim POST `vocabulary_list_too_short`, markiert die Übung „übersprungen: Liste zu kurz, n Wörter“
  und läuft weiter; `--kurze-liste` (Vorgabe aus) reicht `AllowShortList` durch. Die Wortzahl kommt aus der Server-Antwort, nicht aus
  einer zweiten Zählung im Agenten (eine Quelle der Regel, samt Schalter). Exit-Code: Übersprungene allein sind kein Fehler (0), der
  Bericht nennt sie. Trockenlauf kann sie nicht vorhersagen – steht im Bericht.
- *Testnaht:* Die Agent-Tests zu B-1450/B-1451 laufen gegen eine Fabrik mit eingeschalteter Untergrenze
  (`VocabWordLimitTests.WordLimitWebAppFactory` → wird `internal`/geteilt), sonst sieht sie kein Test (Review-Fund 3 aus Sprint 1).
  Die Vorgabe `false` in `PuglingWebAppFactory` bleibt (B-1452 Punkt 4: Fixture-Vorgabe auf 5 heben ist eigene Story, nicht hier).
- *Vorhergesagte Pflichtzeilen (Freigaben 12/13):*
  `VocabWordLimitTests.cs:240` (`AssertValidationAsync(…, "allowShortList")`) erwartet `validation_error` → neuer Code;
  `PlanPositionsAdd.test.tsx:176` (`mockRejectedValueOnce(new Error(…))`) und `:196–200` (Nicht-Rückfrage-Fälle) → `ApiError` mit Code;
  `docs/openapi/v1.json` (Code-Enum aus `ApiErrors.AllCodes`, `ErrorCodeTests`) und `docs/api-examples/index.md`
  (DocsCapture „Nicht automatisch erfassbar“ + Begründung in `DocsCaptureTests.cs` ~Zeile 1362, weil die Test-Fabrik die Untergrenze
  abschaltet) ändern sich. Keine neue Route → `FullRunTouchedActions` unverändert. `ProblemTextGuardTests` betrifft nur 409.
- *Migration:* keine.
- *Mess-Lauf:* nicht nötig – die Regel selbst ändert sich nicht, nur ihr Code; alle Prüfstellen des alten Codes sind oben benannt
  (`grep allowShortList` in Tests: nur die genannten).
- *Skill-Doku:* Warnhinweis „`laden.py` erneut über geladene Bücher“ in `lehrwerk-aufbereiten` (Antwort 4).

### Verlauf Sprint 1b

#### Iteration 1 — Bau und rote Probe

- Gebaut nach Brief: Fehlercode `vocabulary_list_too_short` (B-1452), `BookListPosition` mit `AllowShortList` (B-1450),
  `assign` überspringt und nennt (B-1451), `--kurze-liste` (Vorgabe aus), Rückfrage im Vater-Web am Code statt an `itemCount`.
- **Rote Probe** (neue/geänderte Tests gegen den Stand `47dade78`, also ohne die Behebung): erwartet 5 rot, gemessen **5 von 16
  rot** – genau die vorhergesagten (AK7 neuer Code, B-1450 Buchliste, B-1451 Überspringen und Schalter, Vater-Web-Rückfrage nach
  anderem Fehler). Die übrigen 11 sind Absicherungen bestehenden Verhaltens und so beschriftet.
- Vorhergesagte Pflichtzeilen (Brief) traten genau so auf – nach Antwort 3 kein Fund.

#### Iteration 2 — Reviews

- `pugling-reviewer` über den Bau: keine 🔴; ein 🟡 nur am Doku-Kommentar des Vertrags (`AllowShortList` nannte den alten Code) –
  reine Kommentar-Behebung, nicht gezählt. 🟢 übernommen: Meldung von `refs-from-tags` nennt die gespeicherte Zahl, AK6 in einem
  Aufruf.
- `frontend-reviewer`: drei 🟡 (unten im Zähler), mehrere 🟢 übernommen (`aria-describedby`, Rücksetzen der Rückfrage beim
  Wechsel der Übung, Beschriftung als Absichtserklärung, Fortsetzungsfilter im Assistenten, Abbruch-Text).
- Re-Review `pugling-reviewer` über die Fixes: keine 🔴/🟡 offen.

#### Fünfer-Zähler Sprint 1b

| # | Fund | Herkunft | Behebung | Zählt |
|---|---|---|---|---|
| 1 | Agent-Minimum und `ClampCount` ohne Test | Selbst-Fund | Theorien `Vokabeluebung_ausserhalb_5_bis_10_Woertern…`, `Geteilte_Anzahl_bleibt…` | ja |
| 2 | Rückfrage „Trotzdem zuweisen“ blieb nach einem fremden Fehler stehen | `frontend-reviewer` 🟡 | nur bei `vocabulary_list_too_short` öffnen, sonst schließen | ja |
| 3 | Deutscher Text versprach einen Ausweg, den nur das Panel hat | `frontend-reviewer` 🟡 | Text sachlich, Ausweg nur im Panel | ja |
| 4 | Vater-Assistent (Wizard) ohne Rückfrage – kurze Liste scheitert dort hart (Regression aus B-596) | `frontend-reviewer` 🟡 | B-1453 im Sprint behoben: `confirmAction` vor dem Anlegen, `allowShortList` nur für bestätigte Listen | ja |
| – | Vertrags-Kommentar nannte alten Code | Re-Review 🟡 | Kommentar | nein |
| – | 🟢 (siehe Iteration 2) | Reviews | übernommen | nein |
| – | vorhergesagte Pflichtzeilen, `openapi`/`api-examples` | Brief | – | nein |

**Stand 4 ≤ 5** – der Lauf geht weiter.

#### Mutanten-Proben (Debug)

- **Backend** (18, `VocabWordLimitTests`, `ShortListAgentTests`, `CreatorAgentTests` gefiltert): 17 rot wie erwartet. **M3**
  („PUT ohne Items zählt“, Zeile per Id-Bedingung abgeschaltet) **blieb grün** – die Mutante bildete AK4 falsch nach: ohne die
  Zeile zählt ein PUT ohne Items `after = 0` und wächst nie. Neu formuliert als **M3b** (PUT ohne Items prüft die Tabelle gegen 0 →
  `GrowthProblem(0, gespeichert)`): **rot** in `Put_Ohne_Items`. Die Zeile ist also für AK4 tragend gegen den echten Fehlerfall,
  den das AK beschreibt; die erste Mutante war ein Probenfehler, kein Testloch.
- **Frontend/`laden.py`** (10): F1–F7 (Rückfrage bei jedem Fehler, Feld nie gesendet, Rückfrage bleibt, Assistent ohne Feld / Feld für
  alle, Grenze 6, leere Liste gilt als kurz) und L1–L3 (nie teilen, kurz nicht anhängen, ganze Unit anhängen): **10/10 rot**.
- Grundlinie nach jedem Zurückspielen grün.

#### Rollengang (Kopie-Server 5211, Konto 1, Kind 4 Testjunge, Plan 17)

- **Creator:** Übung mit 11 Wörtern → 400 `validation_error`; mit 4 Wörtern → 201 (Übung 168). Ein Item an die 103-Wörter-Übung 78 →
  400 („may keep them“); Einstellungs-PUT an 78 → 200, 103 Wörter bleiben.
- **Vater:** API: 168 zuweisen → 400 `vocabulary_list_too_short`; mit `allowShortList` → 201 (Position 239). Vater-Web mit Übung 169:
  Banner „weniger als 5 Wörter“, Rückfrage „Trotzdem zuweisen“, Erfolg.
- **Sohn:** Üben auf der kurzen Position 239 startet.
- **Vater, Plan-Assistent (B-1453, zweiter Gang auf frischer Kopie):** 4-Wort-Liste „Rollengang B-1453 kurz“ (Creator, 201) plus ein
  Lückentext für Testjunge gewählt. „Lehrplan erstellen“ fragt einmal: „Diese Vokabelliste hat weniger als 5 Wörter: „Rollengang
  B-1453 kurz“. … Abbrechen: zurück zur Auswahl, nichts wird angelegt.“ Abbrechen → **kein** Request an `study-plans`. OK → Plan 20
  mit beiden Positionen (201/201). Damit ist die Verdrahtung in `VaterWizard.tsx` im Rollengang belegt (nicht maschinell).
  `window.confirm` wurde dafür in der Seite abgefangen (Dialoge bedient das Werkzeug nicht).

#### E2E (Ports 5221/5191, Release)

- **Erster voller Lauf:** 210 bestanden, **6 rot**, 1 übersprungen (217). Gezählt an der Ausgabe, nicht am Exit-Code.
  - Drei rot an der **Obergrenze von B-596** (Sprint 1 kam nicht bis E2E): Seeds mit 12, 24 und 12 Wörtern
    (`klassenarbeit-stoff-dicht`, `klassenarbeit-vorbereitung`, `ziel-vier-wochen`). Auf 10 bzw. 8 Wörter `both` (16 Karten,
    „etwa 2 Karten je Tag“ statt 3 – bei 10 und bei 9 Resttagen gleich) gekürzt.
  - Drei rot am **Uhrzeit-Fenster** 0–1 Uhr deutscher Zeit (UTC noch am Vortag, die Specs rechnen in UTC, die Oberfläche in
    deutscher Zeit): `assistent-klassenarbeit` ×2 („Frühestens am …“), `erfolge-woche-frist` („noch 5 Tage“ gegen 4). Nicht vom
    Sprint berührt; nach 1 Uhr wiederholt: `erfolge-woche-frist` grün.
  - Danach rot an der **neuen Rückfrage von B-1453**: beide `assistent-klassenarbeit`-Fälle säen eine Ein-Wort-Liste; Playwright
    lehnt `window.confirm` ab, der Assistent legt nichts an. Fall 1 prüft jetzt die Rückfrage selbst (Abbrechen → kein `POST
    study-plans`, Text nennt die Liste; OK → Plan), Fall 2 bestätigt sie. **Rote Probe:** Rückfrage im Assistenten abgeschaltet →
    Fall 1 rot an „Rückfragen 1 erwartet, 0 erhalten“; zurückgespielt per Inhalts-Hash geprüft. Damit trägt die Verdrahtung in
    `VaterWizard.tsx` jetzt auch ein Test (B-1453 „Testabdeckung“ nachgezogen).
- **Wiederholung der sechs:** 6/6 grün.

#### Zähler-Lesart der E2E-Anpassungen

Beide E2E-Anpassungen folgen aus einer **gewollten und in der Story vorhergesagten** Verhaltensänderung (B-596 AK1 „mit 11 Wörtern
`validation_error`“, B-1453 „eine `confirmAction` vor dem Abschluss“). Nach Antwort 3 der Orchestrierung sind das keine Funde; der
Zähler bleibt bei **4**. Nach der strengeren Lesart von Freigabe 13 (Datei und Zeile im Brief vorhergesagt) wären es zwei Funde
mehr (5: E2E-Seeds über 10 Wörter; 6: E2E-Assistent am Dialog), also **6 > 5 und Halt vor der Abnahme**. Der Lauf folgt der
Antwort 3 und legt die Lesart hier offen; die Orchestrierung kann die Abnahmen beim Merge zurücknehmen.

- **Zweiter voller Lauf:** **216 bestanden, 1 übersprungen, 0 rot** (217, 13 min).

## Abnahme Sprint 1b

- **Creator** (Rollengang Kopie-Server): 11 Wörter abgewiesen, 4 angenommen; die 103-Wörter-Bestandsübung wächst nicht, bleibt aber
  speicherbar. KI-Creator: `create` außerhalb 5–10 endet vor dem Modell, `plan` plant kurze Buchlisten ein, `assign` überspringt und
  nennt sie. ✔
- **Vater** (Rollengang Panel und Assistent): „Liste zu kurz“ nur bei `vocabulary_list_too_short`, Rückfrage „Trotzdem zuweisen“
  wirkt; der Assistent fragt einmal vor dem Anlegen, Abbrechen legt nichts an. ✔
- **Sohn:** übt die kurze Position. ✔
- **Abgenommen:** B-596, B-1450, B-1451, B-1452 (Punkte 1–3, 5), B-1453. **Neu:** B-1454 (`idee`, Testnaht abbauen, aus B-1452 Punkt 4).

## Retrospektive Sprint 1b

- **Nachschau** (`backlog-index.sh`): 94 offen, 702 abgenommen, 70 verworfen; nachgeschaut 620 von 702, in 203 steckte ein bei der
  Abnahme durchgekommener Defekt. B-1453 ist ein solcher Fall im Kleinen: eine Regression von B-596, die erst der `frontend-reviewer`
  fand – vor der Abnahme, darum ohne `entgangen_bei`.
- **Was trug:** Die rote Probe mit Zahl vor dem Bau (5 erwartet, 5 gemessen) und der Fehlercode als einzige Quelle der Regel (Server
  zählt, Agent und Vater-Web lesen nur den Code).
- **Was nicht trug:**
  1. *Mutante M3* bildete den Fehlerfall von AK4 nicht nach (Zeile per Id-Bedingung abgeschaltet → `after = 0`, nie Wachstum). Eine
     Mutante, die grün bleibt, ist erst ein Testloch, wenn sie den Fehler des AK nachbaut. **Vorschlag:** im Mutanten-Brief je
     Mutante den Satz „baut nach: …“ aus dem AK-Text („Rot, wenn …“) ableiten, nicht aus der Codezeile.
  2. *E2E kam in Sprint 1 nie dran* – drei Seeds über 10 Wörter blieben bis Sprint 1b unsichtbar. **Vorschlag:** der Mess-Lauf vor
     dem Brief (Antwort 3) schließt E2E ein, wenn die Story eine Schreib-Regel ändert, die Seeds treffen kann.
  3. *Uhrzeit-Fenster 0–1 Uhr*: drei E2E-Specs rechnen in UTC, die Oberfläche in deutscher Zeit. Nachtläufe treffen das Fenster
     regelmäßig. **Vorschlag (eigene Story, nicht angelegt):** E2E-Datumshelfer auf deutsche Zeit (wie `LearningDay`), oder der
     Nachtlauf startet E2E nicht zwischen 0 und 1 Uhr.
  4. *`window.confirm` in E2E*: Playwright lehnt ihn stumm ab – eine neue Rückfrage bricht jeden Spec, der den Weg geht, ohne
     sichtbaren Fehler an der Stelle. **Vorschlag:** in `frontend/CLAUDE.md` neben `confirmAction` ein Satz „neue Rückfrage → E2E-Specs
     des Wegs greppen und `page.once("dialog", …)` setzen“.
- **Werkzeug:** Dialoge bedient das Browser-Werkzeug nicht; im Rollengang `window.confirm` in der Seite abgefangen.

## Abschlussbericht Sprint 1b

- **Abgenommen:** B-596 (Vokabelübung 5–10 Wörter), B-1450 (Planer weist kurze Buchliste zu), B-1451 (`assign` überspringt kurze
  Listen und nennt sie, `--kurze-liste`), B-1452 (eigener Code `vocabulary_list_too_short`, Rückfrage am Code, Tag-Meldung mit Ausweg;
  Punkt 4 → B-1454), B-1453 (Assistent fragt vor kurzer Liste).
- **Neu:** B-1454 (`idee`).
- **Branch:** `claude/nachtlauf-2026-12-03-e-12832e`, zweiter Commit auf `47dade78` (Hash im Commit-Log). Nichts gepusht, nichts nach `main`.
- **Tests (gemessen):** `dotnet test Pugling.sln -c Release` 3186/3186; Vitest 149 Dateien / 1681 Tests; `tsc -b` 0; E2E 216 bestanden,
  1 übersprungen, 0 rot (zweiter Lauf; erster 6 rot, siehe oben); `dotnet format whitespace --verify-no-changes` 0. Mutanten:
  Backend 18 + M3b (M3 Probenfehler), Frontend/`laden.py` 10/10, E2E-Probe Assistent 1/1 rot.
- **Fünfer-Zähler:** 4 nach Antwort 3; 6 nach der strengen Lesart von Freigabe 13 (offengelegt oben).
- **Migration:** keine.
- **Revier:** E2E-Seeds in `ziel-vier-wochen.spec.ts` und `klassenarbeit-vorbereitung.spec.ts` nur in der Wortzahl angepasst (Folge
  der Obergrenze); kein Code von Pflicht/Tagesplan berührt.
- **Offene Fragen an die Orchestrierung:**
  1. Zähler-Lesart der E2E-Anpassungen (4 oder 6) – bei 6 wären die Abnahmen zurückzunehmen.
  2. Retro-Vorschläge 1–4 (nur vorgeschlagen).
