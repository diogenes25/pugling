---
tags: [typ/protokoll, bereich/pm]
---

# PM-Sitzung: Nachtlauf Spur b – Robustheit bei gleichzeitigen Anfragen

**Datum:** 2026-12-11  ·  **Moderation:** PM (autonomer Backlog-Lauf, Spur b von vier parallelen)
**Teilnehmer:** Creator · Vater (Supervisor) · Sohn (~11, Student) · Entwickler
**Ziel:** Die beiden Wettlauf-Hinweise aus dem Merge-Review vom 2026-12-10 (B-1690, B-1691) am Code prüfen und bauen,
dazu weitere Defekte derselben Familie.
**Branch:** `claude/nachtlauf-2026-12-11-b-aa4e3e` (Worktree), Basis `main` `1c6f01fe` (der Worktree stand schon dort).

Rahmen: Freigaben 1–13 aus [docs/nachtlauf.md](nachtlauf.md) und [Backlog-README](backlog/README.md) „Der
Backlog-Lauf" – nur `Defekt`/`Aufräumen` allein grillen, nichts pushen, nicht nach `main`. Neue Story-Ids dieser Spur:
B-1710 bis B-1719. Kopie-Server nur auf Port 5202. Vorbild: [Spur b vom 2026-12-10](pm-sitzung-2026-12-10-b.md) und
Review-Fix `0930fa58`.

## Refinement — am Code reproduziert

Beide Stories standen auf `idee` („am Code gelesen, nicht nachgestellt“). Vor dem Grillen nachgestellt, Stand
`1c6f01fe`, Debug, je neuer Wettlauf-Test:

| Story | Test (Runden) | erwartet | gemessen |
| --- | --- | --- | --- |
| [B-1690](backlog/B-1690-buendel-und-keyresult-gegen-uebung-loeschen.md) | `BuendelLoeschenWettlaufTests`, 4 Fälle (je 20): Klassenarbeit mit Bündel anlegen, Übung zuweisen, Ziel mit Übungs-Etappe, Etappe hinzufügen – je neben `DELETE vocabulary/{E}` | `400 invalid_reference` / `409 exercise_in_use` | **500** in allen 4 (Verweis-Seite) |
| [B-1691](backlog/B-1691-test-antwort-auf-frischer-karte-doppelt.md) | `TestAntwortWettlaufTests` (10): zwei erste Testantworten zugleich auf ein kaltes Wort | `200`, Cursor 1 und 2 | **500** |
| [B-1710](backlog/B-1710-unit-und-reihe-loeschen-gegen-position-anlegen.md) (neu) | `UnitLoeschenWettlaufTests`, 2 Fälle (je 20): `DELETE unit` bzw. `DELETE series` neben `POST position` | `409 unit_content_in_use` / `400 invalid_reference` | **500** in beiden (Lösch-Seite) |
| [B-1711](backlog/B-1711-fach-loeschen-gegen-etappe-anlegen.md) (neu) | `FachLoeschenWettlaufTests` (20): `DELETE subject` neben `POST key-results {subjectId}` | `409 subject_in_use` / `400 invalid_reference` | **500** (Etappen-Seite) |

Gefunden beim Lesen der Nachbarn (Freigabe 3, „weitere Wettlauf-Defekte derselben Familie“): B-1710 und B-1711
(reproduziert, im Sprint), [B-1712](backlog/B-1712-nachzug-liest-kandidaten-vor-der-sperre.md) (`ClassTestPrepService.PullInAsync`
liest Kandidaten vor der Sperre; nicht nachgestellt, Aufbau zu groß für den Sprint, auf `idee`). Geprüft und **kein**
Defekt: `PATCH class-tests/{id}` und `PATCH key-results/{id}` setzen keine Übung; `ClassTestPrepService.StartAsync` liest
seine Kandidaten in der Transaktion; `Submit` im Test ist gegen den doppelten Abschluss schon gesichert (B-702).
[B-1660](backlog/B-1660-doppelte-antwort-ueberspringt-karte.md) (`Frage` auf `idee`) bleibt gesperrt; der Test hat
dieselbe Frage (siehe dort).

Refinement: alle vier `Defekt` allein gegrillt (Freigabe 1) und geschätzt (B-1690/B-1691/B-1710 S, B-1711 XS).

## Sprint 1 — Ziel & Umfang

**Sprint-Ziel:** Kein gleichzeitiges Paar aus Löschen und Verweisen im Katalog (Übung, Unit, Reihe, Fach gegen Plan,
Klassenarbeit, Ziel-Etappe) und kein doppelter Tipp im Abschlusstest endet in einem 500 – jedes Paar antwortet wie
nacheinander.
**Umfang:** B-1690, B-1691, B-1710, B-1711 (vier).

**Entwickler-Brief:**

- **Quelle der Wahrheit:** die Fremdschlüssel auf `Exercise` (`PlanPosition` Restrict, `KlassenarbeitExercise` Cascade,
  `KeyResult` Restrict, `PositionItemProgress` Restrict), auf `SeriesUnit`/`Subject` (`KeyResult` Restrict) und der
  eindeutige Index `PositionItemProgress (Position, Übung, Item)`. Die Verwendungsprüfung ist
  `ExerciseUsageQueries.CountBlockingAsync`/`AnyBlockingAsync`; die Sperre ist die SQLite-Transaktion (`BEGIN IMMEDIATE`)
  wie in `ExerciseControllerBase.BuildPathLockAsync` und `PlanPositionsController.Create` (B-1602).
- **Senke Löschen/Verweisen:** die Sperre – jeder Schreiber eines Verweises und jedes Löschen nimmt sie **vor** seiner
  Prüfung und bestätigt **nach** dem Speichern. Schreiber (grep `ExerciseId =`, `SubjectId =` an `KeyResult`):
  `KlassenarbeitenController.Create`/`AssignExercises` (B-1690), `ObjectiveService.CreateAsync`/`AddKeyResultAsync`
  (B-1690, deckt B-1711 mit), `PlanPositionsController.Create` (schon B-1602), `ClassTestPrepService` (Start in der
  Transaktion; `PullInAsync` → B-1712). Löscher: `ExerciseControllerBase.Delete` (schon), `SeriesUnitsController.Delete`,
  `TextbookSeriesController.Delete` (B-1710), `SubjectsController.Delete` (B-1711). Bestehende Verbote, die an derselben
  Stelle zurückhalten: die 409-Codes `exercise_in_use`, `unit_content_in_use`, `subject_in_use` – sie bleiben die Antwort
  des Verlierers auf der Lösch-Seite, `invalid_reference` auf der Verweis-Seite.
- **Senke B-1691:** das eine Speichern von `PositionTestsController.Answer`. Verliert es das Einfügen (2067/1555/787),
  `ChangeTracker.Clear()` und **einmal** neu rechnen (B-1601 Entscheidung). Zweiter Schreiber derselben Zeile:
  `PositionPracticeController` (B-1601, schon repariert), der Test-Start unter Dosis (`Start`, eigener Weg, nicht im
  Wettlauf mit sich selbst: jeder Start legt einen neuen Versuch an), Bulk-`Submit` (B-702). Die Erkennung wird ein
  geteilter Helfer statt einer Kopie. Wallet: `Answer` bewegt keine Münzen.
- **Risiko verschachtelte Transaktion:** `ClassTestPrepService.ReconcileAsync` prüft `CurrentTransaction`; `ApplyExamAsync`
  lief schon heute in der Transaktion von `Klassenarbeit.Create`.
- **Guards:** kein neuer Fehlercode, keine neue Route, kein neuer Routen-Parametertyp, keine Datumsangabe in Meldungen.
  Vorhergesagte Pflichtzeilen: keine.
- **Vorhergesagte Bestandstests, die kippen dürfen (Freigabe 13):** keine.
- **Migration:** keine. **Vertrag:** unverändert.
- **Testweg:** die fünf neuen Wettlauf-Klassen, Regression `UebungLoeschenWettlaufTests`, `AntwortWettlaufTests`,
  `KlassenarbeitenTests`, Ziel-/Fach-/Unit-Tests; Mutanten-Probe nach dem letzten Edit (Debug, Mutantendatei in
  `nachtlauf-2026-12-11-b/` im Scratchpad); volle Suite Release.

## Verlauf

- Worktree stand auf `1c6f01fe` (= `main`). Reproduktionen siehe Tabelle; rote Proben (Auflage 5): B-1690 4× erwartet
  `400`/`409`, gemessen `500`; B-1691 erwartet `200`, gemessen `500`; B-1710 2× erwartet `409`, gemessen `500`; B-1711
  erwartet `400`/`409`, gemessen `500`.
- Bau in der Reihenfolge des Briefs. **Eigener Fund 1** (Freigabe 11, ändert Tests → Zähler 1): `TestAntwortWettlaufTests`
  sicherte zuerst „Cursor 1 und 2“ zu und lief in einem von vier Läufen mit `[1,1]` rot – die zweite Antwort las den Versuch
  vor dem Speichern der ersten und die Fortschrittszeile danach, fügte also nichts ein und beantwortete dieselbe Frage noch
  einmal. Kein 500, sondern die offene Frage aus B-1660; die Zusicherung ist zurückgenommen und als Grenze im Testkommentar
  benannt, die Beobachtung an B-1660 notiert.
- **Zeilenenden:** die ersten Python-Edits schrieben in CRLF-Dateien LF-Zeilen (`dotnet format --verify-no-changes` meldete
  `ObjectiveService.cs:58`); alle berührten Dateien auf CRLF normalisiert, danach Format sauber. Kein Fund im Sinne des
  Zählers (Kosmetik, ohne Zählung).
- **Review (`pugling-reviewer`, ein Lauf über den Diff, nur gelesen):** kein 🔴.
  - 🟡-1 `KlassenarbeitenController` prüft beim Anlegen und im PATCH das **Fach** noch vor der Sperre; ein Fach-Löschen
    dazwischen → Fremdschlüssel → 500. Nachgestellt (`FachLoeschenWettlaufTests`, zwei neue Fälle, je 20 Runden, Stand
    Arbeitsbaum): erwartet `2xx`/`400 invalid_reference`, gemessen **500** in beiden. Behoben: die Transaktion beginnt in
    `Create` und `Update` vor der Fach-Prüfung. **Zähler 2.** Gehört zu B-1711 (dort nachgetragen).
  - 🟢-1 `AssignExercises` las das Bündel vor der Sperre; zwei gleichzeitige Zuweisungen derselben Übung → UNIQUE → 500.
    Nachgestellt (`Doppeltes_Zuweisen_Derselben_Uebung_Endet_Nie_Im_500`, 20 Runden): erwartet `200`, gemessen **500**.
    Behoben (ohne Zählung, Freigabe 10): Bündel unter der Sperre neu laden. Der erste Versuch
    (`Collection(...).LoadAsync`) blieb rot – EF lädt eine schon geladene Navigation nicht erneut (`IsLoaded`); die
    Ursache stand erst im Serilog-Log des Testhosts (`logs/pugling-*.clef`, UNIQUE auf `KlassenarbeitExercises`), richtig ist
    `Collection(...).Query().LoadAsync`.
  - 🟢-2 Summary von `SaveAndReconcileAsync` veraltet → nachgezogen (ohne Zählung).
  - 🟢-3/-4 Stundenplan-Eintrag (falscher Grund `409 timetable_slot_taken`) und Übung anlegen gegen Unit-Löschen →
    [B-1713](backlog/B-1713-weitere-pruefen-dann-schreiben-stellen.md) (`idee`), dazu ein eigener Lesefund (Reihe
    anlegen/ändern prüft ihr Fach ohne Sperre, Punkt 3 dort; ohne Codeänderung, ohne Zählung).
- **Zähler Sprint 1: 2** (Eigenfund 1, 🟡-1).

**Mutanten-Probe** (Debug, nach dem letzten Code-Edit, Stand `1c6f01fe` + Arbeitsbaum, 2026-12-11; Zwei-Zeilen-Ableger von
`.claude/scripts/mutant-probe.py` im Scratchpad `nachtlauf-2026-12-11-b/multi_probe.py`, weil eine Sperre aus Begin- und
Commit-Zeile besteht; Grundlinie vorher und nachher grün; eine Mutante = die genannten Zeilen durch `_ = 0;` ersetzt, außer
M18/M20):

| Mutante | Stelle | erwartet | gemessen |
|---|---|---|---|
| M1 Klassenarbeit anlegen ohne Sperre | `KlassenarbeitenController.cs:138,167` | rot | rot |
| M2 Klassenarbeit PATCH ohne Sperre | `KlassenarbeitenController.cs:200,256` | rot | rot |
| M3 Zuweisen ohne Sperre | `KlassenarbeitenController.cs:299,307` | rot | rot |
| M4 Zuweisen ohne Neuladen | `KlassenarbeitenController.cs:303` | rot | rot |
| M5 Ziel anlegen ohne Sperre | `ObjectiveService.cs:159,196` | rot | rot |
| M6 Etappe hinzufügen ohne Sperre | `ObjectiveService.cs:246,264` | rot | rot |
| M7 Unit löschen ohne Sperre | `SeriesUnitsController.cs:168,178` | rot | rot |
| M8 Reihe löschen ohne Sperre | `TextbookSeriesController.cs:297,307` | rot | rot |
| M9 Fach löschen ohne Sperre | `SubjectsController.cs:162,180` | rot | rot |
| M10 Klassenarbeit anlegen ohne Commit | `KlassenarbeitenController.cs:167` | rot | rot |
| M11 Klassenarbeit PATCH ohne Commit | `KlassenarbeitenController.cs:256` | rot | rot |
| M12 Zuweisen ohne Commit | `KlassenarbeitenController.cs:307` | rot | rot |
| M13 Ziel anlegen ohne Commit | `ObjectiveService.cs:196` | rot | rot |
| M14 Etappe ohne Commit | `ObjectiveService.cs:264` | rot | rot |
| M15 Unit löschen ohne Commit | `SeriesUnitsController.cs:178` | rot | rot |
| M16 Reihe löschen ohne Commit | `TextbookSeriesController.cs:307` | rot | **grün (abweichend)** |
| M16b dieselbe, gegen den neuen Fall `Reihe_Ist_Nach_Dem_Loeschen_Weg` | `TextbookSeriesController.cs:307` | rot | rot |
| M17 Fach löschen ohne Commit | `SubjectsController.cs:180` | rot | rot |
| M18 Testantwort ohne Wiederholung (`return null` → `throw lostSave`) | `PositionTestsController.cs:366` | rot | rot |
| M19 Testantwort ohne `Clear()` | `PositionTestsController.cs:297` | rot | rot |
| M20 `SaveRace` ohne UNIQUE (2067) | `SaveRace.cs:26` | rot | rot |

- **Eigenfund 2** (Freigabe 11, ändert Tests → **Zähler 3**): M16 blieb grün – kein Bestandstest prüft, dass eine gelöschte
  Reihe nach `204` weg ist (`CatalogManagementTests` liest sie danach nicht mehr). Neuer Fall
  `UnitLoeschenWettlaufTests.Reihe_Ist_Nach_Dem_Loeschen_Weg`; M16b dagegen rot.

## Runde 1 — Re-Review / Abnahme

Volle Suite `dotnet test Pugling.sln -c Release` (nach dem letzten Code-Edit): **3521/3521 bestanden**, aber `exit=1`. Die
Ursache ist die Abdeckungs-Ratsche (`[Test Assembly Cleanup Failure]`, `TestResults/endpoint-coverage.txt`: 364/364
Actions, 0 offen – `FullRunTouchedActions` steht auf 362). Das steht schon auf der Basis `1c6f01fe`: Spur c maß denselben
Wert ohne Route im Diff, und dieser Diff fügt keine Action hinzu. Nicht nachgezogen, sonst setzen vier Spuren dieselbe
Konstante. Nach dem Gesamtmerge setzen.
`dotnet format Pugling.sln --verify-no-changes` ist vor dem Commit noch einmal gelaufen. Die EOL-Änderungen in
`docs/api-examples`, `openapi-examples.generated.json` und `docs/openapi/v1.json` aus dem Testlauf wurden verworfen.

Rollengang an der Kopie der echten DB: `kopie-server.sh` auf Port 5202, nach dem letzten Edit gestartet, danach gestoppt.
Skript `rollengang.py`, Adult 1, Kind 4, 15 Runden je Wettlauf, räumt hinter sich auf. **Kein `500`** in 75 Wettläufen,
Server-Log ohne `ERR`/`FTL`, keine ausstehende Migration.

| Wettlauf | Ausgänge (Anlage / Löschen) |
|---|---|
| B-1690 Klassenarbeit mit Bündel / Übung löschen | 9× `400 invalid_reference`/`204`, 6× `201`/`409 exercise_in_use` |
| B-1690 Ziel mit Übungs-Etappe / Übung löschen | 10× `201`/`409`, 5× `400`/`204` |
| B-1710 Position / Unit löschen | 10× `400 invalid_reference`/`204`, 5× `400 vocabulary_list_too_short`/`204` |
| B-1711 Etappe mit Fach / Fach löschen | 12× `400`/`204`, 3× `201`/`409 subject_in_use` |
| B-1711 Klassenarbeit mit Fach / Fach löschen | 10× `201`/`204`, 5× `400`/`204` |

- **Vater (Supervisor):** abgenommen für B-1690, B-1710 und B-1711. Bei B-1710 gewann an der Kopie stets das Löschen. Der
  Zweig „Position angelegt → `409 unit_in_use`“ ist nur durch den Integrationstest belegt (Mutanten M7/M8 rot).
  `vocabulary_list_too_short` ist ein sauberes `400`: die Anlage las die Übung, deren Wörter das Löschen schon mitgenommen
  hatte.
- **Sohn (Student):** B-1691. Der Doppeltipp ist im Client nicht klickbar (`useAction`). Als Gang dient der
  Integrationstest `TestAntwortWettlaufTests` (10 Runden), wie bei B-1601. Mit diesem Ersatzbeleg abgenommen.
- **Creator:** Regressionszeuge. Unit-, Reihen- und Fach-Löschen antworten an der Kopie weiter `204`/`409`;
  `CatalogManagementTests` sind grün, dazu der neue Fall `Reihe_Ist_Nach_Dem_Loeschen_Weg`.

## Retrospektive

**Nachschau:** B-1601 und B-1602 sind die Wettlauf-Vorgänger aus Spur b vom 2026-12-10. Beide waren nicht nachgeschaut.

- B-1601: Tracker-Clear und genau eine Wiederholung (`PositionPracticeController.cs:743`). Der Filter sitzt jetzt geteilt
  in `SaveRace.cs:26`; M20 ist rot.
- B-1602: Sperre vor der Verwendungsprüfung (`ExerciseControllerBase.cs:287`), Anlage unter der Sperre
  (`PlanPositionsController.cs:260/364`).

Beide sind sauber; an beiden steht `nachgeschaut: "2026-12-12"`. Die dort als „bewusst ungedeckt“ genannten Nachbarn sind
B-1690 (gebaut) und B-1712 (abgelegt). Index am Ende des Laufs: Nachgeschaut 660 von 772. Der Index ist nicht committet,
nach dem Merge neu erzeugen.

- **Was die eigenen Tore durchließen:**
  1. Das Fach der Klassenarbeit (🟡-1). Die Reproduktion im Refinement nahm nur Übungen und KeyResults in den Blick, den
     dritten Fremdschlüssel derselben Action übersah sie. Erst der Reviewer fand ihn.
  2. M16. Kein Test las eine gelöschte Reihe zurück.

  Beide sind gezählt (Zähler 3).
- **Kein Fund von außen.**
- **Vorschlag (nicht gelandet, Freigabe 3):**
  - (b2) Ein reflexiver Wächter oder ein Helfer für „prüfen, dann schreiben“. Jede Action, die einen Katalog-Fremdschlüssel
    (`ExerciseId`, `SeriesUnitId`, `SubjectId`) vor dem `SaveChanges` per `AnyAsync`/`FindAsync` prüft, muss das unter
    `BeginTransactionAsync` tun. Mechanisch etwa über einen gemeinsamen `CatalogWriteLock`-Helfer, dessen Fehlen ein Tor
    meldet. Kosten: die Erkennung „prüft einen Fremdschlüssel“ ist unscharf, eine Ausnahmeliste wäre nötig. B-1713 nennt
    drei weitere Stellen, die ein solches Tor fände.
  - (b3) Die mehrzeilige Mutantenprobe (`multi_probe.py`: Sperre *und* Commit als ein Mutant) nach
    `.claude/scripts/mutant-probe.py` übernehmen. Die einzeilige Probe kann „Sperre weg“ nicht ausdrücken, ohne den Rumpf zu
    zerbrechen.
- **Bewusst ungedeckt:** B-1712 (Nachzug liest Kandidaten vor der Sperre), B-1713 (drei weitere Prüfen-dann-Schreiben-Stellen)
  und B-1660 (Frage an den Vater).

## Abschlussbericht

- **Abgenommen:**
  - [B-1690](backlog/B-1690-buendel-und-keyresult-gegen-uebung-loeschen.md)
  - [B-1691](backlog/B-1691-test-antwort-auf-frischer-karte-doppelt.md)
  - [B-1710](backlog/B-1710-unit-und-reihe-loeschen-gegen-position-anlegen.md)
  - [B-1711](backlog/B-1711-fach-loeschen-gegen-etappe-anlegen.md)
- **Nachgeschaut:** B-1601, B-1602.
- **Neu, offen (`idee`):**
  - [B-1712](backlog/B-1712-nachzug-liest-kandidaten-vor-der-sperre.md)
  - [B-1713](backlog/B-1713-weitere-pruefen-dann-schreiben-stellen.md)
- **Unverändert offen:** [B-1660](backlog/B-1660-doppelte-antwort-ueberspringt-karte.md). Es ist eine `Frage`, gesperrt;
  nur die Messung (Cursor `[1,1]` statt `[1,2]`) ist dort notiert.
- **Branch:** `claude/nachtlauf-2026-12-11-b-aa4e3e`, ungepusht, nicht nach `main` gemergt.
- **Tests:** 3521/3521 bestanden. `exit=1` kommt allein von der Ratsche 364 vs 362 (siehe Runde 1). Nach dem Gesamtmerge
  `FullRunTouchedActions` auf den gemessenen Wert setzen.
- **Migrationen:** keine. **Vertrag:** unverändert (kein DTO, keine Route).
- **Zähler:** Sprint 1 bei 3 (Eigenfund Cursor-Zusicherung, Review 🟡-1 Fach, Eigenfund M16). Das liegt unter der Grenze
  von 5.
- **Offene Fragen an den Vater:**
  1. B-1660: Soll eine zweite Antwort auf eine schon beantwortete Karte den Cursor stehen lassen? Das gilt im Üben und
     jetzt auch im Abschlusstest.
  2. Retro-Vorschläge (b2) Wächter „prüfen, dann schreiben unter Sperre“ und (b3) mehrzeilige Mutantenprobe: landen oder
     verwerfen?
