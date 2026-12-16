---
tags: [typ/story, status/abgenommen, bereich/lernen, bereich/frontend, rolle/student, rolle/creator]
aliases: [Rechenweg für Rechenaufgaben, Mathe-Einführungskarte]
status: abgenommen
prio: P2
art: Wunsch
groesse: M
wo: beides
migration: nein
vertragsbruch: nein
quelle: B-1548
grund: ""
wartet_auf: "Vater: Datenlauf Kapitel III an der echten DB – scripts/rechenweg-kapitel3-2026-12-06.ps1 nach dem Heimnetz-Neustart (AK 8)"
ersetzt_durch: []
nachgeschaut: "2026-12-09"
---

# B-1551 · Rechenaufgaben führen mit Rechenweg ein – im Editor, in Friedrichs Lern-Runde und für Kapitel III

Geteilt aus [B-1548](B-1548-mathe-pflicht-blockiert-tagesabschluss.md) (Ist-Stand, Rollengang an der Kopie, Grill-Protokoll
dort). Friedrich gab am 4.12. auf der ersten Mathe-Karte auf, weil eine Rechenaufgabe ohne jede Einführung startet und der
Creator keine Hilfe hinterlegen kann. Diese Story baut den Rechenweg je Aufgabe und zeigt ihn dem Kind; das Erzeugen durch
den KI-Creator ist [B-1552](B-1552-ki-creator-rechenaufgaben-mit-rechenweg.md).

## User Story

Als **Sohn** möchte ich bei einer Rechenaufgabe, die ich noch nicht kann, in der App sehen, **wie** sie geht, damit
ich eine Mathe-Pflicht aus eigener Kraft schaffe. Als **Creator** möchte ich dafür je Aufgabe einen Rechenweg hinterlegen.

## Ist-Stand am Code

Gemessen in [B-1548](B-1548-mathe-pflicht-blockiert-tagesabschluss.md) (Kopie der echten DB, 2026-12-05): eine neue
Lern-Runde auf Position 211 bringt sofort getippte Aufgaben (`reveal null`, `hasHint false`, `introduction false`);
die Lösung kommt erst nach einer falschen Antwort, ein Rechenweg nie. `ArithmeticProblem(Prompt, Answer, Tolerance)`
(`Pugling.Contracts/Exercise/ExerciseConfigs.cs:224`) hat kein Feld dafür; `ArithmeticExerciseType.ItemsOf`
(`backend/Pugling.Api/Exercises/BuiltInExerciseTypes.cs:481-488`) baut die `ContentItem`s ohne Hinweis.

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

## Entscheidungen (gegrillt mit dem Vater, 2026-12-06, in B-1548)

1. **Einführung mit Rechenweg, danach getippt; der Rechenweg erneut nach falscher Antwort.** Ein neues Feld je Aufgabe
   (Arbeitsname `Steps`, der Rechenweg samt Ergebnis), an zwei Stellen gezeigt: beim ersten Kontakt in der Lern-Runde als
   Einführungskarte (B-419-Mechanik, wie die Vokabel-Lernkarte) und im Reveal nach einer falschen Antwort. *Begründung:*
   Friedrich gab am 4.12. auf der ersten Karte auf – ein Hinweis, nach dem er selbst greifen müsste, hätte ihn dort nicht
   abgeholt. *Kosten:* der Rechentyp braucht eine Anzeigestufe für die Einführung (`IntroductionStage`), Vertrag, Client,
   Sohn-Karte; mehr als nur `Hint` zu füllen.
2. **Beides schreibt:** Creator im Editor, KI-Creator füllt beim Erzeugen vor. *Begründung:* von Hand ist der Rechenweg
   für 13 Aufgaben mühsam, die KI allein ließe keine Korrektur zu. *Kosten:* Editor-Feld hier; **der KI-Creator-Teil ist
   abgetrennt nach [B-1552](B-1552-ki-creator-rechenaufgaben-mit-rechenweg.md)** (beim Schätzen: der KI-Creator erzeugt
   heute gar keine Rechenaufgaben).
3. **Kapitel III nachrüsten, sonst nur neue.** Die Übungen 142–145 bekommen den Rechenweg (hier per Skript);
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

1. Ursache benannt und mit `Datei:Zeile` belegt (erledigt in B-1548, siehe „Die echte Lücke“).
2. Der Creator kann je Rechenaufgabe einen Rechenweg hinterlegen und ändern; er geht durch Vertrag, Client und Editor,
   und eine Aufgabe ohne Rechenweg bleibt gültig.
3. In einer Lern-Runde sieht das Kind eine Aufgabe mit Rechenweg beim ersten Kontakt als Einführungskarte (Aufgabe,
   Rechenweg, Ergebnis), ohne Münzabzug; ab dem nächsten Kontakt wird sie getippt.
4. Nach einer falschen Antwort zeigt die Karte neben dem Ergebnis den Rechenweg.
5. Eine Aufgabe ohne Rechenweg verhält sich wie heute (keine Einführungskarte).
6. Der Abschlusstest zeigt keinen Rechenweg, weder vor noch nach der Antwort.
7. Die Lösungsfeld-Regel bleibt grün: das neue Feld heißt nicht `Answer`/`Solution`/`CorrectAnswer`/`Translation`, und
   ein Student bekommt den Rechenweg nur über Einführung und Reveal, nie vorab im Kartenpaket einer Prüfkarte.
8. Die Übungen 142–145 (Kapitel III) tragen nach dem Datenlauf je Aufgabe einen Rechenweg.

## Schätzung

**Größe: M** – wie der vokabel-basierte Batch-Pfad im `MediaSelector` (B-03): ein optionales Feld durch Vertrag, Editor und
Karte, dazu ein Eingriff in die geteilte Einführungsregel (Risiko 1) und ein Datenlauf. Nicht S, weil die Einführungsregel
fünf Aufrufer und zwei Leser für Dosis und Planer hat, die je einzeln entschieden werden.

- **`migration: nein`** – nachgesehen: die Aufgaben liegen in `Exercise.ConfigJson` (`ArithmeticConfig.Problems`), kein
  Schema. Bestandszeilen ohne `steps` deserialisieren mit `null` (Entscheidung 5: Verhalten wie heute).
- **`vertragsbruch: nein`** – additiv: `ArithmeticProblem(Prompt, Answer, Tolerance, string? Steps = null)`
  (`Pugling.Contracts/Exercise/ExerciseConfigs.cs:224`), ein optionales Kartenfeld an `PracticeCard`
  (`Pugling.Contracts/Student/PracticeDtos.cs:139`) und eines an `ReviewOutcome` (`:225`). Der Name ist nicht in der
  Liste der Lösungsfeld-Regel.
- **`wo: beides`** – Backend (Typ, Kartenbau, Review), Frontend (Editor `frontend/src/vater/exerciseConfig.tsx:262`, `:418`;
  Sohn-Karte `frontend/src/sohn/SohnPractice.tsx:634-635`). Der KI-Creator gehört zu B-1552.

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
- **Abschlusstest darf nichts zeigen (AK 6).** Der Test baut seine Karten getrennt (`PositionTestsController`); der
  Rechenweg kommt nur über den Kartenbau der Lern-Runde. Ein Test, der eine Testkarte und das Test-Ergebnis auf das neue
  Feld prüft, gehört dazu.
- **Einführung zählt als Kontakt, nicht als richtige Antwort (Entscheidung 6).** Die Lernkarte der Vokabel braucht danach
  ein Einprägen (`NeedsImprint`); für den Rechentyp entscheiden: keine Einprägen-Pflicht, die nächste Karte ist getippt.
- **Doku-Capture:** gibt es Rechen-Beispiele unter `docs/api-examples/`, ändert `DocsCaptureTests` sie beim ersten Lauf –
  mitcommitten, Werte byte-stabil.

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
8. `dotnet format Pugling.sln`, volle Suite, Vitest, E2E.

### Testweg

- **Integrationstests** in `backend/Pugling.Api.Tests` (Muster der B-419-Einführungstests): AK 3 (erste Karte einer Aufgabe
  mit Rechenweg ist Anzeigekarte mit Feld, kein Münzabzug, zweite Karte getippt ohne Feld), AK 4 (falsche Antwort →
  `ReviewOutcome` trägt Rechenweg; richtige Antwort und Prüfkarte nicht), AK 5 (Aufgabe ohne Rechenweg: erste Karte
  getippt), AK 6 (Testkarte und Test-Submit ohne Feld), AK 2 (Anlegen/Ändern mit und ohne `steps`, `unknown_field` bleibt
  für Tippfehler). Je ein Fall hält Dosis und Planer für den Rechentyp fest (Risiko 2).
- **Tore:** `ConventionGuardTests.Actions_Mit_Loesungsfeld_…` grün (AK 7), `SchemaGuardTests` unverändert.
- **Vitest:** Editor-Rundweg (`exerciseConfig` liest/schreibt `steps`), Sohn-Karte zeigt Rechenweg nur auf Anzeige-/Reveal.
- **E2E:** neue Spec „Rechenaufgabe mit Rechenweg“ – Einführung sehen, danach tippen, falsch → Rechenweg, richtig weiter.
- **Rollengang:** Sohn an der Kopie mit nachgerüstetem Kapitel III bei 375 px; Creator: Rechenweg im Editor anlegen.

## Verlauf

- **2026-12-06** — angelegt als Teil von B-1548 (geteilt beim Schätzen), direkt auf `geschaetzt`: Entscheidungen und
  Schätzung aus B-1548 übernommen, KI-Creator-Anteil (AK 3, Angriffsschritt 8, Risiko „Prüfung“) nach B-1552.
- **2026-12-06** — gebaut im Nachtlauf a (Sprint 1, Log [pm-sitzung-2026-12-06-a](../pm-sitzung-2026-12-06-a.md)).
  Einführung je Aufgabe über `IExerciseType.IntroductionStageFor(item)`. Dosis, Einprägen und Planer bleiben typweit, der
  Planer ist nicht angefasst. Die Anzeigestufe 1 ist nicht setzbar (`StageValidation`). Keine Migration.
- **2026-12-06** — Belege je AK-Fall (Test → Mutante, gemessen mit `mutant-probe.py` nach der letzten Code-Änderung):
  - AK 1 → erledigt in B-1548 (Fundorte oben).
  - AK 2, Creator legt an/ändert, Tippfehler `step` → 400 `unknown_field` → `RechenwegTests.Creator_Hinterlegt_Und_Aendert_Den_Rechenweg`
    (`RechenwegTests.cs:92`); Editor hin und zurück → `exerciseConfig.test.ts:342` (F2 rot), leer → `null` → `:353` (F1 rot).
  - AK 3, erste Karte mit Rechenweg ist Anzeigekarte mit `steps` → `Erster_Kontakt_…` (`:137`) (M2, M4, M8 rot); kostenlos,
    danach getippt → `Einfuehrung_Kostet_Nichts_…` (`:165`); Sohn-Karte zeigt ihn → `e2e/rechenweg.spec.ts` (E1 rot).
  - AK 4, falsch → `ReviewOutcome.steps` → `Falsche_Antwort_…` (`:189`) (M5 rot); richtig → keiner (M6 rot); Blatt →
    `Lektion.test.tsx:577`/`:584` (F3 rot) und E2E (E2 rot).
  - AK 5, ohne Rechenweg und nur Leerzeichen → sofort getippt → `Erster_Kontakt_…` (M1, M3 rot); leere Zeilen → `Lektion.test.tsx`
    „überspringt leere Zeilen“ (F4 rot).
  - AK 6, Abschlusstest ohne Rechenweg → `Abschlusstest_Zeigt_Keinen_Rechenweg` (`:214`), Rohtext von Start, Antwort, Abgabe.
    Strukturell: Die Test-DTOs haben kein Feld `steps`, eine Mutante müsste ein Vertragsfeld erfinden. Ungemessen, mit Grund.
  - AK 7, Lösungsfeld-Regel → `ConventionGuardTests` grün (Feldname `Steps`); vorab nie auf einer Prüfkarte → M4/E1 und die
    E2E-Zeile „die gefragte Karte zeigt den Rechenweg nicht vorab“.
  - AK 8, an der Kopie (`:5221`): 50/50 Rechenwege in 142–145 geschrieben, idempotent, sonst nichts geändert (DB-Vergleich).
    Die echte DB wartet auf den Vater (`wartet_auf`).
  - Zweiter Tab, B-433 je Karte → `Einfuehrung_Aus_Zweitem_Tab_…` (`:242`) (M7 rot); Anzeigestufe nicht setzbar →
    `Einfuehrungsstufe_Ist_Nicht_Setzbar` (`:261`) (M9 rot); Dosis/Planer typweit → `Dosis_Und_Planer_…` (`:293`) (M10 rot);
    Editor-Vorschau zeilenweise → `FormelEditor.test.tsx` (F5 rot).

  | Mutante | Stelle | erwartet | gemessen |
  |---|---|---|---|
  | M1 ohne Rechenweg keine Einführung | `BuiltInExerciseTypes.cs:494` | rot | rot |
  | M2 Einführung mit Rechenweg | `BuiltInExerciseTypes.cs:494` | rot | rot |
  | M3 Leerzeichen kein Rechenweg | `BuiltInExerciseTypes.cs:504` | rot | rot |
  | M4 Karte trägt Rechenweg | `PositionPracticeController.cs:350` | rot | rot |
  | M5 falsch zeigt Rechenweg | `PositionPracticeController.cs:974` | rot | rot |
  | M6 richtig zeigt keinen | `PositionPracticeController.cs:974` | rot | rot |
  | M7 noVerdict je Karte | `PositionPracticeController.cs:775` | rot | rot |
  | M8 Einführungsregel je Karte | `PositionPlayService.cs:478` | rot | rot |
  | M9 Einführungsstufe nicht setzbar | `StageValidation.cs:35` | rot | rot |
  | M10 Dosis bleibt typweit | `PositionPlayService.cs:316` | rot | rot |
  | F1 leer wird null | `exerciseConfig.tsx:266` | rot | rot |
  | F2 Rückweg liest steps | `exerciseConfig.tsx:424` | rot | rot |
  | F3 richtig ohne Rechenweg | `Lektion.tsx:370` | rot | rot |
  | F4 leere Schritte zeigen nichts | `Lektion.tsx:384` | rot | rot |
  | F5 Editor-Vorschau zeilenweise | `FormelVorschau.tsx:24` | rot | rot |
  | E1 Einführungskarte zeigt Rechenweg | `SohnPractice.tsx:638` | rot | rot |
  | E2 Blatt bekommt Rechenweg | `SohnPractice.tsx:337` | rot | rot |

  Grundlinie nach dem Zurückspielen grün.
- **2026-12-06** — Reviews:
  - `pugling-reviewer`: ohne Befund. Die Notiz zum Info-Modus ist als Kommentar eingearbeitet. Die Produktfrage
    „Münzen am Einführungstag“ steht als [B-1560](B-1560-rechenweg-muenzen-am-einfuehrungstag.md) beim Vater; der
    Ist-Stand ist dort beschrieben.
  - `frontend-reviewer`: ohne Blocker. Eingearbeitet sind die zeilenweise Editor-Vorschau, die schärfere E2E-Prüfung,
    die volle Breite des Felds und `aria-labelledby` an der Liste.
- **2026-12-06** — Verifikation:
  - `dotnet test Pugling.sln -c Release`: 3384/3384. Danach ist am Backend nur noch ein Doku-Kommentar geändert;
    Vertrags- und Konventions-Tore liefen erneut, 55/55.
  - Vitest 1859/1859, tsc 0.
  - E2E voll: 225 grün, 1 übersprungen, 1 rot (`position-zurueck-auf-standard`, Login-Timeout unter Last). Allein
    wiederholt mit `rechenweg.spec.ts`: 2/2 grün.
- **2026-12-06** — Rollengang an der Kopie:
  - Sohn (Friedrich, 375 px): Die Einführungskarte zeigt „So geht's:“, die nummerierten Schritte und „→ 3“, ohne
    Eingabefeld.
  - Creator: Der Editor lädt den Rechenweg aller 13 Aufgaben; die Vorschau setzt zeilenweise.
  - Vater: Regressionszeuge.

  **abgenommen.** Offen ist der Datenlauf an der echten DB, siehe `wartet_auf`.
- **2026-12-09** — Nachschau (Retro Nachtlauf a, [pm-sitzung-2026-12-09-a.md](../pm-sitzung-2026-12-09-a.md)): an einer Kopie
  der echten DB ist der Datenlauf angekommen – die Übungen 142–145 (Kapitel III) tragen in 50 von 50 Aufgaben einen
  Rechenweg; Friedrichs Pos. 211 zeigt „0 von 13 eingeprägt“ (Einführungskarten stehen an), der Abschlusstest (Stufe 2,
  4 Aufgaben) lief ohne Rechenweg und bestand. Eine Einführungskarte selbst habe ich nicht im Browser geöffnet. Kein Fund.
- **2026-12-16** — Vater gibt den Datenlauf frei; er läuft über `scripts/datenlauf-2026-12-16.ps1` (Sicherung, Vorprüfung, PIN einmal), vom Vater am Heimnetz-Server auszuführen. `wartet_auf` bleibt, bis der Lauf bestätigt ist.
