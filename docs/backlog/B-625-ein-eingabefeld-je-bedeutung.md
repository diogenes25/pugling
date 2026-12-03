---
tags: [typ/story, status/abgenommen, bereich/training, rolle/student, lerntechnik/vokabeln]
aliases: [Eingabefeld je Bedeutung, mehrere Übersetzungen getrennt eingeben]
status: abgenommen
prio: P2
art: Wunsch
groesse: L
wo: beides
migration: nein
vertragsbruch: nein
quelle: "Chat mit dem Vater, 2026-11-17 (Erfahrung aus der Testphase)"
grund: ""
ersetzt_durch: []
---

# B-625 · Ein Eintrag mit mehreren Formen oder Bedeutungen bekommt je Teil ein eigenes Eingabefeld

Hat ein Begriff mehrere Übersetzungen, muss der Lernende heute nach Erfahrung des Vaters alle in **einem**
Feld eingeben, samt Komma: zu *run* also „rennen, laufen". Gewünscht ist: so viele Eingabefelder, wie es
Übersetzungen gibt – „rennen" und „laufen" getrennt.

## User Story

Als **Lernender** möchte ich bei einem Eintrag mit mehreren Formen oder Bedeutungen jede in ein eigenes Feld
tippen, statt den ganzen Eintrag samt Schrägstrichen und Kommas in eine Kästchenreihe zu zwängen, damit ich
das Wort lerne und nicht die Zeichensetzung der Wortliste.

## Ist-Stand am Code

Recherchiert am 2026-11-17 gegen `11fed646`.

- **Freitext lässt schon eine einzelne Bedeutung gelten.** [B-462](B-462-mehrdeutige-uebersetzung-verlangt-alle-bedeutungen.md):
  `AnswerVariants.Of` zerlegt einen Eintrag an `;`, ` / ` und `,` außerhalb von Klammern
  (`backend/Pugling.Api/Services/Shared/AnswerVariants.cs:5`–`:12`, `:30`–`:53`), eingeschaltet für jedes
  Vokabel-Atom in beide Richtungen (`backend/Pugling.Api/Services/Shared/ExerciseContentResolver.cs:133`–`:135`).
  Wer im Freitext nur „quel“ tippt, hat recht.
- **Die Buchstabenkästchen verlangen den ganzen Eintrag.** Die Maske entsteht Zeichen für Zeichen aus der ganzen
  Lösung, jedes Nicht-Buchstaben-Zeichen ist fest (`backend/Pugling.Api/Services/Shared/StageMechanics.cs:96`–`:97`,
  `LetterBoxPattern`). Aus „quel / quelle / quels / quelles“ wird eine Reihe mit allen vier Formen, die Trenner
  stehen fest; das Kind muss jede Form tippen. Die Karte trägt **eine** Maske (`AnswerPattern`,
  `backend/Pugling.Contracts/Student/PracticeDtos.cs:67`, `:100`), die Sohn-App rendert **eine** Reihe
  (`frontend/src/sohn/Lektion.tsx:173`, `frontend/src/components/LetterBoxes.tsx:4`–`:19`). Das ist die Stelle,
  die der Vater meint – B-462 hat sie bewusst ausgenommen („Nicht Teil dieser Story: Buchstabenkästchen“).
- **Buchstabensalat** gibt es nur für ein einzelnes Wort bis 12 Zeichen (`StageMechanics.cs:99`–`:108`) – ein
  mehrteiliger Eintrag wird nie Salat, sondern Kästchen.
- **Getippt wird die Fremdsprache** ([B-597](B-597-tippstufen-fragen-die-zielsprache-ab.md)). Mehrteilig auf der
  *getippten* Seite ist also die Wort-Seite des Speichers, nicht die deutsche. Das Beispiel des Vaters
  („run“ → „rennen, laufen“) tritt in dieser Richtung heute nicht mehr auf; die deutsche Seite ist Frage.
- **Gemessen** an einer Kopie der Sicherung `pugling.db.bak-auto-20261117-124225` (nur lesend): 265 Vokabeln
  hängen an Übungen, davon **22 mit mehrteiliger Wort-Seite** und 93 mit mehrteiliger deutscher Seite. Die 22
  sind vor allem Friedrichs Französisch – Formen eines Worts statt Synonyme:
  „quel / quelle / quels / quelles“, „un mono / une mono“, „connaître qn / qc“, „sévère / sévère“ (männlich =
  weiblich), „la 5e(A) / la cinquième (A)“. An „quel, quelle, quels, quelles“ scheiterte Friedrich achtmal in
  Folge ([B-536](B-536-aufbau-uebungen-statt-versagen.md)).

## Die echte Lücke

Nur die Kästchen-Stufe (und mit ihr der Test auf dieser Stufe) presst einen mehrteiligen Eintrag in eine Reihe.
Es fehlen: eine Zerlegung der **getippten** Seite in Teile für die Anzeige (B-462 zerlegt nur zum Vergleichen),
eine Karte mit **mehreren** Masken, eine Bewertung je Feld und eine Antwort, die mehrere Teile trägt. Offen ist
vor allem die Produktfrage, ob dann **alle** Teile verlangt werden – im Freitext genügt heute einer.

## Offene Punkte

Alle in der Grill-Runde vom 2026-11-17 entschieden – siehe Entscheidungen.

1. ~~**Alle Teile oder einer?**~~ → Entscheidung 1.
2. ~~**Welche Stufen?**~~ → Entscheidung 2.
3. ~~**Reihenfolge.**~~ → Entscheidung 4.
4. ~~**Gleiche Teile.**~~ → Entscheidung 5.
5. ~~**Teilweise richtig.**~~ → Entscheidung 3 (abweichend vom Entwurf: halb statt ganz oder gar nicht).
6. ~~**Was ist ein Teil?**~~ → Entscheidung 6.
7. ~~**Code oder Datenpflege?**~~ → Entscheidung 7.
8. ~~**Im Abschlusstest auch?**~~ → Entscheidung 2.

## Entscheidungen

Grill-Runde mit dem Vater, 2026-11-17. Alle nach Empfehlung.

1. **Alle Teile werden verlangt, je Feld einer.** Die mehrteiligen Einträge auf der getippten Seite sind fast
   alle Formen eines Worts; wer „quelles“ nicht schreiben kann, kann das Wort nicht. *Kosten:* Diese Karten
   werden schwerer als heute im Freitext; B-462/1 („eine genügt“) gilt für zerlegbare Einträge auf
   Tipp-Stufen nicht mehr.
2. **Überall, wo getippt wird:** Kästchen, Freitext und Diktat, in Üben, Abschlusstest, Bonus-Training und
   Vorschau – die Regel von B-597/5. *Kosten:* Freitext wird für diese Einträge strenger; vier Oberflächen
   (Lektion, Test, Bonus, Vorschau) brauchen mehrere Felder.
3. **Teilweise richtig zählt halb** – mit dem Ausgang aus [B-624](B-624-akzentfehler-nicht-ganzer-fehler.md)
   (Kasten bleibt, keine Münzen, Combo hält), wenn **mindestens die Hälfte** der Felder stimmt; darunter falsch.
   Das Blatt zeigt je Feld ✔/✘. Im Abschlusstest bleibt es binär (B-624/1). *Kosten:* **B-625 hängt an B-624**,
   das zuerst gebaut wird; eine Schwelle (Hälfte) als Produktregel im Code.
4. **Reihenfolge beliebig:** Jedes Feld darf jeden noch nicht getroffenen Teil treffen. *Kosten:* Die Felder
   tragen keine Beschriftung.
5. **Gleiche Teile werden ein Feld** („sévère / sévère“). *Kosten:* keine sichtbaren.
6. **Ein Teil ist, was die B-462-Regel trennt** (` / `, `;`, `,` außerhalb von Klammern, nicht in Sätzen);
   Klammerteile bleiben im Feld und dürfen fehlen. **Ausnahme:** Ein Teil, das nur aus Platzhalter-Kürzeln
   besteht (qn, qc, sb, sth, jdn, jdm, etw …), wird nicht abgetrennt – „connaître qn / qc“ bleibt **ein** Feld.
   *Kosten:* eine Kürzel-Liste im Code neben der Abkürzungsliste von B-462.
7. **Gelöst im Code, nicht im Speicher.** Die Einträge bleiben, wie das Buch sie druckt. *Kosten:* Die Zerlegung
   bleibt eine Heuristik; was sie als Teil erkennt, steht nirgends in den Daten.
8. *(Nachtrag aus [B-626](B-626-antwort-verlangt-mehr-als-die-vokabel.md), Grill-Runde 2026-11-17.)*
   **Auch ein Schrägstrich ohne Leerzeichen trennt Teile** – er verbindet je ein Wort links und rechts:
   „(to) turn left/right“ ⇒ „turn left“, „turn right“; „(to) turn sth. up/down“ ⇒ „turn sth. up“,
   „turn sth. down“. In Klammern bleibt er eine Wahl („stay (at/with)“), zwischen zwei Platzhaltern („qn/qc“) ist
   er Beiwerk (B-626/1). Je Teil gilt der Kern aus B-626 (Platzhalter dürfen fehlen). Begründung und Kosten:
   B-626/3. **Bauen erst nach B-626**, das Kern und Platzhalter-Liste liefert (B-626/7).

## Akzeptanzkriterien

1. Eine Karte zu „quel / quelle / quels / quelles“ zeigt auf der Kästchenstufe vier Kästchenreihen, je eine
   Form, ohne feste Trenner zwischen ihnen; im Freitext und im Diktat vier Textfelder.
2. Die Antwort trägt die Teile einzeln; die Karte ist richtig, wenn jeder Teil genau einmal getroffen ist,
   Reihenfolge beliebig.
3. Drei von vier richtig ⇒ Ausgang *halb* (B-624); einer von vier ⇒ falsch; im Abschlusstest ⇒ falsch.
4. „sévère / sévère“ zeigt ein Feld; „connaître qn / qc“ zeigt ein Feld.
5. Ein einteiliger Eintrag verhält sich wie heute (ein Feld, eine Maske).
6. Üben, Abschlusstest, Bonus-Training und Vorschau zerlegen gleich (Integrationstest je Pfad).
7. Das Blatt zeigt je Feld, ob es stimmt.
8. (Nachtrag B-626/3) „(to) turn left/right“ zeigt zwei Felder; „turn left“ und „turn right“ ⇒ richtig, nur
   „turn left“ ⇒ halb.

## Schätzung

**Größe: L** — kein Schema, aber ein Schnitt quer durch alle vier Tipp-Pfade: Zerlegung, Bewertung mit Zuordnung
und Schwelle, Karten- und Antwortfelder in Üben, Test, Bonus und Vorschau, dazu die Oberfläche. Kein XL, weil die
Sohn-App alle drei Spielwege über **eine** Komponente fährt (`frontend/src/sohn/Lektion.tsx`, eingebunden in
`SohnPractice.tsx`, `SohnTest.tsx`, `SohnBonus.tsx`) und die Vorschau ihr Muster nur nachzieht
(`frontend/src/vater/ExercisePreviewModal.tsx:253`–`:257`).

**Hängt an [B-624](B-624-akzentfehler-nicht-ganzer-fehler.md)** (Ausgang *halb*, Entscheidung 3) **und an
[B-626](B-626-antwort-verlangt-mehr-als-die-vokabel.md)** (Kern und Platzhalter, Nachtrag 8): erst bauen, wenn
beide abgenommen sind. Der Nachtrag 8 (Trenner `/` ohne Leerzeichen) ändert die Größe nicht: ein Trenner mehr in
derselben Zerlegung.

- **`migration: nein`** — die gegebenen Teile werden für Verlauf und Historie wie bisher als **ein** Text
  gespeichert (`GivenAnswer` in `backend/Pugling.Api/Models/StudyPlanEntities.cs:211` und
  `backend/Pugling.Api/Models/ItemProgressEntities.cs:84`), mit ` / ` verbunden – das ist auch die Schreibweise des
  Eintrags. Keine neue Spalte, kein JSON-Feld (Tor G7).
- **`vertragsbruch: nein`** — nur additive Felder:
  - Karte: eine Liste von Masken neben `AnswerPattern` (`backend/Pugling.Contracts/Student/PracticeDtos.cs:100`),
    gefüllt nur bei zerlegbaren Einträgen; die einzelne Maske bleibt für alle übrigen.
  - Antwort: eine Liste der Teile neben `GivenAnswer` in `ReviewDto` (`PracticeDtos.cs:113`), `AnswerDto`
    (`backend/Pugling.Contracts/Student/TestDtos.cs:73`), `ExtraAnswer`
    (`backend/Pugling.Contracts/Student/ExtraTrainingDtos.cs:67`) und `PreviewAnswer`
    (`backend/Pugling.Contracts/Creator/ExercisePreviewDtos.cs:44`).
  - Ergebnis: je Feld ✔/✘ an `ReviewOutcome`, `ItemResultDto`, `ExtraItemOutcome`, `PreviewItemOutcome`.

### Risiken

1. **Lösungsfeld-Regel.** Die Karte gibt je Teil eine Maske heraus (Länge, feste Zeichen) – wie heute die eine
   Maske, also kein neues Leck. Ein neues Feld darf aber nicht `Answer`/`Solution`/`CorrectAnswer`/`Translation`
   heißen, sonst wird `ConventionGuardTests.Actions_Mit_Loesungsfeld_Sind_Vor_Dem_Studenten_Gegated` rot.
2. **Zuordnung bei beliebiger Reihenfolge.** Zwei Felder dürfen nicht denselben Teil treffen („quel“, „quel“
   gegen vier Formen ist einmal richtig, nicht zweimal). Greedy reicht nicht, wenn ein Feld auf zwei Teile passt
   (Klammerteile, Artikel-Toleranz) – eine kleine bipartite Zuordnung, bei höchstens einer Handvoll Teile billig.
3. **Zwei Zerlegungen, die auseinanderlaufen.** Die Anzeige zerlegt jetzt auch (Masken), der Vergleich tat es
   schon (`AnswerVariants`). Beide müssen **dieselbe** Funktion nutzen, sonst zeigt die Karte drei Felder und der
   Vergleich erwartet vier.
4. **Die Kürzel-Ausnahme** (Entscheidung 6) ändert auch, was `AnswerVariants` heute als Bedeutung zählt
   („qc“ allein gilt dann nicht mehr) – ein Verhaltenswechsel für den bisherigen Freitext, den ein Test festhält.
5. **Combo, Truhe, Pflicht** kommen über den Ausgang *halb* aus B-624 – hier nichts Neues, solange B-624 sie
   richtig führt.
6. **Gespeicherter Client-Zustand.** Die Sohn-App merkt sich keine Antworten über die Sitzung hinaus; kein
   Altbestand zu heilen (README: „was mit dem schon gespeicherten geschieht“).

### Angriffsplan

1. Zerlegung als eine Funktion neben `AnswerVariants` (Teile der getippten Seite, gleiche Teile zusammengefasst,
   Kürzel-Ausnahme) mit Unit-Tests über die 22 gemessenen Einträge.
2. `AnswerGrader`: Teile-Liste gegen Teile, Zuordnung, Schwelle Hälfte ⇒ *halb* (B-624), im Test binär.
3. Karten-Masken in `VocabularyExerciseType` (`backend/Pugling.Api/Exercises/VocabularyExerciseType.cs:156`) und
   `BuiltInExerciseTypes` (`backend/Pugling.Api/Exercises/BuiltInExerciseTypes.cs:204`); Freitext und Diktat
   bekommen die Teile-Zahl.
4. Vertrag und die vier Pfade (Üben, Test, Bonus, Vorschau); Ergebnis je Feld.
5. Frontend: `Lektion` rendert je Teil eine `LetterBoxes`-Reihe bzw. ein Textfeld, Ergebnisblatt je Feld;
   `ExercisePreviewModal` zieht nach.

### Testweg

- Unit-Tests der Zerlegung und der Zuordnung (`Pugling.Api.Tests`), je Entscheidung ein Fall (quel/…: 4 Felder;
  sévère: 1; connaître qn / qc: 1; einteilig: wie heute).
- Integrationstests je Pfad (Üben, Test, Bonus, Vorschau-Check): 4/4 ⇒ richtig, 3/4 ⇒ halb, 1/4 ⇒ falsch,
  im Test 3/4 ⇒ falsch.
- Vitest für `Lektion` mit mehreren Feldern; E2E: neue `mehrere-formen.spec.ts` (Sohn tippt vier Formen in vier
  Reihen) – zugleich Rollengang.
- Reviewer: `pugling-reviewer` und `frontend-reviewer`.

## Verlauf

- **2026-11-17** — angelegt aus dem Chat mit dem Vater.
- **2026-11-17** — ausformuliert: Ursache sind die Buchstabenkästchen (eine Maske über den ganzen Eintrag);
  an der DB-Kopie 22 mehrteilige Einträge auf der getippten Seite gemessen, fast alle französische Formen;
  acht offene Punkte mit Empfehlung.
- **2026-11-17** — gegrillt mit dem Vater: sieben Entscheidungen, alle nach Empfehlung; teilweise richtig
  zählt halb wie in B-624, B-625 hängt damit an B-624.
- **2026-11-17** — geschätzt: L, beides, keine Migration, kein Vertragsbruch (nur additive Felder);
  hängt an B-624.
- **2026-11-17** — Nachtrag aus B-626/3: Schrägstrich ohne Leerzeichen trennt Teile (Entscheidung 8, AK8);
  hängt jetzt an B-624 und B-626. Größe unverändert L.
- **2026-12-02** — Nachtlauf f, Sprint 1: gebaut auf Branch `claude/nachtlauf-2026-12-03-f-f63c80`. Backend: eine
  Zerlegung `AnswerVariants.Parts` (+ `WholeForms`), Senke `AnswerGrader.GradeTyped` (maximale Zuordnung Feld→Teil),
  Karte `answerFields`/`answerPatterns`, Antwort `givenParts`, Ergebnis `fieldResults`/`partlyRight`; Frontend:
  `Antwortfelder` in Lektion, Test, Bonus, Mischrunde, Vater-Vorschau, ✔/✘ je Feld. Suite 3200/3200, Vitest
  1684/1684 (nach Anpassung), E2E `mehrere-formen.spec.ts` 1 passed. **Bleibt `in-arbeit`:** der Lauf hielt am
  Fünfer-Zähler (9 > 5). Offene Funde, alle noch zu beheben (Fix-Richtung je Zeile):
  1. 🔴 Erleichterte Lernkarte (`frontend/src/sohn/Lernkarte.tsx:153`) schickt den rohen Wert mit dem internen
     Trenner `\u001f`, ohne `givenParts` → richtige Felder gelten als falsch. Fix: `antwortNutzlast(erinnert, karte)`;
     besser die Nutzlast in `Antwortflaeche` selbst bauen, damit kein Aufrufer sie vergessen kann.
  2. 🟡 Dieselbe Karte wertet serverseitig mit `Matches` statt `GradeTyped`
     (`PositionPracticeController.LearnCardReviewAsync`) – auch korrekt verbundene Felder in anderer Reihenfolge
     fallen. Fix: `GradeTyped`, Pfad-Test „erleichterte Lernkarte, beide Felder“.
  3. 🟡 Keine Obergrenze der Felder (`AnswerGrader.GradeTyped`/`Fields`): zehn Synonym-Versuche treffen alle Teile.
     Fix: mehr nicht-leere Felder als Teile ⇒ weder richtig noch halb (Gesamtform bleibt).
  4. 🟡 Auswahl-Stufe und „ / “ im Teil: `GradeTyped` liefert `fieldResults` auch für Karten ohne Felder (Auswahl),
     und ein Teil wie „connaître qn / qc“ wird beim Trennen der verbundenen Antwort erneut geteilt (3 Ergebnisse für
     2 Felder). Fix: Feld-Bedingung aus `CardFacets` an die Wertung geben; beim Trennen Platzhalter-Stücke wieder
     anhängen wie in `Parts`.
  5. 🟡 Kästchen-Modus (`frontend/src/sohn/Antwortfelder.tsx:41`): Enter in jeder Reihe schickt ab, keine Reihe springt
     in die nächste – im Test verliert das Kind die übrigen Formen. Fix: Enter in Reihe i < n−1 fokussiert Reihe i+1.
  6. 🟡 Die Vitest-Fälle bauen die Nutzlast selbst und bewachen die Aufrufer nicht (Fund 1 rutschte so durch). Fix mit
     Fund 1 (Nutzlast aus der Fläche) oder ein Fall je Aufrufer.
  7. 🟡 Üben ordnet ✔/✘ ohne Längenprüfung zu (`SohnPractice.tsx:327`). Fix: wie `ErgebnisZeile` nur bei gleicher Länge.
  🟢 ohne Zählung, offen: veralteter `zuletzt`-Index bei weniger Feldern (`Antwortfelder.tsx:67`); Textmodus ohne
  `role="group"`/`placeholder`/`enterKeyHint`; Vater-Vorschau mit gleichem Feldnamen je Item, Arcade-i18n im Vater-Web
  und ohne ✔/✘ je Form; Kommentar am Feldzweig in `ErgebnisZeile`; Asymmetrie `ReviewEvent.AccentSlip` (= halb) vs.
  `ItemReviewEvent.AccentSlip` (= nur Akzent) kommentieren; die nicht erleichterte Lernkarte hat weiter ein Feld.
  Akzent-Toleranz je Feld ist eine offene Produktfrage → [B-1460](B-1460-akzent-toleranz-je-feld.md).
  Mutantenproben je AK stehen noch aus (nach den Fixes).
- **2026-12-03** — Antworten der Orchestrierung, stellvertretend für den Vater („Ja, wie zuvor“): (a) Akzent je Feld →
  [B-1460](B-1460-akzent-toleranz-je-feld.md), im selben Sprint gebaut. (b) Die Teilwertung „halb“ ab der Hälfte der
  Felder gilt **unabhängig** von `AccentLenient` – Entscheidung 3 bindet sie nicht an den Schalter. (c) ~~Mischrunde
  und Bonus werten Teilantworten bewusst binär~~ – **berichtigt am selben Tag** (die Prämisse „ohne Kasten“ trug nur
  für den Bonus): in der **Mischrunde** zählt eine Teilantwort ab der Hälfte **halb wie im Üben** (Kasten hält, keine
  Münzen, Combo hält; Akzentfelder nur auf einer Position mit `AccentLenient`). Der **Bonus** bleibt binär, weil er
  keinen Kasten schreibt. (d) Die nicht erleichterte
  Lernkarte behält **ein** Feld (der Server zerlegt die Zeile); Entscheidung 2 zählt die Lernkarte nicht auf, sie ist
  Einführung, keine Tipp-Stufe. (e) Die Retro-Regel (Aufrufer-/Wertungsstellen-Liste im Brief) landet die
  Orchestrierung nach dem Merge im `pm-loop`.
- **2026-12-03** — **abgenommen** (Nachtlauf f, Sprint 1b; Commits `bc6a7a1c`, `c5bd9004`). Sieben Review-Funde
  behoben, Mischrunde zählt eine Teilantwort halb wie im Üben (`MixedReviewOutcome.PartlyRight`, sichtbar „nicht alle
  Formen – zählt halb“), Bonus binär. Belege: Suite 3216/3216 (Release), Vitest 1688/1688, E2E `mehrere-formen`,
  `mischrunde`, `lektion`, `bonus`, `sonderzeichen` 5 passed (Ports 5222/5192), Mutanten Backend 11/11 und Frontend
  7/7 rot am benannten Fall, Re-Review beider Reviewer ohne offenes 🔴/🟡. Rollengang Sohn per API an einer Kopie der
  echten DB (:5212): Friedrichs Karte „normal“ (Plan 15, Pos. 166) trägt zwei Felder, „normal“ + leer ⇒ halb, ✔/✘,
  0 Münzen, Kasten 5 hält. Die Mischrunde war in den echten Daten gesperrt (Tagesziele offen) – dort tragen
  `MischrundeWertungTests` und die E2E. Keine Migration, keine neue Abhängigkeit.
