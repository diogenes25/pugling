---
tags: [typ/story, status/verworfen, bereich/lernen, rolle/student]
aliases: [Mathe-Pflicht nicht erfüllbar, Tagesabschluss hängt an Mathe]
status: verworfen
prio: P2
art: Wunsch
groesse: L
wo: beides
migration: nein
vertragsbruch: nein
quelle: Feedback von Friedrich, 2026-12-04 (mündlich über den Vater)
unverifiziert: false
grund: "geteilt beim Schätzen: Rechenweg in Spiel und Editor (B-1551), KI-Creator erzeugt Rechenaufgaben (B-1552)"
ersetzt_durch: [B-1551, B-1552]
---

# B-1548 · Eine Mathe-Pflicht lässt sich nicht erfüllen – Friedrich kommt nicht zur Kür

Die Übersicht des Tagesabschlusses trennt Pflicht und Kür; die Kür öffnet erst, wenn die Pflicht erfüllt ist.
Bei Friedrich steht eine Mathe-Position als Pflicht, die er nicht abschließen kann – damit bleibt die ganze
Kür zu. Ob die Position fachlich zu schwer ist, am Abschlusstest hängt (Versuchsgrenze, Schwelle,
Tipp-Pflicht) oder ein Fehler im Server steckt, ist **nicht geklärt**.

## Ist-Stand am Code und an einer Kopie der echten DB (2026-12-04)

Gelesen aus einer Kopie von `pugling.db` (nur lesend):

- Friedrich (Child 3) hat Plan 19 „Mathe: Kapitel III – Quadratische Funktionen". Seine **einzige Mathe-Pflicht** ist
  Position 211 (Daily, `GoalThreshold` 80, 20 Punkte, Malus 20, `NewItemsPerDay` 4, Leitner an, Pflicht seit 2026-11-25).
  Die anderen drei Positionen (210/212/213) haben keinen Takt und sperren nichts.
- Position 211 spielt Übung 143 (Typ `Arithmetic`, 13 Aufgaben). Alle 13 Antworten von Hand nachgerechnet: **richtig**.
  Die Zahlenerkennung (`NumericAnswer.cs:15-23`) nimmt Komma, Punkt und das typografische Minus – kein Eingabeproblem.
- Im Plan 19 gibt es **keinen einzigen `TestAttempt`** und nur **eine** Session (heute 16:30, 29 aktive Sekunden, Dosis `[0,1,2,3]`).
  Die Pflicht wurde also nie am Test gemessen; der Fehler liegt nicht in einem durchgefallenen Test.
- Der Teststart (`PositionTestsController.cs:131-200`) hat keine Sperre, die ein Kind ohne Versuchsgrenze am Start hindert.

## Rollengang an der Kopie (2026-12-05, PM-Sitzung)

Kopie per `kopie-server.sh` (:5201), als Friedrich über API und Oberfläche bei 375 px:

- **Der Vater hat die Pflicht am 4.12. schon aufgehoben:** Position 211 steht auf `Cadence None`, `DutyUntil 2026-12-04`,
  Malus 0. Auf der Startseite steht Mathe jetzt als „nur Zusatz“. Der Ausweg aus AK 2 (Vater entschärft sichtbar) gibt es
  also schon, über das Freigeben der Pflicht (B-659).
- **Die Session vom 4.12. (Id 320): Cursor 0, 29 aktive Sekunden.** Friedrich hat die erste Karte gesehen und **keine
  einzige** Antwort abgegeben.
- **Die Runde startet kalt:** Eine neue Lern-Runde (Session 334) bringt sofort vier getippte Aufgaben
  (`stage 2`, `reveal null`, `hasHint false`, `introduction false`) – „f(x) = (x − 3)² + 5. Wie lautet die
  x-Koordinate des Scheitelpunkts?“ – obwohl `introducedCount` 0 ist. Eine Vokabel bekommt in dieser Lage eine
  Lernkarte; eine Rechenaufgabe bekommt weder Beispiel noch Hinweis. Erst **nach** einer falschen Antwort zeigt der
  Server die Lösung (`expected: "3"`), den Rechenweg nie.
- **Der Creator kann gar keine Hilfe hinterlegen:** `ArithmeticProblem(Prompt, Answer, Tolerance)`
  (`Pugling.Contracts/Exercise/ExerciseConfigs.cs:224`) hat kein Feld für einen Hinweis oder Rechenweg.
- Der restliche Weg trägt: Antworten richtig erkannt (auch `−4` mit typografischem Minus), Test startet
  (`attemptId 170`, `totalItems 4`, zwei Versuche übrig).

**Lesart:** Kein Server-Fehler, der eine Pflicht unerfüllbar macht, sondern eine Mathe-Pflicht ohne jede Einführung:
Ein Kind, das die Scheitelpunktform noch nicht kann, hat keinen Weg, sie in der App zu lernen. Hypothese 1
(4 von 4 bei Dosis 4) bleibt als Verschärfung bestehen, war aber nicht die Ursache – Friedrich kam nie bis zum Test.

## Hypothesen (vor dem Rollengang)

1. **Dosis 4 × Schwelle 80 %:** mit Tagesdosis prüft der Test nur die Tagesportion (`PositionTestsController.cs:198-200`,
   `DailyTestPortion`). 80 % von 4 Aufgaben heißt **4 von 4 richtig** – ein einziger Fehler lässt die Pflicht offen.
   Noch nicht am Code der Rundung gegengeprüft.
2. Friedrich kommt in der Oberfläche nicht bis zum Test (Wegführung, Lern-Sitzung endet nach 4 Karten, Test nicht sichtbar).
   Nur durch einen **Rollengang als Friedrich an einer Kopie** zu klären (eigener Port, `scripts/heimnetz.ps1 -Database <kopie> -Port <anderer>`).

## User Story

Als **Sohn** möchte ich bei einer Rechenaufgabe, die ich noch nicht kann, in der App sehen, **wie** sie geht, damit
ich eine Mathe-Pflicht aus eigener Kraft schaffe, statt nach der ersten Karte aufzugeben. Als **Creator** möchte ich
dafür je Aufgabe Hilfe hinterlegen können.

## Die echte Lücke

Beide Wege, die einem Kind vor der Antwort helfen, gibt es schon – nur die Rechenaufgabe nutzt keinen:

- **Hinweis (💡, B-223):** `ContentItem.Hint` (`Services/Shared/ExerciseContentProvider.cs:48`) wird zur Karte
  `HasHint` (`Pugling.Contracts/Student/PracticeDtos.cs:139`); das Kind holt ihn über
  `POST …/cards/{itemIndex}/hint` (`Controllers/Student/PositionPracticeController.cs:545`), eine richtige Antwort am
  selben Tag zahlt dann halbe Münzen. Das Vater-Web zeigt ihn (`frontend/src/sohn/SohnPractice.tsx:620`).
  `QuadraticEquationExerciseType.cs:126` füllt ihn, `ArithmeticExerciseType.ItemsOf`
  (`Exercises/BuiltInExerciseTypes.cs:481-488`) nicht – und kann es nicht, weil `ArithmeticProblem` kein Feld dafür hat.
- **Einführung (B-419):** Ein Atom ohne Einführungsdatum wird in der Lern-Runde zuerst auf der `IntroductionStage`
  gezeigt (`Services/Shared/PositionPlayService.cs:474-476`). Die Basis nimmt dafür die erste reine Anzeigestufe des Typs
  (`Exercises/ExerciseTypeBase.cs:58-59`); der Rechentyp hat keine (Manifest `BuiltInExerciseTypes.cs:476-478`), also
  ist jede Karte sofort eine Prüfung.
- **Verschärfung:** Bestanden ist der Test bei `ScorePercent >= passPercent` (`Controllers/Student/PositionTestsController.cs:513-520`);
  mit Dosis 4 und 80 % heißt das 4 von 4.

## Offene Punkte

~~1. Zustand der Position ansehen~~ – erledigt (Ist-Stand und Rollengang).
~~2. Darf eine Pflicht, die ein Kind nicht schafft, die Kür dauerhaft sperren?~~ – erledigt durch Bestand: der Vater
   gibt die Pflicht frei (B-659), am 4.12. so geschehen.
~~3. Zusammenhang mit B-1549/B-1550~~ – getrennt; die Ursache hier ist die fehlende Einführung.
~~4. Welche Form der Hilfe?~~ → Entscheidung 1. ~~5. Wer schreibt?~~ → Entscheidung 2. ~~6. Bestand?~~ → Entscheidung 3.
~~7. Art?~~ → Entscheidung 7. ~~9. Drill?~~ → Entscheidung 4. 8. **Warnung an den Vater** → zurückgestellt (Entscheidung 8).

## Entscheidungen (gegrillt mit dem Vater, 2026-12-06)

1. **Einführung mit Rechenweg, danach getippt; der Rechenweg erneut nach falscher Antwort.** Ein neues Feld je Aufgabe
   (Arbeitsname `Steps`, der Rechenweg samt Ergebnis), an zwei Stellen gezeigt: beim ersten Kontakt in der Lern-Runde als
   Einführungskarte (B-419-Mechanik, wie die Vokabel-Lernkarte) und im Reveal nach einer falschen Antwort. *Begründung:*
   Friedrich gab am 4.12. auf der ersten Karte auf – ein Hinweis, nach dem er selbst greifen müsste, hätte ihn dort nicht
   abgeholt. *Kosten:* der Rechentyp braucht eine Anzeigestufe für die Einführung (`IntroductionStage`), Vertrag, Client,
   Sohn-Karte; mehr als nur `Hint` zu füllen.
2. **Beides schreibt:** Creator im Editor, KI-Creator füllt beim Erzeugen vor. *Begründung:* von Hand ist der Rechenweg
   für 13 Aufgaben mühsam, die KI allein ließe keine Korrektur zu. *Kosten:* Editor-Feld plus Pipeline-Änderung im
   KI-Creator (Schema, Prompt, Prüfung).
3. **Kapitel III nachrüsten, sonst nur neue.** Die Übungen 142–145 bekommen den Rechenweg (Skript oder KI-Creator);
   übriger Bestand bleibt, bis er gebraucht wird. *Begründung:* das ist der Stoff, an dem Friedrich hängt. *Kosten:* ein
   Datenlauf gegen die echte DB nach dem Deploy.
4. **Nur der feste Rechentyp (`Arithmetic`).** Der Drill erzeugt Aufgaben aus Regeln, es gibt keinen Autor je Aufgabe.
   *Kosten:* Drill-Positionen bleiben kalt; bei Bedarf eigene Story.
5. **Ohne hinterlegten Rechenweg wie heute:** keine leere Einführungskarte, die Aufgabe wird sofort getippt.
   *Begründung:* eine Karte mit nur dem Ergebnis lehrt nichts und verrät die Antwort. *Kosten:* nicht nachgerüstete
   Übungen bleiben kalt.
6. **Kostenlos:** Einführung und Rechenweg nach falscher Antwort kosten keine Münzen; der Abschlusstest bleibt ohne
   Hilfe. *Begründung:* wie die Lernkarte – Lernen soll nicht bestraft werden, geprüft wird im Test. *Kosten:* kein
   Abzug für „Rechenweg ansehen, dann abtippen“ in der Lern-Runde; die Leitner-Stufe steigt dabei wie bei der Lernkarte.
7. **`art: Wunsch`** statt Defekt: es fehlt eine Fähigkeit, kein Verhalten ist falsch. Prio P2 bleibt.
8. **Warnung an den Vater zurückgestellt:** erst die Hilfe bauen; die Warnung wird eine eigene Story, falls eine Pflicht
   wieder auf Aufgaben ohne Rechenweg trifft.

## Akzeptanzkriterien

1. Ursache benannt und mit `Datei:Zeile` belegt (erledigt, siehe „Die echte Lücke“).
2. Der Creator kann je Rechenaufgabe einen Rechenweg hinterlegen und ändern; er geht durch Vertrag, Client und Editor,
   und eine Aufgabe ohne Rechenweg bleibt gültig.
3. Der KI-Creator erzeugt Rechenaufgaben mit Rechenweg.
4. In einer Lern-Runde sieht das Kind eine Aufgabe mit Rechenweg beim ersten Kontakt als Einführungskarte (Aufgabe,
   Rechenweg, Ergebnis), ohne Münzabzug; ab dem nächsten Kontakt wird sie getippt.
5. Nach einer falschen Antwort zeigt die Karte neben dem Ergebnis den Rechenweg.
6. Eine Aufgabe ohne Rechenweg verhält sich wie heute (keine Einführungskarte).
7. Der Abschlusstest zeigt keinen Rechenweg, weder vor noch nach der Antwort.
8. Die Lösungsfeld-Regel bleibt grün: das neue Feld heißt nicht `Answer`/`Solution`/`CorrectAnswer`/`Translation`, und
   ein Student bekommt den Rechenweg nur über Einführung und Reveal, nie vorab im Kartenpaket einer Prüfkarte.
9. Die Übungen 142–145 (Kapitel III) tragen nach dem Datenlauf je Aufgabe einen Rechenweg.

## Schätzung

**Größe: L** – zwei Teile von je etwa M: (a) Rechenweg im Vertrag, Editor und in der Lern-Runde des Kindes, vergleichbar
dem vokabel-basierten Batch-Pfad (B-03), aber mit einem Eingriff in die geteilte Einführungsregel; (b) der KI-Creator,
der heute **gar keine** Rechenaufgaben erzeugt (`backend/Pugling.Agent.Creator/Drafting/` kennt Vokabel, Cloze,
Grammatik, Übersetzung, keine `ArithmeticStrategy`). Teil (b) ist eine neue Strategie samt C#-Prüfung (B-460: C#
entscheidet, was eine Antwort ist). **Kandidat zum Teilen** (README → „Teilen und Zusammenlegen“): (a) allein trägt das
Ziel der Story für Kapitel III, weil der Rechenweg dort per Skript nachgerüstet wird (Entscheidung 3).

- **`migration: nein`** – nachgesehen: die Aufgaben liegen in `Exercise.ConfigJson` (`ArithmeticConfig.Problems`), kein
  Schema. Bestandszeilen ohne `steps` deserialisieren mit `null` (Entscheidung 5: Verhalten wie heute).
- **`vertragsbruch: nein`** – additiv: `ArithmeticProblem(Prompt, Answer, Tolerance, string? Steps = null)`
  (`Pugling.Contracts/Exercise/ExerciseConfigs.cs:224`), ein optionales Kartenfeld an `PracticeCard`
  (`Pugling.Contracts/Student/PracticeDtos.cs:139`) und eines an `ReviewOutcome` (`:225`). Der Name ist nicht in der
  Liste der Lösungsfeld-Regel.
- **`wo: beides`** – Backend (Typ, Kartenbau, Review), Frontend (Editor `frontend/src/vater/exerciseConfig.tsx:262`, `:418`;
  Sohn-Karte `frontend/src/sohn/SohnPractice.tsx:634-635`), KI-Creator.

### Risiken

- **Die Einführungsregel ist typweit, Entscheidung 5 verlangt sie je Aufgabe.** `IsIntroduction`
  (`Services/Shared/PositionPlayService.cs:474-476`) fragt nur `IntroductionStage(type) is not null`. Bekommt der Rechentyp
  eine Einführungsstufe, wäre **jede** Rechenaufgabe zuerst eine Anzeigekarte, auch ohne Rechenweg. Nötig ist ein
  Aufgabenbezug, naheliegend über die vorhandene Kappung je Karte (`CardCeiling(item, stage)`, genutzt in `NeedsImprint`
  `:511-512` und `CardStage` `:528-530`) oder ein neues `IExerciseType`-Mitglied „führt diese Aufgabe ein?“. Fünf Aufrufer
  lesen die Regel (`PositionPracticeController.cs:188`, `:228`, `:321`, `:713`, `:773`); jeder wird einzeln gelesen.
- **Zwei Leser deuten „hat eine Einführungsstufe“ als „bringt neue Wörter“:** `TaskDoseApplies`
  (`PositionPlayService.cs:314-316`) und der Tagesplaner (`Services/Supervisor/DailyPlanner.cs:245`, `newAvailable`).
  Kippen sie für den Rechentyp, ändert sich die Dosis- und Planerrechnung **aller** Rechen-Positionen. Entscheidung beim
  Bauen: beide bleiben für den Rechentyp, wie sie sind (je ein Test, der das festhält), oder sie lesen dieselbe
  Aufgaben-Regel – nicht stillschweigend mitkippen.
- **Abschlusstest darf nichts zeigen (AK 7).** Der Test baut seine Karten getrennt (`PositionTestsController`); der
  Rechenweg kommt nur über den Kartenbau der Lern-Runde. Ein Test, der eine Testkarte und das Test-Ergebnis auf das neue
  Feld prüft, gehört dazu.
- **Einführung zählt als Kontakt, nicht als richtige Antwort (Entscheidung 6).** Die Lernkarte der Vokabel braucht danach
  ein Einprägen (`NeedsImprint`); für den Rechentyp entscheiden: keine Einprägen-Pflicht, die nächste Karte ist getippt.
- **Doku-Capture:** gibt es Rechen-Beispiele unter `docs/api-examples/`, ändert `DocsCaptureTests` sie beim ersten Lauf –
  mitcommitten, Werte byte-stabil.
- **KI-Creator ohne verlässliche Prüfung:** eine Textaufgabe („x-Koordinate des Scheitelpunkts“) lässt sich in C# nicht
  allgemein nachrechnen. Die Strategie braucht eine enge Form (Ausdruck plus Frage, die C# auswertet) oder bleibt auf
  Entwurf mit Vater-Sicht – das ist der Grund für den Teilungsvorschlag.

### Angriffsplan

1. **Vertrag:** `Steps` an `ArithmeticProblem` (optional), Kartenfeld und Feld an `ReviewOutcome`; `Pugling.Client` zieht
   ohne Codeänderung mit (Records). `dotnet build Pugling.sln`.
2. **Typ:** `ArithmeticExerciseType` bekommt eine Anzeigestufe für die Einführung (Manifest `BuiltInExerciseTypes.cs:476-478`,
   `IsDisplayOnlyStage`), `ItemsOf` reicht `Steps` in den `ContentItem` (neues optionales Feld neben `Hint`,
   `ExerciseContentProvider.cs:43-55`).
3. **Einführung je Aufgabe:** Regel aus Risiko 1 bauen, die fünf Aufrufer und die zwei Dosis/Planer-Leser einzeln
   entscheiden; Kartenbau (`PositionPracticeController.BuildCardWithHint`, `:315-347`) setzt das Kartenfeld nur auf der
   Anzeigestufe.
4. **Reveal nach falscher Antwort:** `Review` gibt `Steps` zusammen mit `Expected` heraus, nur in der Lern-Runde.
5. **Editor:** Spalte/Textfeld „Rechenweg“ je Zeile in `exerciseConfig.tsx`, Typen in `frontend/src/lib/types.ts`.
6. **Sohn-Karte:** Einführungskarte zeigt Aufgabe, Rechenweg (über `MathText`), Ergebnis; Reveal nach falscher Antwort
   zeigt den Rechenweg unter dem Ergebnis.
7. **Datenlauf Kapitel III:** Skript unter `scripts/`, schreibt `steps` für die Übungen 142–145 über die Creator-API; erst
   an der Kopie, dann an der echten DB nach dem Heimnetz-Neustart.
8. **KI-Creator** (falls nicht abgeteilt): `ArithmeticStrategy` in `Drafting/`, Prompt, C#-Prüfung, Selbsttest.
9. `dotnet format Pugling.sln`, volle Suite, Vitest, E2E.

### Testweg

- **Integrationstests** in `backend/Pugling.Api.Tests` (Muster der B-419-Einführungstests): AK 4 (erste Karte einer Aufgabe
  mit Rechenweg ist Anzeigekarte mit Feld, kein Münzabzug, zweite Karte getippt ohne Feld), AK 5 (falsche Antwort →
  `ReviewOutcome` trägt Rechenweg; richtige Antwort und Prüfkarte nicht), AK 6 (Aufgabe ohne Rechenweg: erste Karte
  getippt), AK 7 (Testkarte und Test-Submit ohne Feld), AK 2 (Anlegen/Ändern mit und ohne `steps`, `unknown_field` bleibt
  für Tippfehler). Je ein Fall hält Dosis und Planer für den Rechentyp fest (Risiko 2).
- **Tore:** `ConventionGuardTests.Actions_Mit_Loesungsfeld_…` grün (AK 8), `SchemaGuardTests` unverändert.
- **Vitest:** Editor-Rundweg (`exerciseConfig` liest/schreibt `steps`), Sohn-Karte zeigt Rechenweg nur auf Anzeige-/Reveal.
- **E2E:** neue Spec „Rechenaufgabe mit Rechenweg“ – Einführung sehen, danach tippen, falsch → Rechenweg, richtig weiter.
- **Rollengang:** Sohn an der Kopie mit nachgerüstetem Kapitel III bei 375 px; Creator: Rechenweg im Editor anlegen.

## Verlauf

- **2026-12-04** — angelegt (Quelle: Friedrichs Feedback).
- **2026-12-04** — Kopie der echten DB gelesen und Code gesichtet: Inhalte und Eingabe korrekt, nie ein Test versucht; zwei Hypothesen (Dosis 4 × 80 %, Wegführung zum Test) offen. Weiter: Rollengang an einer Kopie.
- **2026-12-05** — Vater: Friedrich bekommt einen anderen, klausurbezogenen Lehrplan; ob das Problem dort noch auftritt, ist unklar. In der Kopie der echten DB (heute) ist Plan 19 mit der Mathe-Pflicht 211 noch aktiv, der neue Plan also noch nicht geladen. Rollengang als Friedrich zurückgestellt (Server auf der Kopie gestoppt); Prio P1→P2, bis der neue Plan zeigt, ob die Hypothesen (Dosis 4 × 80 %, Weg zum Test) noch gelten.
- **2026-12-05** — Rollengang an der Kopie (PM-Sitzung 2026-12-05): Runde startet ohne Einführung, Friedrich gab am 4.12. keine Antwort ab; Pflicht vom Vater am 4.12. aufgehoben; `ArithmeticProblem` hat kein Hilfe-Feld. Ursache benannt, Lösung offen (Frage an den Vater, siehe Protokoll).
- **2026-12-06** — `ausformuliert`: User Story, echte Lücke (Hinweis- und Einführungsweg vorhanden, Rechentyp nutzt keinen), Fragen 4–9.
- **2026-12-06** — `gegrillt` mit dem Vater: acht Entscheidungen (Einführung + Rechenweg, Creator und KI-Creator, Kapitel III nachrüsten, nur `Arithmetic`, kostenlos, `art: Wunsch`, Warnung zurückgestellt), AKs final.
- **2026-12-06** — `geschaetzt`: L (Teil Spiel/Editor ≈ M, Teil KI-Creator ≈ M, dort fehlt jede Rechen-Strategie), keine Migration, kein Vertragsbruch; Teilung vorgeschlagen.
- **2026-12-06** — `verworfen` (geteilt): [B-1551](B-1551-rechenaufgaben-mit-rechenweg-einfuehren.md) Rechenweg in Spiel, Editor und Kapitel III (`geschaetzt`, M); [B-1552](B-1552-ki-creator-rechenaufgaben-mit-rechenweg.md) KI-Creator erzeugt Rechenaufgaben (`ausformuliert`, P3).
