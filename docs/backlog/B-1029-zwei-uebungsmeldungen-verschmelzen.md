---
tags: [typ/story, status/abgenommen, bereich/training, rolle/supervisor, rolle/student]
aliases: [Übungsmeldungen verschmelzen]
status: abgenommen
prio: P3
art: Defekt
groesse: S
wo: backend
migration: ja
vertragsbruch: nein
quelle: docs/pm-sitzung-2026-11-26.md#iteration-193--umgesetzt
grund: ""
ersetzt_durch: []
entgangen_bei: [B-767]
nachgeschaut: 2026-11-29
---

# B-1029 · Zwei Meldungen zu zwei verschiedenen Übungsantworten verschmelzen zu einer

Fund des `pugling-reviewer` zu B-1027 (2026-11-26), bewusst aus Sprint 193 herausgelassen. Der Zusammenlege-Schlüssel einer Meldung
(`ExerciseFeedbackService.cs:51-53`) enthält die beim Melden eingefrorene **Testantwort**; für eine Antwort aus dem **Üben** ist er
`null`. Tippt das Kind „amazong“, meldet „zu streng“, tippt „amazinng“ und meldet wieder, entsteht ein Eintrag mit Zahl 2, der nur
noch „amazinng“ zeigt – gegen Entscheidung 3 von B-767 („ein Eintrag je Antwort“). B-1027 begrenzt die gezeigte Antwort auf die
letzte Meldung; welche Antwort die erste Meldung meinte, geht trotzdem verloren.

Naheliegend: die Übungsantwort beim Melden einfrieren wie die Testantwort (Id der `ItemReviewEvent`-Zeile) und in den Schlüssel
nehmen.

## User Story

Als *Vater* möchte ich je gemeldeter Übungsantwort einen eigenen Eintrag sehen, damit ich weiß, welche Antwort mein Kind
mit einer Meldung meinte, auch wenn es dieselbe Karte zweimal meldet.

## Ist-Stand am Code

- Der Zusammenlege-Schlüssel (`backend/Pugling.Api/Services/Shared/ExerciseFeedbackService.cs:51-53`) besteht aus Kind,
  Übung, Karte, Grund, `TestItemResultId` und Status „offen“. Die Testantwort wird beim Melden eingefroren (`:39-45`),
  eine Übungsantwort nicht.
- Übungsantworten einer Vokabelkarte stehen je Antwort als `ItemReviewEvent` (`Models/ItemProgressEntities.cs:79`), geschrieben
  nur von `ItemProgressService.cs:60`. Gelöscht wird eine Zeile nie einzeln, nur mit dem Kind (Cascade).
- Angezeigt wird die letzte gespeicherte Antwort bis zur **letzten** Meldung (`ChildAnswerAsync`, `:150-180`, B-1027). Bei zwei
  verschmolzenen Meldungen bleibt nur die zweite Antwort sichtbar.
- Eine Übungsantwort auf eine Karte ohne Vokabel-Item wird nirgends gespeichert. Für sie gibt es nichts einzufrieren.

## Die echte Lücke

Eine Meldung aus dem Üben trägt keinen Bezug auf die Antwort, die sie meint. Darum fallen zwei Meldungen zu verschiedenen
Übungsantworten zusammen.

## Entscheidungen

Autonom gegrillt im Nachtlauf R (2026-11-28), `art: Defekt`.

1. **Die letzte Übungsantwort wird beim Melden eingefroren**, als neue nullable Spalte `ExerciseFeedback.ItemReviewEventId`
   (FK, `SetNull`). Sie gehört in den Schlüssel wie `TestItemResultId`. Begründung: dasselbe Muster wie B-767 Entscheidung 1.
   Die Id ist eindeutig, ein Vergleich über den Antworttext würde zwei gleiche Fehlversuche fälschlich trennen. Kosten: eine
   Migration (nur eine Spalte, Bestandszeilen bleiben `null`).
2. **Die Anzeige nimmt die eingefrorene Übungsantwort**, wenn eine da ist. Ohne sie (Altbestand, Karte ohne Vokabel-Item)
   bleibt die Regel von B-1027. Der Vergleich „Test oder Üben, was ist jünger“ bleibt. Kosten: keine.
3. **Altbestand verschmilzt nicht mit neuen Meldungen**, sobald eine Übungsantwort existiert: ein offener Alt-Eintrag (`null`)
   und eine neue Meldung (Id gesetzt) haben verschiedene Schlüssel. Das ist richtig, weil der Alt-Eintrag nicht sagt, welche
   Antwort er meinte. Kosten: höchstens ein zweiter Eintrag je Karte in der Übergangszeit.

4. **Ein Zug im Turmspiel wird nicht eingefroren** (`Source = Game`): Seine „Antwort“ ist ein Griff aufs Spielfeld, kein
   getipptes Wort. Vorbild ist der Tagesplaner (`DailyPlanner.cs:210`), der die Spielzeilen ebenso auslässt. Ein Nachtrag
   des Vaters (B-542) schreibt in die Historie des Kindes und ist hier nicht unterscheidbar. Das steht als Grenze im Kommentar.
   *Ergänzt nach dem Review (Nachtlauf R).* Kosten: keine.

## Akzeptanzkriterien

1. Kind tippt „amazong“, meldet „zu streng“, tippt „amazinng“, meldet wieder: zwei offene Einträge mit Zahl 1, der erste zeigt
   „amazong“, der zweite „amazinng“. *Rot, wenn* die Event-Id nicht im Schlüssel steht (ein Eintrag, Zahl 2).
2. Zweimal melden ohne neue Antwort dazwischen: ein Eintrag mit Zahl 2. *Rot, wenn* jede Meldung eine eigene Zeile anlegt.
3. Ein Eintrag zeigt die eingefrorene Antwort, auch wenn das Kind danach und vor einer weiteren Meldung zu einem anderen Grund
   anders getippt hat. *Rot, wenn* die Anzeige weiter „die letzte bis zur letzten Meldung“ liest.
4. Die Migration nimmt Bestandszeilen mit (`ItemReviewEventId` `null`), und Kind-Löschen nimmt Meldung und Event ohne Fehler mit.

## Schätzung

**Größe S**, `wo: backend`, `migration: ja` (eine Spalte), `vertragsbruch: nein` (der Vertrag ändert sich nicht).

### Risiken

- Die Tabelle der FK-Löschregeln in `SchemaGuardTests` braucht eine Zeile (G-Tor).
- Lauf Q baut parallel Migrationen. Beim Merge muss die spätere Migration auf die frühere aufgesetzt werden.

### Angriffsplan

1. Spalte + Navigation, EF-Konfiguration (`SetNull`), Zeile im Schema-Tor, Migration `FeedbackPracticeAnswer`.
2. `ReportAsync`: Event-Id einfrieren (Kind, `ExerciseItemId`, Antwort nicht `null`, neueste), in den Schlüssel.
3. `ChildAnswerAsync`: eingefrorene Antwort bevorzugen.

### Testweg

`ExerciseFeedbackTests`: AK 1–3 über echte Übungsantworten (`/practice/review`), AK 4 über den Migrationstest-Mechanismus bzw.
Kind-Löschen. Reviewer `pugling-reviewer`.

## Verlauf

- **2026-11-26** — angelegt aus dem Review von B-1027 (Sprint 193).
- **2026-11-28** — ausformuliert, autonom gegrillt (`art: Defekt`) und geschätzt im Nachtlauf R: S, Migration.
- **2026-11-29** — gebaut im Nachtlauf R, Sprint R2. Neue Spalte `ExerciseFeedback.ItemReviewEventId` (FK `SetNull`), Migration
  `20261128232515_FeedbackPracticeAnswer`, Zeile im Schema-Tor. `ReportAsync` friert die letzte gespeicherte Antwort des Kindes auf
  das Vokabel-Item der Karte ein (ohne Turmzüge) und nimmt sie in den Schlüssel; `ChildAnswerAsync` zeigt die eingefrorene Antwort,
  ältere Meldungen lesen weiter nach B-1027.
- AK 1, zwei Antworten → `ExerciseFeedbackTests.cs` `Zwei_Uebungsantworten_ergeben_zwei_Eintraege`; M6 (Event nicht im Schlüssel) → rot.
- AK 2, dieselbe Antwort → `Dieselbe_Uebungsantwort_zweimal_gemeldet_bleibt_ein_Eintrag`; M7 (nicht gespeichert), M8 (ohne
  Kind), M9 (ohne Text), M10 (anderes Item), M11 (Turmzug zählt) → rot.
- AK 3, Anzeige der eingefrorenen Antwort → derselbe Test (Turmzug vor der zweiten Meldung); M12 (Anzeige liest die neueste statt
  der eingefrorenen) → rot.
- AK 4, Migration → Probe an der Kopie der echten DB (`kopie-server.sh`, :5231): 13 von 13 Meldungen, Summe der Zahlen 14 wie in
  der echten DB, `ItemReviewEventId` überall leer, FK `SET NULL`. EF meldet beim Neubau der Tabelle wie bei jeder FK-Ergänzung auf
  SQLite, dass `PRAGMA foreign_keys = 0` außerhalb der Transaktion läuft (Vorbild B-767, schon an der echten DB gelaufen).
  Kind-Löschen: Absichtserklärung im Test, die Löschregel hält `SchemaGuardTests`.

Mutanten-Probe nach der letzten Änderung (`mutant-probe.py`, Debug, gemeinsam mit B-971):

| Mutante | Stelle | erwartet | gemessen |
|---|---|---|---|
| M1 | FeedbackCorrectionService.cs:104 | red | red |
| M2 | FeedbackCorrectionService.cs:104 | red | red |
| M3 | FeedbackCorrectionService.cs:104 | red | red |
| M4 | FeedbackCorrectionService.cs:106 | red | red |
| M5 | FeedbackCorrectionService.cs:33 | red | red |
| M6 | ExerciseFeedbackService.cs:63 | red | red |
| M7 | ExerciseFeedbackService.cs:74 | red | red |
| M8 | ExerciseFeedbackService.cs:52 | red | red |
| M9 | ExerciseFeedbackService.cs:52 | red | red |
| M10 | ExerciseFeedbackService.cs:52 | red | red |
| M11 | ExerciseFeedbackService.cs:52 | red | red |
| M12 | ExerciseFeedbackService.cs:181 | red | red |

Grundlinie nach dem Zurückspielen grün.

- Review (`pugling-reviewer`): 🟡 der Kommentar behauptete, nur das Kind schreibe die Historie (ein Nachtrag des Vaters tut es
  auch), und ein Turmzug wäre eingefroren worden → Entscheidung 4, Filter, Kommentar berichtigt (M11). 🟡 AK 3 hatte keinen Test
  und die Anzeige war zunächst unverändert gelassen → Anzeige liest die eingefrorene Antwort (M12). 🟢 offen: Bei einer Meldung zu
  einer Testantwort trennt der Schlüssel jetzt auch nach Übungsantwort (zwei Zeilen zu einer Testantwort möglich, die Korrektur
  zählt je Antwort einmal).
- Roter Bestandstest in der vollen Suite: `MeldungBuchtNachMigrationTests` lud die ganze Meldung auf einem älteren Schema → projiziert.
- Suite (Release) nach allen Änderungen: 2783 grün, 1 rot (B-1150, außerhalb des Diffs).
- Rollengang (Sohn meldet, Vater sieht): E2E `rueckmeldung.spec.ts`, `meldung-berechtigt.spec.ts`, `ein-meldungsplatz.spec.ts` auf
  :5232/:5182, 4 passed.
- **2026-11-29** — `abgenommen` (Nachtlauf R).
- **2026-11-29** — Nachschau (Retro Sprint R3): ohne Befund. Geprüft: `ReportAsync` hat genau einen Aufrufer (`Student/ExerciseFeedbackController.cs:71`), der `card` aus `ItemsOfAsync` des heute gespielten Levels nimmt; damit ist `card.ItemId` das Item der gemeldeten Stufe, und der eingefrorene Event gehört zu derselben Karte, die `ChildAnswerAsync` über `ExerciseItemId` liest.
