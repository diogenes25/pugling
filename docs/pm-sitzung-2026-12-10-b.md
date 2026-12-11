# PM-Sitzung: Nachtlauf Spur b – Robustheit Lernen/Plan

**Datum:** 2026-12-10  ·  **Moderation:** PM (autonomer Backlog-Lauf, Spur b von vier parallelen)
**Teilnehmer:** Creator · Vater (Supervisor) · Sohn (~11, Student) · Entwickler
**Ziel:** Fünf kleine Defekte und Aufräumer rund um Wettläufe, Serie und Testrobustheit am Code prüfen und bauen.
**Branch:** `claude/nachtlauf-2026-12-10-b-734aa1` (Worktree), Basis `dea48efb` (der Worktree stand auf `f7c5b5b9`
und wurde per Fast-Forward auf `main` gebracht).

Rahmen: Freigaben 1–13 aus [docs/nachtlauf.md](nachtlauf.md) und [Backlog-README](backlog/README.md) „Der
Backlog-Lauf" – nur `Defekt`/`Aufräumen` allein grillen, nichts pushen, nicht nach `main`. Reviere der Nachbarspuren:
a = Klassenarbeits-Vorbereitung (Backend), c = Frontend, d = Arcade-Wächter und Daten-Aufräumer. Neue Story-Ids dieser
Spur: ab B-1660.

## Refinement — am Code reproduziert

Jede der fünf Stories stand auf `idee`; vor dem Grillen am Code nachgestellt (Memory „Backlog gegen Code prüfen").

| Story | Befund am Code | Ergebnis |
| --- | --- | --- |
| [B-1601](backlog/B-1601-review-doppelt-auf-frischer-karte.md) | neuer Test `AntwortWettlaufTests` (Regelaufgabe, zwei gleichzeitige erste Antworten, 10 Runden): erwartet `< 500`, gemessen **500** `internal_error` am Stand `dea48efb` | reproduziert |
| [B-1602](backlog/B-1602-uebung-loeschen-gegen-position-anlegen.md) | neuer Test `UebungLoeschenWettlaufTests` (`POST position` neben `DELETE exercise`, 20 Runden): erwartet `400 invalid_reference`, gemessen **500** auf der Anlage (das Löschen gewann, der Insert traf den Fremdschlüssel) | reproduziert, die Story vermutete die andere Seite – beide Reihenfolgen sind offen |
| [B-1639](backlog/B-1639-serie-zaehlt-erledigte-nacharbeit-am-planertag.md) | Wegwerf-Probe: Nacharbeit `CompletedOn` 04.03., Planertag 05.03. mit genau dieser Aufgabe. Tagessicht 0 Ziele/`DutyDone=false`, `ChildStreakAsync(05.03.)` = **2** (04.03. = 1): die Serie zählt den leeren Tag | reproduziert; echter Weg nur über `StampFinishedRemediationAsync` (zurückdatiertes `CompletedOn` nach dem Umstellen auf „bis erledigt“), der Planer selbst plant nur heute |
| [B-1591](backlog/B-1591-pflichtmalus-test-kippt-um-utc-mitternacht.md) | `PflichtMalusTests` nimmt „heute“ aus `DateTime.UtcNow`, der Server aus `TestClock` (durchgereicht) – zwei Uhren, ein Kalender | reproduziert (Lesen + Probe, siehe Verlauf der Story) |
| [B-1494](backlog/B-1494-wortgrenze-tests-ohne-rollenfall.md) | `VocabWordLimitTests` hat keinen fremden Creator/Kind/Supervisor; `OwnershipMatrixTests` deckt die Plan-Routen, nicht die Creator-Routen mit Wortgrenze | bestätigt |

**B-1639 hält an:** die Reparatur entscheidet, ob ein Planertag, dessen einzige Aufgabe vorher erledigt war, die Serie
**trägt** (heute), **übersprungen** wird (wie ein Tag ohne Plan, B-644 Entscheidung 19) oder sie **reißt** (was ein
bloßer `InDayView`-Filter in `DutyStateAsync` täte – `IsCompleteDay` sieht dann keinen Pflicht-Plan). Für den Sohn
sichtbar, Serie und Missionen hängen daran: das ist eine Entscheidung, keine Reparatur (pm-loop Step 5). Story auf
`ausformuliert` mit `wartet_auf`.

## Sprint 1 — Ziel & Umfang

**Sprint-Ziel:** Kein gleichzeitiger Doppelklick endet in einem 500 – weder die erste Antwort des Sohns auf einer
frischen Karte noch das Löschen einer Übung, die der Vater gerade in einen Plan legt –, und die Tests dazu kippen nicht
mit der Uhrzeit.
**Umfang:** B-1601, B-1602, B-1591, B-1494 (vier).

**Entwickler-Brief:**

- **Quelle der Wahrheit:** B-1601 – die Fortschrittszeile `PositionItemProgress` (Unique Position/Übung/Item), angelegt
  von `PositionPlayService.ProgressForAsync`; die Antwort schreibt alles in **einem** `SaveChangesAsync` (Hauptweg
  `PositionPracticeController.Review` und `LearnCardReviewAsync`, `ItemProgressService.RecordAsync` speichert nicht
  selbst). B-1602 – Fremdschlüssel `PlanPosition → Exercise` (`Restrict`), Prüfung `ExerciseUsageQueries.CountBlockingAsync`,
  Sperre `BuildPathLockAsync` (B-860/B-1530, SQLite `BEGIN IMMEDIATE`).
- **Senke B-1601:** das eine Speichern der Antwort. Verliert es das Einfügen der Zeile (SQLite-Code 19), wird die ganze
  Antwort nach `ChangeTracker.Clear()` **einmal** neu gerechnet – so, als käme sie nach der des Gewinners (Vorbild
  B-1542 Entscheidung 1). Nur dieser Fehler wird wiederholt, nur einmal, und nur **das Speichern der Antwort** – was
  danach läuft (Missionen, Abschlussbonus) wiederholt nichts. Nachbarn: zweiter Schreiber derselben Zeile ist der
  Tipp-Abruf (`StampHintAsync`, schon repariert); `ItemProgress` (Unique Kind/Item) wird im selben Speichern angelegt und
  ist mit derselben Wiederholung abgedeckt; die Testantwort (`PositionTestsController`, Zeile 378) hat dieselbe Form →
  nicht in diesem Sprint, eigene Story falls reproduzierbar.
- **Senke B-1602:** beide Seiten unter dieselbe Schreibsperre. `Delete` zählt die Verwendung **in** der Sperre;
  `PlanPositionsController.Create` nimmt die Sperre vor dem Lesen der Übung und bestätigt sie nach dem Speichern.
  Nachbarn (weitere Schreiber eines Verweises auf die Übung, gleiche Form, nicht in diesem Sprint): Klassenarbeit-Übung
  (`KlassenarbeitenController`), Ziel-Meilenstein (`ObjectiveService`), `ClassTestPrepService` (legt Positionen an).
- **B-1591:** die Klasse friert ihre Uhr je Test (`factory.Clock.FreezeNow()`), „heute“ kommt aus derselben Uhr.
  Ausdrücklich **nicht** angefasst: andere Klassen mit `DateTime.UtcNow` für „heute“ (eigene Story, Zählung im Verlauf).
- **B-1494:** reine Testergänzung, je Wortgrenzen-Route ein Fall „fremd“ und „Kind“, innen und außen.
- **Guards:** kein neuer Fehlercode, keine neue Route, kein neuer Routen-Parametertyp, keine Datumsangabe in Meldungen.
- **Migration:** keine. **Vertrag:** unverändert.
- **Testweg:** Wettlauf-Integrationstests in Runden (Vorbild `TippAbrufWettlaufTests`, `ZielLoeschenWettlaufTests`),
  `TippKostetTests`/`ZielLoeschenWettlaufTests` als Regression; Mutanten-Probe nach dem letzten Edit (Debug, Mutantendatei
  in `nachtlauf-2026-12-10-b/`); volle Suite Release.

## Verlauf

- Worktree per Fast-Forward auf `dea48efb` gebracht. Reproduktionen siehe Tabelle.
- Refinement: B-1601, B-1602, B-1591 (Defekt) und B-1494 (Aufräumen) allein gegrillt und geschätzt (alle S); B-1639 auf
  `ausformuliert` mit `wartet_auf` (Entscheidung über die Serie, siehe oben).
- Rote Proben (Auflage 5): B-1601 erwartet `< 500`, gemessen `500`; B-1602 erwartet `400 invalid_reference`, gemessen `500`;
  B-1591 mit eingespritztem Uhrsprung erwartet `-40`, gemessen `-90`; B-1639 (angehalten) erwartet Serie 1, gemessen 2.
  B-1494 ist ein Aufräumer: die neuen Fälle sind am Bestand grün, ihre Last tragen die Mutanten M7–M11.

## Iteration 1 — umgesetzt

**Backend (kein Vertragsbruch, keine Migration, keine neue Route, kein neuer Fehlercode):**

- B-1601: `PositionPracticeController.Review` ruft `ReviewOnceAsync` (der bisherige Rumpf); beide Speicherstellen (Hauptweg,
  `LearnCardReviewAsync`) gehen über `TrySaveAnswerAsync`, das bei SQLite-Code 19 `false` liefert. `Review` leert dann den
  Tracker und rechnet die Antwort einmal neu.
- B-1602: `ExerciseControllerBase.Delete` nimmt die Sperre vor der Verwendungsprüfung; `PlanPositionsController.Create`
  liest die Übung und speichert die Position in einer Transaktion (SQLite `IMMEDIATE`) und bestätigt sie danach.
- B-1591: `PflichtMalusTests.FrozenToday()` friert die Host-Uhr und liest „heute“ daraus, in allen elf Fällen mit Datum.
- B-1494: zwei Fälle in `VocabWordLimitTests` (fremder Creator/Kind an `PUT`, `items`, `refs-from-tags`, Anlegen; fremder
  Supervisor an der Untergrenze).

**Verifikation:** volle Suite `dotnet test Pugling.sln -c Release` vor den 🟢-Nachbesserungen 3484/3484 (`exit=0`, 22 min
bei vier parallelen Spuren); Endstand siehe Abschlussbericht. Mutanten-Probe (Debug, nach dem letzten Code-Edit,
Mutantendatei `nachtlauf-2026-12-10-b/mutanten-sprint1.jsonl` im Scratchpad):

| Mutante | Stelle | erwartet | gemessen |
|---|---|---|---|
| M1 | `PositionPracticeController.cs:1061` Hauptweg speichert ohne `TrySaveAnswerAsync` | rot | rot |
| M2 | `PositionPracticeController.cs:1206` Lernkarte ebenso | rot | rot |
| M3 | `PositionPracticeController.cs:744` `Clear()` → `DetectChanges()` | rot | rot |
| M4 | `PositionPracticeController.cs:891` `alreadyScoredToday` aus | rot | **grün (abweichend)** |
| M4b | `PositionPracticeController.cs:896` `due && !alreadyScoredToday` aus | rot | rot |
| M5 | `ExerciseControllerBase.cs:634` Löschen ohne Sperre | rot | rot |
| M6 | `PlanPositionsController.cs:364` `CommitAsync` → `RollbackAsync` | rot | rot |
| M7–M9 | `EnsureCanWrite` an `PUT`, `refs-from-tags`, `items` | rot | rot |
| M10 | Creator-Rolle → `[Authorize]` | rot | rot |
| M11 | `PlanOwnershipFilter` weg | rot | rot |
| M12 | `PflichtMalusTests.cs:23` Uhr auf morgen 00:00:01 gefroren | grün | grün |
| M13 | von Hand: Anlage ohne Sperre (zwei Zeilen) | rot | rot |

M4 ist kein Beleg: die zweite Antwort zahlt auch ohne `alreadyScoredToday` nicht, weil die erste die Karte in die Zukunft
schiebt; M4b nimmt beide Bedingungen und ist rot.

**Review (`pugling-reviewer`, ein Lauf über den ganzen Diff):** kein 🔴, kein 🟡. 🟢-1 (Wiederholung schluckte auch NOT
NULL/CHECK, beides SQLite-Code 19) behoben – Filter auf die erweiterten Codes 2067/1555/787; 🟢-2 Kommentar; 🟢-3 →
[B-1660](backlog/B-1660-doppelte-antwort-ueberspringt-karte.md) (`Frage`, bestand vorher); 🟢-4 und 🟢-5 als
Absichtserklärungen in Story und Testkommentar benannt. **Zähler Sprint 1: 0** (alle Funde 🟢, Freigabe 10).

## Runde 1 — Re-Review / Abnahme

- **Vater (Supervisor):** an der Kopie der echten DB (Port 5202, nach dem letzten Edit gestartet) legt Adult 1 eine frische
  Übung in Plan 19 und löscht sie im selben Moment, 20 Runden: 13× „Position angelegt / Übung wird verwendet“, 7× „Übung
  nicht gefunden / gelöscht“, kein Serverfehler. Abgenommen.
- **Sohn (Student):** der Doppeltipp ist im Client nicht klickbar (`useAction`); der Gang ist der Integrationstest
  `AntwortWettlaufTests` (zwei Fälle, je 10 Runden), wie bei B-1542. Regressionszeugen: `TippAbrufWettlaufTests`,
  `TippKostetTests`, volle Suite grün. Abgenommen mit diesem Ersatzbeleg.
- **Creator:** Regressionszeuge – `ZielLoeschenWettlaufTests` und `VocabWordLimitTests` grün, das Löschen antwortet
  weiter `409`/`204`; kein Creator-Pfad sonst im Diff.

## Retrospektive

**Nachschau:** B-1542 und B-1530 (die Wettlauf-Vorgänger aus Spur d, Commits `f9880cfc`, `6c9d6ee1`) waren nicht
nachgeschaut. Geprüft: B-1542 – was vor `StampHintAsync` getrackt sein kann (`ItemsOfAsync` speichert seine Medienwahl
selbst vorher, sonst nur Lesen), und dass der Wiederholungsweg Fehler außer dem Wettlauf weiterwirft (zweiter Versuch wirft
selbst) – sauber. B-1530 – Reihenfolge Sperre → Vorstufen-Prüfung → Löschen → Commit gegen `git show 6c9d6ee1`; die damals
bewusst offene Verwendungsprüfung ist B-1602 dieses Sprints, also kein Durchrutscher. `nachgeschaut: 2026-12-11` an beiden.
Index vor dem Lauf: Nachgeschaut 642 von 746.

- **Was die eigenen Tore durchließen:** nichts im Increment. Aufgefallen ist ein Messfehler der eigenen Probe (M4): eine
  Bedingung, die den Fall trägt, war doppelt gedeckt – die erste Mutante hätte als „rot“ eingeplant ein falsches „hält“
  geliefert, wäre sie nicht gemessen worden.
- **Kein Fund von außen.**
- **Vorschlag (nicht gelandet, Freigabe 3):** (b1) ein Wettlauf-Test zählt, ob der Verlierer-Zweig lief – etwa ein
  `Meter`/Zähler „Antwort wiederholt“, den der Test liest –, statt dass nur die rote Mutante belegt, dass die Runden den
  Wettlauf überhaupt treffen (Review 🟢-4, gilt für alle vier `*WettlaufTests`). Kosten: eine Messstelle im Produktcode
  je Wiederholungsweg.
- **Bewusst ungedeckt:** die drei Nachbarn mit derselben Lösch-Form (Klassenarbeit-Übung, Ziel-Meilenstein,
  `ClassTestPrepService`) und zwei gleichzeitige Löschen derselben Übung.

## Abschlussbericht

- **Abgenommen:** [B-1601](backlog/B-1601-review-doppelt-auf-frischer-karte.md),
  [B-1602](backlog/B-1602-uebung-loeschen-gegen-position-anlegen.md),
  [B-1591](backlog/B-1591-pflichtmalus-test-kippt-um-utc-mitternacht.md),
  [B-1494](backlog/B-1494-wortgrenze-tests-ohne-rollenfall.md).
- **Angehalten:** [B-1639](backlog/B-1639-serie-zaehlt-erledigte-nacharbeit-am-planertag.md) (`ausformuliert`,
  `wartet_auf` Vater). **Neu:** [B-1660](backlog/B-1660-doppelte-antwort-ueberspringt-karte.md) (`Frage`, `idee`).
- **Branch:** `claude/nachtlauf-2026-12-10-b-734aa1`, ungepusht, nicht nach `main` gemergt;
  Story-Commits `ee134bdc` (B-1601), `9238efe1` (B-1602), `1a4bda34` (B-1591), `0153f180` (B-1494), Protokoll `8e87c0ab` und dieser Nachtrag.
- **Tests:** volle Suite `dotnet test Pugling.sln -c Release` vor den 🟢-Nachbesserungen 3484/3484 (`exit=0`); Endstand
  3483/3484 – `ContractDocumentTests.Vertragsdokument_TraegtKeinQuelltextFormat` lief unter der Last von vier Spuren nach
  3 min in ein `TaskCanceled` beim Abruf des Vertragsdokuments, allein wiederholt 3/3 grün (`exit=0`); der Diff berührt das
  Dokument nicht. `dotnet format Pugling.sln --verify-no-changes` sauber.
- **Migrationen:** keine. **Vertrag:** unverändert.
- **Zähler:** Sprint 1 bei 0 (nur 🟢-Funde).
- **Offene Fragen an den Vater:**
  1. B-1639: Ein Planertag, dessen einzige Aufgabe eine schon vorher erledigte Nacharbeit ist – soll er die Serie tragen
     (heute), übersprungen werden wie ein Tag ohne Plan, oder sie reißen?
  2. B-1660: Soll eine zweite Antwort auf eine schon beantwortete Karte den Cursor stehen lassen statt die nächste Karte zu
     überspringen?
  3. Retro-Vorschlag (b1): Zähler für den Verlierer-Zweig in Wettlauf-Tests – landen oder verwerfen?
