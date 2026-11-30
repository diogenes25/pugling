---
tags: [typ/story, status/abgenommen, bereich/motivation, rolle/student, lerntechnik/vokabeln]
aliases: [Wissens-Prozent, Wissensgrad]
status: abgenommen
prio: P1
art: Wunsch
groesse: L
wo: beides
migration: nein
vertragsbruch: ja
quelle: docs/blox-fruits-motivationsplan.md#a-hoher-hebel-überschaubarer-aufwand-zuerst
unverifiziert: false
grund: ""
ersetzt_durch: []
---

# B-1158 · Wissens-Prozent je Vokabel: wie wertig ist das Wissen?

## User Story

Als **Sohn** möchte ich an jeder Vokabel sehen, wie gut ich sie schon kann, damit ich merke, dass mein Üben sie
„wertvoller" macht und ich weiß, welche noch wackeln. Als **Vater** möchte ich dasselbe, damit „gemeistert" ehrlich
ist: aus dem Kopf getippt zählt mehr als nur gesehen. Der Wert ist die Grundlage für die Sammelkarten
([B-1157](B-1157-sammelkarten-aus-gemeisterten-vokabeln.md)).

## Ist-Stand am Code

- **Es gibt schon einen Prozentwert je Vokabel, aber er misst nur die Leitner-Box.** `MasteryPercent` ist eine reine
  Funktion der Box: 0 / 25 / 50 / 75 / 100 % bei Box 1–5 (`ItemProgressService.cs:17-18`, gesetzt in `:83`). Eine richtige
  Antwort hebt die Box um eins, eine falsche setzt sie auf 1 zurück (`:82`).
- **Die Art des Wissens zählt dabei nicht.** Ein getippter Treffer und eine Selbstauskunft „wusste ich" heben die Box
  gleich. Die Übungsart ist aber vorhanden und wird gespeichert: `ItemReviewEvent.StageValue` (`ItemProgressEntities.cs:100`)
  mit den Stufen `ShowBoth`=1 (gesehen), `SelfAssess`=2, `LetterBoxes`=3, `FreeText`=4, `Audio`=5 (Diktat),
  `MultipleChoice`=6, `LetterScramble`=7, `LearnCard`=8 (`StudyPlanEntities.cs:50-75`). Dazu `GivenAnswer`, `WasCorrect`,
  `AccentSlip`, `ErrorKind` (`ItemProgressEntities.cs:102-115`) und der Tag der Antwort (`:126`). Aus der Historie ließe sich
  also ein gewichteter Wert **nachrechnen**, auch rückwirkend.
- **Anti-Farming sitzt im selben Schreibweg:** `countsForMastery` (`ItemProgressService.cs:62`). Nicht zählen die
  Lernkarte (`PositionPracticeController.cs:940-956`, mit `countsForMastery: false`) und wiederholte Karten derselben
  Sitzung. Die Ereignisse werden trotzdem als Historie geschrieben.
- **Turm-Spiel:** schreibt in dieselbe Historie (Stufe 0, Quelle `Game`, `TowerGameService.cs:358`) und zählt auch heute
  für die Beherrschung, aber ein richtiger Treffer auf dasselbe Wort nur einmal je Tag (`:353-354`), ein Fehler immer.
  Getippt wird im Spiel nie, es ist ein Zuordnen unter den Wörtern des Spielfelds.
- **Lernkarte:** Abschreiben und Aufdecken hinterlassen **kein** Ereignis; geschrieben wird nur der letzte Schritt, das
  Aufschreiben aus dem Gedächtnis (Stufe 8 mit `GivenAnswer`, `PositionPracticeController.cs:954-956`). Das erste richtige
  Aufschreiben ohne Hilfe setzt zusätzlich `ImprintedAt` (`:930`).
- **Alles, was am Prozentwert hängt, würde sich mitändern:** Ziele und Missionen (`ObjectiveEvaluationService.cs:29-35`,
  `AvgMastery`/`MasteredPercent`/`MaxWeakItems`), die „schwach"-Schwelle 50 % (`ItemProgressEntities.cs:57`), der
  Klassenarbeits-Bericht (`ChildClassTestsController.cs:77`) und das Rollup je Wort (`ChildVocabularyProgressController.cs:81-92`).
- **Anzeige nur beim Vater:** `MasteryPill` (`frontend/src/components/MasteryPill.tsx:10`), eingebunden in
  `VaterLernstand.tsx:245/297/474` und `PlanPositions.tsx:1126`. In der Sohn-Oberfläche (`frontend/src/sohn`) fand ich
  keinen Treffer für Beherrschung oder die Vokabel-Fortschritts-Route.
- **Kein Vergessen:** Der Wert sinkt nur durch einen Fehler (Box auf 1). Eine Pause ändert ihn nicht. `LastAnswerAt`
  ist gespeichert (`ItemProgressEntities.cs:69`), wird dafür aber nicht benutzt.
- **Nicht gefunden:** eine Auswertung je Buchstabe. Die falsch geschriebene Antwort liegt als `GivenAnswer` vor,
  Buchstabenfehler wären ableitbar, nichts rechnet sie heute.

## Die echte Lücke

Der Prozentwert sagt „wie weit in der Leitner-Leiter", nicht „wie wertig das Wissen ist". Zwei Dinge fehlen: ein Gewicht
nach Art des Wissens samt Vergessen über Zeit, und eine Anzeige für den Sohn. Beides **ohne** die Bedeutung von
`MasteryPercent` zu ändern, weil Ziele, Missionen, Klassenarbeiten und Schwach-Filter daran hängen.

## Offene Punkte

1. ~~Neuer Wert neben `MasteryPercent` oder dessen Ersatz?~~ → Entscheidung 1.
2. Berechnen oder speichern? **Zurückgestellt auf `geschaetzt`** (technische Frage); Empfehlung: aus `ItemReviewEvent`
   berechnen, weil es rückwirkend für den Bestand gilt und keine Migration braucht.
3. ~~Gewichtung je Stufe.~~ → Entscheidung 2.
4. ~~Wiederholung und Vergessen.~~ → Entscheidung 3.
5. ~~„Gehört" und „abgeschrieben".~~ → Entscheidung 4.
6. **Buchstaben-Profil** (welche Buchstaben oft falsch sind): **ausdrücklich zurückgestellt**, eigene Story. Der Wissensgrad
   nutzt `AccentSlip`/`ErrorKind` nur als Abzug.
7. ~~Anzeige für den Sohn.~~ → Entscheidung 5.
8. ~~Turm-Spiel und Anti-Farming.~~ → Entscheidung 6.

## Entscheidungen

1. **Der Wissensgrad steht neben der Beherrschung.** `MasteryPercent` und alles, was daran hängt (Ziele, Missionen,
   Klassenarbeits-Bericht, Schwach-Filter), bleibt unverändert. Der Sohn sieht nur den Wissensgrad, der Vater beide.
   *Kosten:* zwei Zahlen, die auseinanderlaufen können (fünfmal „wusste ich" ergibt Beherrschung 100 %, aber einen niedrigen
   Wissensgrad); der Vater muss „sitzt" (Box) und „Wissensgrad" (wertig) unterscheiden.
2. **Gewichtung nach Art des Wissens**, als Anteil am vollen Wert: gesehen 10 % < selbst eingeschätzt 25 % < gewählt 40 %
   < Buchstabenkästchen/Wirrwarr 60 % < frei getippt/Diktat 100 %. Nur richtige Antworten zählen, ein Fehler zieht ab.
   Die Zahlen stehen in einer Tabelle und lassen sich ändern, die Rangfolge ist die Entscheidung.
   *Kosten:* eine geratene Auswahl und eine geschönte Selbstauskunft bleiben ein Rest-Fehler (daher 40 und 25 statt 50 und 30).
3. **Der Wert sinkt nach der Leitner-Fälligkeit**, höchstens auf die Hälfte seines Werts; ein richtiges Wiederholen holt ihn
   sofort zurück. Eine bereits freigeschaltete **Sammelkarte bleibt** (B-1157); nur die Anzeige zeigt „wackelt".
   *Kosten:* Friedrich sieht Zahlen fallen, ohne etwas falsch gemacht zu haben; dafür hat er einen echten Grund zum Wiederholen.
4. **Das Aufschreiben aus dem Gedächtnis auf der Lernkarte (Stufe 8) zählt mit 60 %, einmal je Wort.** Gehört und
   abgeschrieben werden in dieser Story nicht gewichtet, weil sie nicht gespeichert sind.
   *Kosten:* ein neues Wort steht nach der ersten Lernkarte schon über null, zum Teil „geschenkt", bis der erste Test kommt.
5. **Der Sohn sieht den Wissensgrad in der Wortliste (Balken mit Prozent, schwächste zuerst) und nach jeder gewerteten
   Antwort als Sprung** („40 % → 100 %"; bei einem Fehler der Rückgang).
   *Kosten:* der Server schickt den neuen Wert mit jeder Antwort mit, das ändert die Antworten der Üb- und Test-Endpunkte
   (`vertragsbruch: ja`: Client, Frontend und die `unknown_field`-Wächter ziehen nach); ein Fehler zeigt sofort den Rückgang.
   Der Sprung ist zugleich die Anzeige von [B-1155](B-1155-lautes-feedback-bei-richtigen-antworten.md) und wird dort nicht
   ein zweites Mal gebaut.
6. **Treffer im Turm-Spiel zählen wie „gewählt" (40 %)**, mit der bestehenden Tagessperre. Durchs Spielen allein steigt der
   Wert nie über 40 %; für mehr muss das Wort im Üben oder Test getippt werden.
   *Kosten:* wer nur spielt, bleibt bei 40 % stehen und kann das frustrierend finden.

7. **Die Sohn-Wortliste zeigt je Wort die Vorgabeseite und den Wissensgrad; die Lösung erscheint erst auf Antippen.**
   *Kosten:* ein Tipp mehr, wer eine Lösung nachsehen will, und die Oberfläche braucht einen aufklappbaren Zustand je Zeile.
   Das Nachschlagen vor einem Test wird erschwert, nicht verhindert: die Lösung bleibt in der Antwort des Servers, die
   Ausnahme in `ConventionGuardTests.cs:567` bleibt die Begründung dafür.

## Akzeptanzkriterien

- Jede Vokabel eines Kindes hat einen Wissensgrad von 0–100 %, berechnet aus Übungsart, Treffern und Alter der Antworten.
- Eine getippte richtige Antwort bringt mehr als eine Selbstauskunft, eine Auswahl liegt dazwischen; eine Stufe ohne Treffer
  bringt nichts. Die Rangfolge gilt auch für die Lernkarte (Stufe 8, einmal je Wort) und das Turm-Spiel (wie „gewählt").
- Das Turm-Spiel allein hebt den Wissensgrad eines Worts nie über 40 %.
- Nach der Fälligkeit des Worts sinkt der Wert, höchstens auf die Hälfte; ein richtiges Wiederholen setzt ihn zurück.
  Nach einem Fehler sinkt er sofort.
- `MasteryPercent` und alles, was daran hängt (Ziele, Missionen, Klassenarbeits-Bericht, Schwach-Filter), bleibt unverändert;
  die vorhandenen Tests dazu bleiben grün.
- Der Sohn sieht den Wissensgrad je Wort in der Wortliste und nach jeder gewerteten Antwort als Sprung von-nach; der Vater
  sieht daneben seine Box-Anzeige weiter.
- In der Sohn-Wortliste ist die Lösung eines Worts zunächst verborgen und erscheint erst auf Antippen der Zeile.
- Je Stufe belegt ein eigener Test, dass der Wert für diese Stufe anders ausfällt; die Gewichtstabelle zu vertauschen macht
  mindestens einen Test rot (Defektinjektion). Ebenso je eine Probe für den Abzug nach Fälligkeit, den Deckel bei der Hälfte
  und die Tagessperre des Spiels.
- Der Wissensgrad zählt keine Antwort, die auch für die Beherrschung nicht zählt (Anti-Farming, außer der Lernkarte nach
  Entscheidung 4).

## Schätzung

**Größe L** (Anker: breit, nicht tief). Keine Schemaänderung, aber `ReviewOutcome` und drei weitere Antwort-Verträge
ändern sich, ein Sohn-Bildschirm entsteht neu, und drei Oberflächen zeigen den Wert. Zwei Commit-Etappen, damit nichts
halb liegt: **(1)** Rechner, Lesepfad und Vater-Anzeige, **(2)** Sohn-Wortliste und Sprung nach der Antwort.

- **`wo: beides`**, Backend zuerst (API-First). Beide Reviewer vor der Abnahme: `pugling-reviewer`, dann `frontend-reviewer`.
- **`migration: nein`**, solange der Wert aus `ItemReviewEvent` berechnet wird (Entscheidung zu Punkt 2 hier gefasst). Wird
  er später gespeichert (nur wenn die Messung es zeigt), gilt `ja` mit einer Migration, die den Bestand rückrechnet.
- **`vertragsbruch: ja`**: neues Feld am Rollup/Eintrag des Lernstands (`WordMasteryResponse`, `ItemProgressResponse`,
  `ProgressDtos.cs:41-54`) und der Vorher-/Nachher-Wert an den Antwort-Verträgen. Client, Frontend (`npm run gen:contract`),
  OpenAPI-Dokument und die `unknown_field`-Wächter ziehen nach.

### Angriffsplan (Reihenfolge)

1. **Rechner als reine Funktion** in `Services/Shared` mit der Gewichtstabelle aus Entscheidung 2, dem Abzug bei Fehler,
   dem Zerfall mit Deckel und den Sonderfällen (Lernkarte einmal, Turm-Spiel höchstens 40 %). Eine Tabelle, ein Ort. Unit-Tests
   je Stufe.
2. **Lesepfad:** der Wert je Wort aus `ItemReviewEvent` (eine gruppierte Abfrage je Kind, nicht je Wort), ins Rollup
   `by-word` und in den Eintrag je Item. `MasteryPercent` und seine Leser bleiben unberührt.
3. **Antwort-Verträge** (Entscheidung 5): Vorher-/Nachher-Wert an `ReviewOutcome` (zwei Konstruktionsstellen,
   `PositionPracticeController.cs:870`, `:975`; `Box` steht dort schon), an `TowerAssignResult` (`TowerGameDtos.cs:88`), an die
   Ergebnis-Zeile je Wort von Test und Mischrunde (`MixedReviewOutcome`, `MixedReviewDtos.cs:61`; Test: `SubmitResponse`,
   `TestDtos.cs:130`).
4. **Vertrag, Client, OpenAPI, `gen:contract`.**
5. **Vater-Anzeige:** der Wissensgrad neben `MasteryPill` (`VaterLernstand.tsx:245/297/474`, `PlanPositions.tsx:1126`).
6. **Sohn:** Wortliste neu (Quelle: `by-word`, schwächste zuerst, Balken mit Prozent) und der Sprung im Üben und auf der
   Ergebnis-Seite (`SohnPractice.tsx`, `TestResult.tsx`).

### Annahmen, die ich beim Schätzen getroffen habe (bitte gegenlesen)

- **„Nach jeder gewerteten Antwort" gilt im Üben und im Turm-Vertrag sofort, im Test erst auf der Ergebnis-Seite.** Der Test
  verrät das Ergebnis während der Runde nicht: `AnswerAck` trägt nur `Done/Cursor/Total` (`TestDtos.cs:69`). Ein Sprung
  mitten im Test wäre ein Spoiler und widerspräche dem Anti-Cheat. Dasselbe gilt für die Mischrunde.
- **Das Turm-Spiel (GDScript, `game/`) liefert das Feld mit, zeigt den Sprung aber in dieser Story nicht.** Ein zweiter
  Bildschirm in einem anderen Projekt bräuchte eine eigene Handy-Runde; die Antwort bekommt das Feld, das Spiel lässt es weg.

### Risiken

1. **Woher kommt die Fälligkeit für den Zerfall?** `ItemProgress` kennt keine (`ItemProgressEntities.cs:36-72`: nur `Box` und
   `LastAnswerAt`); `DueOn` gibt es je Plan-Position (`PositionItemProgress`, `ReviewOutcome.DueOn`). Entscheidung 3 sagt
   „nach der Leitner-Fälligkeit". Vorschlag: die früheste Fälligkeit des Worts über alle Positionen, ohne Position (Übung
   gelöscht) die Box-Intervalle der Voreinstellung. Beim Bauen zuerst klären und mit einem Fall belegen.
2. ~~**Sohn-Wortliste als Spickzettel.**~~ → Entscheidung 7. Das Rollup `by-word` gibt `Translation` heraus; die Ausnahme in
   `ConventionGuardTests.cs:567` gilt, weil eine Zeile nur für ein schon beantwortetes Wort existiert. Offen bleibt, dass
   die Liste ohne Maßnahme vor einem Test ein Nachschlagewerk wäre.
3. **Abfragekosten.** Der Wert je Wort wird aus der Historie gerechnet; bei einem Kind mit vielen Antworten und einer Liste
   über alle Wörter ist das eine breite Gruppierung. Messen an Friedrichs echter Kopie der DB, nicht an der Testdatenbank.
4. **`ReviewOutcome` trägt schon 15 Felder** (`PracticeDtos.cs:197-200`); ein sechzehntes verschärft den Wunsch nach einem
   Unterrecord. Ein Umbau jetzt würde mehr Clients treffen; hier nur ein Feld ergänzen und den Umbau als eigene Aufräum-Story
   vermerken.
5. **Kopplung an B-1155 und B-1157.** Der Sprung ist die Anzeige von B-1155; die Sammelkarten (B-1157) lesen den Wissensgrad.
   Ändert sich die Tabelle später, ändern sich Karten-Seltenheit und Freischalt-Schwelle mit.

### Testweg

- **Unit:** neue Testklasse `WissensgradRechnerTests` — je Stufe ein Fall, Zerfall, Deckel bei der Hälfte, Wiederholung,
  Lernkarte einmal, Turm-Spiel höchstens 40 %. Defektinjektion: Gewichtstabelle vertauschen, Deckel weglassen, Zerfall
  vor der Fälligkeit — jeder Eingriff muss mindestens einen Test rot machen.
- **Integration (`Pugling.Api.Tests`):** `WissensgradTests` über `by-word` und die Antwort-Verträge (Üben, Turm, Test-Ergebnis,
  Mischrunde); dazu ein Test, dass `MasteryPercent` für denselben Antwortverlauf **gleich bleibt** wie vorher.
- **Bestehende, die kippen:** `DocsCaptureTests` (schreibt `docs/api-examples`), das OpenAPI-Dokument, Frontend-Tests mit
  gespielten Antworten (`reviewFeedback.test.ts`).
- **E2E:** eine eigene Spec `frontend/e2e/wissensgrad.spec.ts` (eine Fläche je Spec): Sohn übt ein Wort, sieht den Sprung,
  öffnet die Wortliste. Dazu der Rollengang als Sohn und als Vater an der laufenden App und `/smoke-test` gegen die Wegwerf-DB.

## Beim Bauen gefunden und entschieden

- **Bestandszeilen vor B-732 haben keinen Kasten** (`BoxBefore` leer): ohne Regel läse jedes Wort, das die Söhne vor dem
  2026-11-25 gelernt haben, 0 %. Es gilt die Regel der Tagesauswertung (`DailyEvaluationService.Counts`: eine getippte
  Antwort außerhalb der Lernkarte zählt, eine Selbsteinschätzung dieser Zeit nicht). Abweichung: hat ein Kind noch keine Zeile
  mit Kasten, gibt es nichts Altes zu erklären (`DateTime.MinValue` statt `MaxValue` der Tagesauswertung) – sonst höbe der
  erste nicht gezählte getippte Versuch eines neuen Kindes (eine erleichterte Lernkarte) ein Wort an, das niemand kann.
- **Der Zerfall liest die Pause des Wortes**, nicht eines Items: der Stand mit der jüngsten letzten Antwort über alle Items des
  Worts, wie die Liste ihn liest. Er nimmt die Standard-Intervalle der Leitner-Leiter (`PositionPlayService.DefaultIntervalDays`),
  nicht die einer Position: der Wissensgrad gilt je Wort über alle Pläne, eine Position gibt es dafür nicht. (Risiko 1 der
  Schätzung: so gelöst.)
- **Sprung `From`/`To` und Zerfall:** `From` ist der zerfallene Wert, `To` rechnet aus der Historie ohne Zerfall. Ein Treffer
  nach langer Pause holt zurück (50 → 100, Entscheidung 3). Ein Fehler nach langer Pause zeigt dagegen **keinen zweiten
  Rückgang** (50 → 50 und damit keine Zeile): der Zerfall wird beim Lesen angewandt und nicht in die Historie eingebacken, der
  halbierte Wert fällt mit dem schon gezeigten zusammen. Das ist die Folge des Modells „Zerfall beim Lesen" und kostet: Pause
  plus Fehler kostet sichtbar so viel wie die Pause allein. Den Zerfall in die Historie einzubacken wäre eine eigene
  Entscheidung (Intervall je Ereignis, Kasten je Ereignis) und ist nicht gebaut.
- **Das Turm-Spiel zeigt den Sprung nicht** (wie geschätzt): `TowerAssignResult` trägt das Feld, das Spiel lässt es weg.
- **Abfragekosten:** je gewerteter Antwort drei Lesungen (Historie des Worts, Grenze der Altzeilen, Stand des Worts). Nicht an
  einer Kopie der echten DB gemessen; eine Test-Abgabe mit vielen Antworten ist die breiteste Stelle.
- **Grenze der Wortliste:** der Server schneidet das Rollup nach der Beherrschung bei 500 Wörtern, die Seite ordnet nur, was sie
  bekommt; bei mehr Wörtern können schwache fehlen (die Seite sagt „die ersten N von M"). Server-Sortierung nach dem
  Wissensgrad wäre eine Folgestory.
- **Falsche Lernkarte:** ein falscher Erinnerungsversuch zieht nichts ab (er ist kein Beleg, Test
  `Eine_falsche_Lernkarte_bewegt_nichts`). Die Story sagt dazu nichts; so entschieden, weil die Lernkarte ohnehin wiederholt
  wird, bis sie sitzt.

## Verlauf

- **2026-11-29** — angelegt aus dem Gespräch zum Motivationsplan (Wunsch: Prozentsatz je Vokabel, gewichtet nach Art des Wissens).
- **2026-11-29** — `idee` → `ausformuliert`: Ist-Stand gegen Code belegt (`MasteryPercent` ist nur Box, Historie mit Stufe
  vorhanden, Anzeige nur beim Vater), acht Fragen mit Empfehlung für die Grill-Runde.
- **2026-11-29** — `ausformuliert` → `gegrillt`: sechs Entscheidungen mit dem Nutzer im Dialog (Wissensgrad neben Beherrschung,
  Gewichtung, Vergessen mit Deckel, Lernkarte 60 %, Sprung nach jeder Antwort, Turm-Spiel 40 %); „berechnen oder speichern"
  auf `geschaetzt` zurückgestellt, Buchstaben-Profil eigene Story.
- **2026-11-29** — `gegrillt` → `geschaetzt`: Größe L, keine Migration, Vertragsbruch ja; Angriffsplan in zwei Etappen,
  fünf Risiken (Fälligkeit für den Zerfall fehlt am Item, Sohn-Wortliste als Spickzettel), zwei Annahmen zur Anzeige im Test
  und im Turm-Spiel.
- **2026-11-29** — Entscheidung 7 im Dialog nachgetragen (Sohn-Wortliste: Lösung erst auf Antippen); Risiko 2 erledigt, Stufe bleibt `geschaetzt`.
- **2026-11-29** — `geschaetzt` → `in-arbeit`: gebaut im Worktree `b-1158` (Branch `b-1158-wissensgrad`). Backend-Review und
  Frontend-Review gelesen und eingearbeitet (Bestandszeilen ohne Kasten, Pause über alle Items eines Worts, Wortliste mit Weg
  zurück bei Ladefehler und Seiten-Test); Rest unter „Beim Bauen gefunden und entschieden".
- **2026-11-29** — `in-arbeit` → `abgenommen` (Commit `3cca0bce` auf Branch `b-1158-wissensgrad`, nicht gemergt, nicht gepusht).
  Belegt: volle Suite 2851 von 2851 grün (Release, 12 min 18 s; darin 35 neue Fälle: 24 Rechner, 7 über die API, 4 auf Service-Ebene),
  Vitest 1556 von 1556 in 139 Dateien (ein Durchlauf davon riss unter Last eine 4-s-Zeitgrenze in `SohnTest.test.tsx`, allein
  dreimal grün, der Wiederholungslauf grün), Typecheck, `dotnet format --verify-no-changes`, `pugling-reviewer` und
  `frontend-reviewer` (ihre Funde unter „Beim Bauen gefunden und entschieden" eingearbeitet), rote Proben je neuem Verhalten (acht
  im Backend, sieben im Frontend; je am zugehörigen Test rot). Rollengang als Sohn: E2E `wissensgrad.spec.ts` (Kennenlernen,
  Abfrage richtig und falsch mit Sprung 60 → 100 und 60 → 30, „Meine Wörter" ohne Lösung) sowie `erstbegegnung`, `full-flow`,
  `lektion`, `mischrunde`, `test-durchgefallen-ueben` grün (7 von 7). **Nicht gefahren:** die Vater-Anzeige (`VaterLernstand`)
  an der laufenden App – nur gebaut und typgeprüft –, der Markdown-Lint der CI (`markdownlint-cli2` liegt lokal nicht vor), der
  Sprung im Turm-Spiel am Handy (zeigt ihn nicht), und die Abfragekosten an einer Kopie der echten DB.
