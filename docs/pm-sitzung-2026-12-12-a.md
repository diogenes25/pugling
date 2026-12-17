---
tags: [typ/protokoll, bereich/pm]
---

# PM-Sitzung: Nachtlauf Spur a – Prüfen und Schreiben unter einer Sperre

**Datum:** 2026-12-12  ·  **Moderation:** PM (autonomer Backlog-Lauf, Spur a von vier parallelen)
**Teilnehmer:** Creator · Vater (Supervisor) · Sohn (~11, Student) · Entwickler
**Ziel:** Die beiden Wettlauf-Hinweise aus Spur b vom 2026-12-11 (B-1712, B-1713) am Code nachstellen und bauen.
**Branch:** `claude/nachtlauf-2026-12-12-a-f6cc21` (Worktree), Basis `main` `b38015cb`.

Rahmen: Freigaben 1–13 aus [docs/nachtlauf.md](nachtlauf.md) und [Backlog-README](backlog/README.md) „Der
Backlog-Lauf“ – nur `Defekt`/`Aufräumen` allein grillen, nichts pushen, nicht nach `main`. Neue Story-Ids dieser Spur:
B-1730 bis B-1739. Kopie-Server nur auf Port 5201. Revier: Katalog-Löschen und Klassenarbeit im Backend samt Tests;
kein Frontend, keine Gamification- oder Probeklausur-Dateien (Spuren b–d). Vorbild: [Spur b vom 2026-12-11](pm-sitzung-2026-12-11-b.md)
und die Merge-Fixes in `b38015cb`.

## Refinement — am Code nachgestellt

Beide Stories standen auf `idee` („am Code gelesen, nicht nachgestellt“). Vor dem Grillen nachgestellt, Stand `b38015cb`,
Debug.

**Messwerkzeug.** Die Vorbilder (`BuendelLoeschenWettlaufTests`, `FachLoeschenWettlaufTests`) rennen 20 Runden und
treffen das Fenster „wahrscheinlich, nicht sicher“. Für B-1712 traf ein solcher Rennlauf 2 von 3 Läufen (Login `500`);
die Mutantenprobe M1 lief damit einmal **grün (abweichend)**, also kein Beleg. Darum neu:
`DeleteInWriteWindow` (Test-Helfer, `DbCommandInterceptor` + `IDbTransactionInterceptor`). Er startet das echte
`DELETE` über einen zweiten Client genau zwischen Prüfung und Schreiben: nach einem benannten Prüf-Befehl beim ersten
Transaktionsbeginn, beim ersten Befehl in einer Transaktion oder beim ersten schreibenden Befehl. Lesende Befehle
außerhalb einer Transaktion überspringt er absichtlich. Zwei Fehlversuche auf dem Weg dorthin, beide als
„rot am falschen Ort“ erkannt und verworfen:
(1) Auslösen *vor* dem Kandidaten-Lesen: der alte Code sah die Übung schon gelöscht (204, Login 200). Das ist eine
richtige Antwort, kein Beleg. (2) Auslösen am nächsten beliebigen Befehl: `CandidateOfAsync` las danach keine Karten
mehr und warf den Kandidaten selbst hinaus. Das echte Fenster liegt zwischen dem letzten Lesen und `BeginTransaction`.

| Story | Fall | erwartet | gemessen an `b38015cb` |
| --- | --- | --- | --- |
| [B-1712](backlog/B-1712-nachzug-liest-kandidaten-vor-der-sperre.md) | `NachzugLoeschenWettlaufTests`: Login zieht freigegebene Tag-Übung nach, daneben `DELETE vocabulary/{E}` | Login `200`, Löschen `409 exercise_in_use` | Login **500** |
| [B-1713](backlog/B-1713-weitere-pruefen-dann-schreiben-stellen.md) P1 | Stundenplan-Eintrag neben Fach-Löschen | – | **schon behoben** in `b38015cb` (Sperre + `catch` nur UNIQUE), Test `FachLoeschenWettlaufTests.Stundenplan_Eintrag_…` |
| B-1713 P2a | `KatalogLoeschenFensterTests.Uebung_Anlegen_Neben_Unit_Loeschen…` | `201` + `204` | Anlegen **500** |
| B-1713 P2b | `…Wiederholung_Aus_Woertern_Neben_Unit_Loeschen…` | `201` + `409 unit_content_in_use` | Wiederholung **500** |
| B-1713 P3a | `…Reihe_Anlegen_Neben_Fach_Loeschen…` | `201` + `204` | Anlegen **500** |
| B-1713 P3b | `…Reihe_Fach_Aendern_Neben_Fach_Loeschen…` | `200` + `409 subject_in_use` | Ändern **500** |
| [B-1730](backlog/B-1730-unit-anlegen-gegen-reihe-loeschen.md) (neu) | `…Unit_Anlegen_Neben_Reihe_Loeschen…` | `201` + `204` | Anlegen **500** |

Gefunden beim Lesen der Nachbarn: B-1730 (Unit anlegen liest die Reihe vor der Sperre, dieselbe Form, reproduziert, in
den Sprint genommen) und [B-1731](backlog/B-1731-aendern-einer-gerade-geloeschten-zeile.md) (ein PATCH, der seine Zeile vor
dem Speichern liest, während sie gelöscht wird, endet vermutlich in `DbUpdateConcurrencyException` → 500; andere Form –
Ändern statt Verweisen –, nicht nachgestellt, auf `idee`).

Refinement: B-1712, B-1713, B-1730 als `Defekt` allein gegrillt (Freigabe 1) und geschätzt (je S).

## Sprint 1 — Ziel & Umfang

**Sprint-Ziel:** Kein Schreiber, der einen Katalog-Eintrag prüft und dann darauf verweist (Nachzug der Klassenarbeit,
Übung, Wiederholung, Reihe, Unit), endet neben dem Löschen genau dieses Eintrags in einem 500 – jedes Paar antwortet wie
nacheinander.
**Umfang:** B-1712, B-1713, B-1730 (drei).

**Entwickler-Brief** (nachgetragen: der B-1712-Fix entstand vor diesem Brief, direkt nach der Reproduktion; das ist
eine Abweichung von pm-loop Step 4):

- **Quelle der Wahrheit:** die Fremdschlüssel `PlanPosition → Exercise` (Restrict), `Exercise → SeriesUnit` (Cascade),
  `SeriesUnit → TextbookSeries` (Cascade), `TextbookSeries → Subject` (SetNull). Die Sperre ist die SQLite-Transaktion
  (`BEGIN IMMEDIATE`), die jedes Löschen schon vor seiner Verwendungsprüfung nimmt (B-1602, B-1710, B-1711).
- **Senke:** die Sperre auf der **Schreib**-Seite, vor der Prüfung genommen, nach dem letzten Schreiben bestätigt.
  Schreiber und ihre Prüfung: `ClassTestPrepService.PullInAsync` (Kandidaten), `ExerciseControllerBase.Create` (Unit),
  `WeakWordReviewService.CreateAsync` (Unit der Wörter), `TextbookSeriesController.Create`/`Update` (Fach, Verlag),
  `SeriesUnitsController.Create` (Reihe).
- **Drei Nachbarn je Senke:** weitere Schreiber derselben Verweise – `PlanPositionsController.Create` (schon B-1602),
  `KlassenarbeitenController` (B-1690), `ObjectiveService` (B-1690/B-1711), `TimetableController.Create` (`b38015cb`),
  `StartAsync` (schon in der Transaktion). Verbote an derselben Stelle: `exercise_in_use`, `unit_content_in_use`,
  `subject_in_use` bleiben die Antwort des Löschens; `404`/`400 invalid_reference` die des Schreibers. Verschachtelung:
  `ExerciseControllerBase.Create` nahm die Sperre bisher nur mit Bauziel (`BuildPathLockAsync`) – die wird für Create
  ersetzt, nicht verschachtelt; `PullInAsync` prüft `CurrentTransaction` (Aufrufer aus `KlassenarbeitenController`
  halten eine).
- **Kosten:** jedes Anlegen einer Übung, Reihe, Unit und jede Wiederholung nimmt die Schreibsperre für die Dauer seiner
  Prüfungen; ein Login mit offenem Nachzug-Rest ebenso. SQLite hat ohnehin nur einen Schreiber.
- **Guards:** kein neuer Fehlercode, keine neue Route, kein neuer Routen-Parametertyp, keine Datumsangabe in Meldungen.
  Vorhergesagte Pflichtzeilen: keine. Vorhergesagte Bestandstests, die kippen dürfen (Freigabe 13): keine.
- **Migration:** keine. **Vertrag:** unverändert.
- **Testweg:** `NachzugLoeschenWettlaufTests`, `KatalogLoeschenFensterTests`, Regression `VorbereitungsPflichtTests`,
  `WeakWordReviewTests`, Katalog- und Bauweg-Tests; Rückspiel-Probe je Fix-Datei (HEAD-Stand einsetzen, Debug, Skript im
  Scratchpad `lauf-a/`); volle Suite Release.

## Verlauf

- B-1712: Fix in `ClassTestPrepService.PullInAsync` – Transaktion vor `ClassTestBundle.ExerciseIdsAsync` und
  `NewCandidatesAsync` statt danach.
- B-1713 P2: `ExerciseControllerBase.Create` nimmt die Sperre immer und als erstes, Commit nach Rechte-Vergabe und
  Wörtern (`AfterSaveAsync`); `BuildPathLockAsync` bleibt für Update/Delete. `WeakWordReviewService` beginnt die
  Transaktion vor dem Lesen der Unit; die Doppel-Prüfung läuft dadurch mit unter der Sperre (Kommentar angepasst).
- B-1713 P3: `TextbookSeriesController.Create`/`Update` – Sperre vor `ValidateReferencesAsync`, Commit nach dem Speichern.
- B-1730: `SeriesUnitsController.Create` – Sperre vor dem Lesen der Reihe.

## Iteration 1 — Belege

**Rückspiel-Probe** (statt einzeiliger Mutanten: jede Sperre umfasst Beginn *und* Commit; Skript
`lauf-a/revert_probe.py` im Scratchpad, Debug, je Fix-Datei der `HEAD`-Stand eingesetzt, danach byteweise zurück):

| Fix-Datei auf `HEAD` | gefallen (von 6) | erwartet |
| --- | --- | --- |
| `ClassTestPrepService.cs` | `Nachzug_Beim_Login_…` | B-1712 AK 1 |
| `ExerciseControllerBase.cs` | `Uebung_Anlegen_Neben_Unit_Loeschen_…` | B-1713 AK 1 |
| `WeakWordReviewService.cs` | `Wiederholung_Aus_Woertern_…` | B-1713 AK 2 |
| `TextbookSeriesController.cs` | `Reihe_Anlegen_…`, `Reihe_Fach_Aendern_…` | B-1713 AK 3, 4 |
| `SeriesUnitsController.cs` | `Unit_Anlegen_Neben_Reihe_Loeschen_…` | B-1730 AK 1 |

Grundlinie nach dem Zurückspielen: 6/6 grün. Trennung AK 3/4: Sperre nur in `Update` durch `null` ersetzt → nur
`Reihe_Fach_Aendern_…` rot (1 von 5). Zusätzlich `mutant-probe.py` M1 (`ClassTestPrepService.cs:349`, Sperre nie
genommen) → rot.

**Review** (`pugling-reviewer`, nach dem letzten Code-Edit): kein 🔴. 🟡 weitere Schreiber derselben Form außerhalb des
Diffs → [B-1732](backlog/B-1732-weitere-katalog-verweise-ausserhalb-der-sperre.md) (`idee`, zählt nicht: außerhalb
des Diffs, Freigabe 3). 🟢 behoben ohne Zählung: Doku-Umbruch `ExerciseControllerBase.cs:282`, im Nachzug-Test erst
`CreateClient`, dann `Armed`. 🟢 nicht behoben: reine Guard-Klauseln laufen jetzt unter der Sperre (kosmetisch); jeder
grüne Fenster-Fall wartet die vollen 3 s (6 Fälle ≈ 18 s Suite; bewusst so, damit der rote Fall auch unter Last fertig
wird); ein Login mit offenem Nachzug-Rest nimmt kurz die Sperre (B-1712 Entscheidung 1). **Zähler Sprint 1: 0.**

**Suite:** `dotnet test Pugling.sln -c Release` 3540/3541 bei 37 min Laufzeit (vier Spuren parallel); der eine Fall
`ImpersonationTests.Lesegang_Durch_Die_Sohn_Oberflaeche_Hinterlaesst_Nichts` brach mit HTTP-Timeout ab und lief allein
grün (`ImpersonationTests` + Fenster-Tests, Release: 23/23). `dotnet format --verify-no-changes` über die geänderten
Dateien: nach einem Lauf `dotnet format` sauber. Kein Frontend berührt, Vitest nicht gelaufen. Die Suite schrieb
`docs/api-examples`, `openapi-examples.generated.json` und `docs/openapi/v1.json` nur mit anderen Zeilenenden neu →
zurückgesetzt.

## Runde 1 — Re-Review / Abnahme

Rollengang an einer Kopie der echten DB (`kopie-server.sh`, Port 5201, nach dem letzten Code-Edit gestartet; Skript
`lauf-a/rollengang.py`, 21 Schritte, alle wie erwartet):

- **Creator** (Papa, Konto 1) — *abgenommen*: Fach → Reihe mit Fach → Unit → Vokabel-Übung legen sich an wie vorher
  (`201`, Übung mit Eigentümer-Recht und zwei Items); Übung in unbekannter Unit `404`; Reihe umhängen `200`, auf
  unbekanntes Fach `400 invalid_reference`; Fach mit Übungen löschen `409 subject_in_use`, freies Fach `204`; Reihe
  löschen `204`, danach Unit anlegen `404`. Den Wettlauf selbst trifft man von Hand nicht; ihn tragen die Fenster-Tests.
- **Vater** — *abgenommen*: Wiederholung aus Wort 25 in Plan 13 (Theodor) `201`, dieselbe noch einmal
  `409 review_already_in_plan`.
- **Sohn** — *abgenommen* als Regressionszeuge: alle vier Kinder melden sich an (`200`, Abgleich der Klassenarbeiten
  läuft dabei). Die Kopie hat **keine** Klassenarbeit mit offenem Nachzug-Rest; den Nachzug-Pfad trägt der
  Integrationstest, nicht der Rollengang.

B-1712, B-1713 und B-1730 → `abgenommen`.

## Retrospektive

**Nachschau:** B-1690, B-1710, B-1711 (Spur b, 11.12., dieselbe Familie) und B-1650, B-1651 (Spur a, 11.12., Revier
Klassenarbeit) gelesen, `nachgeschaut: "2026-12-12"` gesetzt. Entgangen: B-1710 und B-1711 sicherten die **Lösch**-Seite,
ihr Brief zählte aber nur die Schreiber von Verweisen auf `Exercise`. Die Schreiber, die auf Reihe, Unit oder Fach
verweisen, blieben außerhalb der Sperre → [B-1730](backlog/B-1730-unit-anlegen-gegen-reihe-loeschen.md) (`entgangen_bei:
[B-1710]`, heute gebaut) und [B-1732](backlog/B-1732-weitere-katalog-verweise-ausserhalb-der-sperre.md)
(`entgangen_bei: [B-1710, B-1711]`). B-1650 und B-1651: kein Befund (Prüfpunkte in der Story). Index: 678 von 777.

**Was die eigenen Tore durchließen:** Nichts im Increment. Der Review fand aber außerhalb des Diffs fünf weitere
Schreiber derselben Form. Das Muster ist dasselbe wie in der Nachschau: Der Brief findet Schreiber per `grep` nach dem
Namen des Feldes, der vollständige Satz steht aber im **Modell**, in jedem Fremdschlüssel auf `Subject`,
`TextbookSeries`, `SeriesUnit` oder `Exercise`.

**Vorschlag (EA), nur vorgeschlagen, nicht gelandet (Freigabe 3):** ein Tor in `SchemaGuardTests` über
`IDesignTimeModel`: Jeder Fremdschlüssel auf eine Entität, deren Löschen unter der Schreibsperre prüft (`Subject`,
`TextbookSeries`, `SeriesUnit`, `Exercise`), braucht eine Zeile in einer gepinnten Liste – Name des Fensterfalls in
`KatalogLoeschenFensterTests` oder eine begründete Ausnahme („Cascade, kein Schreiber prüft“). Ein neuer Verweis macht
das Tor rot und zwingt zur Entscheidung, statt dass der nächste Review ihn findet. Kosten: eine Liste mit heute rund
25 Zeilen; B-1732 müsste sie zuerst füllen. **Vorschlag (EB):** `DeleteInWriteWindow` als Standardwerkzeug für
Prüfen-dann-Schreiben-Stories in pm-loop Step 5 benennen. Die 20-Runden-Rennen der Vorbilder blieben einmal grün
gegen eine Mutante; das Fenster ist deterministisch.

Ungedeckt bleibt: das Ändern einer gerade gelöschten Zeile ([B-1731](backlog/B-1731-aendern-einer-gerade-geloeschten-zeile.md),
andere Form, nicht nachgestellt).

## Sprint 2 — Ziel & Umfang

**Ziel:** Jeder Schreiber, der einen Verweis auf Fach, Reihe oder Unit prüft und dann speichert, tut beides unter der
Schreibsperre, die das Löschen dieser Zeile nimmt. Ein Löschen dazwischen endet nie mehr im 500 des Schreibers.

**Umfang:** [B-1732](backlog/B-1732-weitere-katalog-verweise-ausserhalb-der-sperre.md) (Defekt, P3, autonom gegrillt
nach Freigabe 3). Acht Schreibwege in vier Controllern und zwei weiteren: `StudyPlansController.Create`/`Update`,
`TextbooksController.Create`/`Update`, `CreatorProfilesController.Create`/`Update`,
`ExerciseCategoriesController.Create`, `GrammarTopicsController.Create`.

**Nachgestellt vor dem Bau** (Release, `KatalogLoeschenFensterTests`, acht neue Fälle mit `DeleteInWriteWindow`):
alle acht rot an der richtigen Stelle. Der Schreiber antwortet 500 `internal_error`, das Löschen ist schon durch.
Die fünf Fälle aus Sprint 1 bleiben grün.

**Brief (vor dem ersten Edit geschrieben):** In jedem der acht Wege wird die Transaktion
(`BeginTransactionAsync` = `BEGIN IMMEDIATE`) unmittelbar **vor** der ersten Verweisprüfung geöffnet und nach dem
letzten Schreiben committet. Bei den Plänen gehört `DeactivateSameSubjectPlansAsync` mit hinein: Speichern und
Abschalten des Nachbarplans werden atomar, das ändert kein Verhalten. Die Prüfungen ohne Verweis (Titel, Eigentum,
Kind) bleiben davor, damit eine Ablehnung ohne Sperre ausgeht, außer wo die Prüfung schon zwischen Verweisprüfungen
steht. Erwartung nach dem Fix: Schreiber 201/200, Löschen 204, der Verweis ist `null` (SetNull) bzw. die Zeile weg
(Cascade). Gegenprobe je Datei: den Fix zurückdrehen, nur ihre Fälle werden rot. Kein Vertragsbruch, keine Migration.

**Schätzung:** S (gleiches Muster wie B-1713, acht Stellen).

## Iteration 2 — Belege

- **Fix:** acht Wege öffnen die Transaktion vor der ersten Verweisprüfung und committen nach dem letzten Schreiben
  (`StudyPlansController` Create/Update inkl. `DeactivateSameSubjectPlansAsync`, `TextbooksController` Create/Update,
  `CreatorProfilesController` Create/Update, `ExerciseCategoriesController.Create`, `GrammarTopicsController.Create`).
- **Fenster-Tests:** 13/13 grün (Release), dazu die Klassen der betroffenen Controller.
- **Rückspiel je Datei auf `HEAD`** (Debug, `scratchpad/lauf-a/revert_probe2.py`): jede Datei macht genau ihre
  Fälle rot (2/2/2/1/1), Grundlinie danach 13/13 grün.
- **Volle Suite** `dotnet test Pugling.sln -c Release`: 3548/3549 in 45 min (vier Spuren parallel). Der eine Fall ist
  wieder `ImpersonationTests.Lesegang_Durch_Die_Sohn_Oberflaeche_Hinterlaesst_Nichts` (HTTP-Timeout 100 s), allein
  mit den Fenster-Tests 30/30 grün. Die Suite schrieb `docs/api-examples/*`, `docs/openapi/v1.json` und
  `openapi-examples.generated.json` nur mit anderen Zeilenenden neu – zurückgesetzt.
- `dotnet format whitespace --verify-no-changes` auf Controller und Testdatei: sauber. Kein Frontend, Vitest nicht gelaufen.

## Runde 2 — Re-Review / Abnahme

**Review** (`pugling-reviewer`): kein 🔴, kein 🟡 im Diff. 🟢 behoben ohne Zählung: Der B-1732-Kommentar in
`ExerciseCategoriesController.Create` steht jetzt als eigener Absatz. 🟢 als Entscheidung 3 in der Story
festgehalten: Die PATCH-Wege laden ihre Zeile vor der Sperre und können darum mit veralteter Id antworten. Das gibt
nie ein 500 und bestand schon vorher. 🟢 belassen: Je Weg ist nur ein Verweis getestet, die Sperre steht vor beiden
Prüfungen. Außerhalb des Diffs gelesen (nicht gezählt): `HomeworkController`, `ExerciseGrantsController.Add`,
`ExerciseRatingsController`, `TagsController`, `RemarksController` → [B-1733](backlog/B-1733-verweise-auf-uebung-und-fach-ausserhalb-der-sperre.md)
(`idee`, unverifiziert). **Zähler Sprint 2: 0.**

**Rollengang** an der Kopie (:5201, frische Kopie, `scratchpad/lauf-a/rollengang2.py`): alle 22 Schritte OK.

- Normalfall: Plan anlegen (Kind 4, inaktiv) 201, Unit setzen 200, Lehrbuch mit Reihe und Unit 201, Fach setzen 200,
  Profil 201, Reihe setzen 200, Kategorie 201, Grammatik-Thema 201, erneut 200 (idempotent).
- Unbekannte Verweise: 400 `invalid_reference` bzw. 404. Doppelte Namen: 409 `duplicate_profile_name` /
  `duplicate_category_name`.
- Fach löschen, während Plan, Buch und Profil darauf zeigen: 204. Der Plan verliert sein Fach und behält seine Unit.
- Aufgeräumt: Plan und Buch gelöscht. Server gestoppt, Port 5201 frei.

B-1732 → `abgenommen`.

## Retrospektive Sprint 2

**Nachschau:** keine neue. Die abgenommenen Stories dieses Laufs (B-1712, B-1713, B-1730) sind von heute. Der Fund
aus dem Review ist dieselbe Lücke wie in Sprint 1: B-1733 trägt `entgangen_bei: [B-1710, B-1711, B-1732]`. Der Brief
von B-1732 zählte die Schreiber von Fach, Reihe und Unit, nicht die von `Exercise`. Damit bestätigt sich, was
Vorschlag (EA) begründet: Die Liste per `grep` ist nach jedem Sprint wieder unvollständig.

**Was die eigenen Tore durchließen:** nichts im Increment. Die Fenster-Probe hat sich als Werkzeug bewährt. Jeder
neue Fall war beim ersten Lauf rot an der richtigen Stelle, und die Gegenprobe zeigte für jede Datei genau ihre Fälle
(Vorschlag (EB)).

**Vorschläge:** keine neuen. (EA) und (EB) aus Sprint 1 bleiben offen für den Vater bzw. die nächste PM-Sitzung.
Das Tor aus (EA) zu bauen hieße Halt nach Freigabe 3, darum hier nicht.

## Abschlussbericht

**Abgenommen:** B-1712, B-1713, B-1730 (Sprint 1), B-1732 (Sprint 2). **Geparkt:** keine.
**Neu angelegt:** B-1730 (gebaut), B-1731 (`idee`), B-1732 (gebaut), B-1733 (`idee`); alle aus dem Block 1730–1739.

- **Branch:** `claude/nachtlauf-2026-12-12-a-f6cc21`, nicht gepusht, nicht nach `main` gemergt.
- **Commits:** `e0795a37` (B-1712), `8ae4807a` (B-1713/B-1730), `dedb08d0` (Doku Sprint 1), `99c8a15a`
  (B-1732 und Doku Sprint 2), dieser Nachtrag.
- **Tests:**
  - dotnet, volle Suite Release: Sprint 1 3540/3541, Sprint 2 3548/3549. Der fehlende Fall ist beide Male
    `ImpersonationTests.Lesegang_…` (HTTP-Timeout unter Last) und läuft allein grün.
  - Vitest: nicht gelaufen, kein Frontend berührt.
- **Migrationen:** keine.
- **Berührte Dateien:**
  - Produktion: `ClassTestPrepService.cs`, `ExerciseControllerBase.cs`, `WeakWordReviewService.cs`,
    `TextbookSeriesController.cs`, `SeriesUnitsController.cs`, `StudyPlansController.cs`, `TextbooksController.cs`,
    `CreatorProfilesController.cs`, `ExerciseCategoriesController.cs`, `GrammarTopicsController.cs`.
  - Tests (neu): `DeleteInWriteWindow.cs`, `NachzugLoeschenWettlaufTests.cs`, `KatalogLoeschenFensterTests.cs`.
  - Doku: B-1650, B-1651, B-1690, B-1710, B-1711 (Nachschau), B-1712, B-1713, B-1730–B-1733, `INDEX.md`, dieses
    Protokoll.
- **Fremde Reviere:** nicht berührt (kein Frontend, keine Gamification- oder Probeklausur-Dateien).

**Offene Fragen an den Vater:**

1. Vorschlag (EA): Soll ein Schema-Tor jeden Fremdschlüssel auf `Subject`, `TextbookSeries`, `SeriesUnit` und
   `Exercise` an einen Fensterfall oder eine begründete Ausnahme binden? Das ist ein neues Tor, also deine
   Entscheidung. Es würde B-1733 vollständig machen.
2. Vorschlag (EB): Soll `DeleteInWriteWindow` in pm-loop Step 5 als Standardwerkzeug für
   Prüfen-dann-Schreiben-Stories stehen?
3. B-1731 (Ändern einer gerade gelöschten Zeile → 500) und B-1733 (Übungs- und Fach-Verweise in Hausaufgaben,
   Rechten, Bewertungen, Tags): Sollen sie in den nächsten Lauf? Beide sind P3 und bisher nicht nachgestellt.
