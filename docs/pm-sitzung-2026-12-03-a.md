---
tags: [typ/protokoll, bereich/pm, bereich/klassenarbeit]
---

# PM-Sitzung: Nachtlauf Spur a – Klausurnote wirkt auf die Notenstufe

**Datum:** 2026-12-01 (Lauf „2026-12-03-a“, parallel zu den Spuren b–d)  ·  **Moderation:** PM
**Teilnehmer:** Creator · Vater (Supervisor) · Sohn (~11, Student) · Entwickler
**Ziel:** B-745 bauen und abnehmen; danach Schluss (Auftrag: nur diese Spur).

Freigaben 1–12 aus [nachtlauf.md](nachtlauf.md) gelten, vom Nutzer erteilt. Neue Story-Ids nur aus B-1400 bis B-1409.

## Vorlauf

- **Basis:** Der Lauf-Branch `claude/nachtlauf-2026-12-03-a-dc7180` war von `7f15f72a` abgezweigt; `main` stand bei
  `46ae88ad`, 37 Commits weiter. Erst dort trägt B-745 die mit dem Vater gegrillten Entscheidungen 6–8 (2026-12-01) und
  `nachtlauf.md` Freigabe 12. Der Branch ist darum per `git merge --ff-only main` auf `46ae88ad` gezogen (keine eigenen
  Commits davor, die Hausaufgaben-Kette `claude/nachtlauf-2026-12-02-fb51e8` ist **nicht** enthalten). Hinweis an die
  Orchestrierung in der geteilten Notiz `spur-a-basis.md`.
- **Nachprüfung vor dem Bau (Freigabe 9/8):** B-745 steht auf `geschaetzt`, `art: Wunsch`, `wartet_auf` leer; die
  Entscheidungen 1–8 stammen aus dem Dialog (Verlauf 2026-12-01, Commit `1b992f5b`, nicht aus einer Nacht). Baubar.

## Sprint 1 — Ziel & Umfang

**Sprint-Ziel:** *Der Vater trägt eine Klausurnote ein, und die Notenstufe des Fachs folgt ihr – voll nach oben, höchstens
eine Stufe nach unten – und bleibt nach einer schlechten Arbeit stehen, bis der Lernstand sie eine Woche lang überholt.*

**Umfang:** B-745.

**Entwickler-Brief:**

- **Quelle der Wahrheit:** `SubjectLevelService` (die einzige Stelle, die `ChildSubjectLevel.Level` schreibt; per
  `grep` bestätigt: kein weiterer Schreiber). Die Klausurwirkung ist eine reine Funktion
  `LevelAfterExam(predicted, grade)` dort; der tägliche Lauf (`Apply`) respektiert den Anker.
- **Senke:** `SubjectLevelService.ApplyExamAsync(test)` – aufgerufen aus `KlassenarbeitenController.Create` und
  `Update`, nur wenn sich die Note tatsächlich geändert hat (Idempotenz, AK 2), im selben Request und in derselben
  Transaktion wie das Speichern.
- **Regeln:** wirkt nur, wenn die Arbeit ein Fach, einen Schnappschuss (`PredictedLevel`) und eine Note hat und die
  **jüngste geschriebene** Arbeit des Fachs ist (`Status == Written`, Reihenfolge `ScheduledDate`, dann `Id`); Note
  abgeschnitten (Entscheidung 7); `BestLevel` sinkt nie; `ClearGrade` dreht nichts zurück (Entscheidung 8); keine
  Buchung.
- **Anker (Entscheidung 6):** Ist die Klausurstufe schlechter als der Schnappschuss, setzt sie einen Anker. Solange er
  steht, hebt `Apply` die Stufe nicht sofort, sondern erst, wenn ein besseres Maß seit sieben Tagen ohne Unterbrechung
  gemessen wird (gleicher Takt wie das Senken: `day - seit >= 7`); dann fällt der Anker und die Stufe springt aufs Maß.
  Ein nicht besseres Maß setzt die Serie zurück. Das Senken läuft unverändert.
- **Migration:** `Anker` – zwei Spalten an `ChildSubjectLevel`: `ExamAnchored` (bool, Bestand `false`) und
  `BetterSince` (DateOnly?, Bestand `null`). Bestehende Zeilen bleiben unverändert; Probe an einer Kopie der echten DB.
- **Vorhergesagte Pflichtzeilen der Tore (Freigabe 12):** keine. Keine neue Route (Ratsche `FullRunTouchedActions`
  bleibt 349), kein neuer Fremdschlüssel (G-Liste unverändert), kein DB-Default im Modell (der `false` der Migration
  ist nur Füllwert für den Bestand). Was doch rot wird, zählt nach Freigabe 11.
- **Vertrag:** unverändert (`vertragsbruch: nein`); kein Frontend-Anteil (`wo: backend`), die Anzeige ist B-746/B-743.
- **Testweg:** neue Klasse `KlassenarbeitStufeTests` (AK 1–7 und die aus Entscheidungen 6–8 abgeleiteten Fälle),
  Migrations-Test `AnkerMigrationTests`, `ObjectiveTests` unverändert grün (AK 8). Mutanten in `Debug`.

## Iteration 1 — umgesetzt

**Backend (API-First, kein Vertragsbruch, kein Frontend-Anteil):**

- `SubjectLevelService` (Senke): reine Funktion `LevelAfterExam(predicted, grade)` (Note abgeschnitten, voll nach oben,
  höchstens eine Stufe unter den Schnappschuss); `ApplyExamAsync` (wirkt nur mit Fach, Schnappschuss, Note, Status
  `Written` und als jüngste geschriebene Arbeit des Fachs nach `ScheduledDate`, dann `Id`; setzt bzw. löst den Anker;
  `BestLevel` sinkt nie; markiert den Tag als bewertet; nimmt am Klausurtag zuerst den Schnappschuss); `Apply` mit Anker
  (Hebung erst nach sieben Tagen besserem Maß, Senken unverändert).
- `KlassenarbeitenController`: `Update` wendet die Note an, wenn sie sich geändert hat oder die Arbeit gerade geschrieben
  wurde; `Create` wendet eine mitgegebene Note an; beides in der Transaktion des Speicherns. `ClearGrade` löst nichts aus.
- Migration **`20261201221258_Anker`**: `ChildSubjectLevels.ExamAnchored` (bool, Bestand `false`) und `BetterSince`
  (DateOnly?, Bestand `NULL`). Snapshot-Diff zeigt genau die zwei Eigenschaften.
- Tests: `KlassenarbeitStufeTests` (18), `AnkerMigrationTests` (1); `NotenstufeMigrationTests` auf rohes SQL umgestellt.

**Migrationsprobe an einer Kopie der echten DB** (`kopie-server.sh`, Port 5211, Release): `Anker` als letztes Glied nach
`HausaufgabenImport` eingespielt; alle sechs Bestandszeilen von `ChildSubjectLevels` unverändert (`ExamAnchored` 0,
`BetterSince` NULL). **Trockenlauf an den echten Klassenarbeiten** (pm-loop Step 4): sechs Arbeiten, keine trägt einen
Schnappschuss (`PredictedLevel` überall NULL), die einzige benotete (#2, Theodor, 03.11.) hat keine Stufe im Fach – die
Regel verändert am Bestand nichts.

### Review und Zähler

| Fund | Einstufung | Behandlung | Zählt |
|---|---|---|---|
| Note vor dem Schnappschuss (am Klausurtag, vor jedem Zugriff) wirkt nie | 🟡 Reviewer | behoben: `ApplyExamAsync` nimmt zuerst den Schnappschuss, `Create` wendet an; Tests :366/:383 | **1** |
| Gute Note hält nur bis zum nächsten Lauf | 🟡 Reviewer | **nicht** behoben – Verhaltensentscheidung (Entscheidung 6 „Senken wie bisher“); Ist-Stand in der Dienst-Doku, Frage an den Vater als [B-1400](backlog/B-1400-gute-klausurnote-sinkt-am-naechsten-tag.md) | nein (kein Code) |
| Statuswechsel auf „geschrieben“ bei schon eingetragener Note wirkt nicht | 🟢 Reviewer | behoben (Auslöser erweitert), Test :410 | nein (🟢) |
| Doku „ohne Unterbrechung“ / „caller saves“ ungenau | 🟢 Reviewer | Doku korrigiert | nein |
| Lost Update zwischen Tageslauf und PATCH | 🟢 Reviewer | zurückgestellt als [B-1401](backlog/B-1401-notenstufe-lost-update-beim-tageslauf.md) | nein |
| `NotenstufeMigrationTests` rot in der vollen Suite (`no column named BetterSince`) | eigener Fund (Freigabe 11 → 🟡), nicht im Brief vorhergesagt | Test auf rohes SQL umgestellt; Mutante M23 (Unique-Index weg) → rot | **2** |
| M22/M7b grün: Statusprüfung doppelt gehalten | eigener Fund | nur Testkommentar als Absichtserklärung beschriftet | nein (Kommentar) |

**Review-Zähler Sprint 1: 2** (Grenze 5). Re-Review über die Fixes: keine 🔴/🟡, drei akzeptierte 🟢-Randfälle (Status hin
und zurück wendet erneut an; Note vor dem Klausurtag wirkt erst bei der nächsten Änderung; Tageslauf unter dem Schreib-Lock
am Klausurtag) – in der Dienst-Doku benannt.

### Mutanten (nach der letzten Code-Änderung, `Debug`, `.claude/scripts/mutant-probe.py`)

Test: `KlassenarbeitStufeTests|AnkerMigrationTests`, für M23 `NotenstufeMigrationTests`. Grundlinie davor und danach grün.

| Mutante | Stelle | erwartet | gemessen | Fall |
|---|---|---|---|---|
| M1 | SubjectLevelService.cs:195 Runden statt Abschneiden | red | red | AK 10 |
| M2 | :196 voller Abstieg | red | red | AK 1 runter |
| M3 | :196 Aufstieg nur eine Stufe | red | red | AK 1 hoch |
| M4 | KlassenarbeitenController.cs:233 jeder PATCH wendet an | red | red | AK 2 |
| M5 | :244 Jüngste-Prüfung weg | red | red | AK 4 |
| M6 | :241 nach Id statt Datum | red | red | AK 4 |
| M7 | :240 Statusfilter der Abfrage weg | red | red | AK 4 „geschrieben“ |
| M8 | :236 Schnappschuss-Ersatz | red | red | AK 5 |
| M9 | :249 Wirkung auf laufende Stufe gestapelt | red | red | AK 3 |
| M10 | :251 Bestwert überschrieben | red | red | AK 6 |
| M11 | :252 Anker immer | red | red | Entsch. 6 |
| M12 | :252 Anker nie | red | red | AK 9 |
| M13 | :254 Tag nicht als bewertet markiert | red | red | Eintragetag |
| M14 | :160 Anker in `Apply` ignoriert | red | red | AK 9 |
| M15 | :165 Takt sechs statt sieben Tage | red | red | AK 9 |
| M16 | :168 Anker fällt nach Hebung nicht | red | red | AK 9 |
| M17 | :176 Serie bricht nicht | red | red | AK 9 |
| M18 | :177 Anker hält auch das Senken auf | red | red | AK 9 |
| M19 | :227 kein Schnappschuss vor dem Anwenden | red | red | Review-Fund 1 |
| M20 | KlassenarbeitenController.cs:160 `Create` wendet nicht an | red | red | Review-Fund 1 |
| M21 | :233 Auslöser nur Notenänderung | red | red | Review-Fund 3 |
| M22 | SubjectLevelService.cs:237 Statusprüfung im Dienst weg | red | **green (abweichend)** | doppelt gehalten, s. o. |
| M23 | 20261124021849_NotenstufeChildSubjectLevel.cs:48 Unique-Index weg | red | red | Migrationstest |
| M7b | :240 (wie M7) gegen `Note_wirkt_wenn_die_Arbeit_geschrieben_wird` | red | **green (abweichend)** | doppelt gehalten, s. o. |

M22 und M7b sind kein Beleg und als solche ausgewiesen: die Regel „nicht geschriebene Arbeit wirkt nicht“ steht an zwei
Stellen; jede allein hält den Test grün, die erste Zusicherung dort ist darum als Absichtserklärung beschriftet. Die
Absichtserklärungen ohne Mutante: AK 5 „ohne Fach“, AK 7 „keine Buchung“, AK 11 „ClearGrade“, AK 8.

## Verlauf

- Branch per `--ff-only` auf `main` 46ae88ad gezogen (siehe Vorlauf); B-745 `geschaetzt` → `in-arbeit`, AK 9–11 wörtlich
  aus den Entscheidungen 6–8 abgeleitet und in der Story ausgewiesen.
- Gezielter Lauf nach dem Bau: 16 neue Tests grün; nach den Review-Fixes 37 (Klassenarbeiten, Prognose, Stufe, Anker).
- Volle Suite 1 abgebrochen (Testhost 13 min bei 15 s CPU, Maschine unter Last der Nachbarspuren); Suite 2 mit
  `--blame-hang-timeout`: 3069 grün, **1 rot** – `NotenstufeMigrationTests` („table ChildSubjectLevels has no column named
  BetterSince“, Zeile 52). Behoben (Zähler 2), danach gezielt 20 grün.
- Suite 3 (Endstand): **3070 von 3070 grün, exit 0**, 14 min 43 s. `dotnet format Pugling.sln --verify-no-changes` sauber,
  `dotnet build Pugling.sln -c Release` 0 Fehler. Die von `DocsCaptureTests` neu geschriebenen Dateien (`docs/openapi/v1.json`,
  `docs/api-examples/*`, `openapi-examples.generated.json`) unterschieden sich nur in den Zeilenenden und sind
  zurückgesetzt – der Vertrag ist unverändert, wie im Brief vorhergesagt.
- Vorhergesagte Pflichtzeilen (Freigabe 12): keine eingetreten; `FullRunTouchedActions` blieb 349, keine G-Liste rot.

## Runde 2 — Rollengang / Abnahme

Gang als **API-Gang an einer Kopie der echten DB** (`kopie-server.sh`, Port 5211, nach der letzten Code-Änderung
gebaut), kein Browser-Gang: die Eingabe der Note im Vater-UI ist der unveränderte `PATCH class-tests/{id}`, und die
sichtbare Anzeige der Wirkung gehört zu B-746/B-743. Skript `rollengang.py` im Scratchpad des Laufs.

- **Vater — abgenommen.** Testjunge, Englisch, Stufe 6. Arbeit am Klausurtag mit Note 2,0 nachgetragen → Schnappschuss 6,
  Stufe 2 („die gute Arbeit zählt sofort“). Dieselbe Note noch einmal → 2. Korrektur auf 4,7 → 4, Bestwert bleibt 2
  („die Korrektur stellt richtig statt doppelt zu ändern“). Note gelöscht → bleibt 4 (Entscheidung 8). Kein
  Ledger-Eintrag (letzte Buchung des Kindes 09:45, Gang 22:49). Offen bleibt seine Frage B-1400.
- **Sohn — abgenommen als Leser.** `me/subject-levels` zeigt nach jedem Schritt dieselben Werte wie die Vater-Sicht;
  Gefühl und Darstellung sind nicht Teil dieser Story (B-743).
- **Creator — Regressionszeuge.** Kein Pfad im Diff; Suite grün.

**B-745: abgenommen.**

## Retrospektive

**Nachschau:** B-741 und B-742 (Notenstufe berechnen bzw. lesen, beide `abgenommen`, bisher ohne `nachgeschaut`, Senke
dieses Sprints) nachgesehen. B-741: `Apply` Zeile für Zeile gegen AK und Doku, Unique-Race-Fang gegen den Index – kein
Defekt; nur die Test-Zerbrechlichkeit in `NotenstufeMigrationTests` (Einfügen übers heutige Modell nach dem Zurückfahren),
in diesem Sprint behoben. B-742: Besitz-Filter beider Lese-Controller am Code und im Rollengang – kein Defekt.
`nachgeschaut: 2026-12-02` an beiden gesetzt. Index: **Nachgeschaut 618 von 680**.

**Was die eigenen Tore durchgelassen haben:** Der wichtigste Fund kam vom Reviewer, nicht aus meinen Tests: eine Note, die
am Klausurtag vor dem ersten Zugriff eingetragen wird, fand keinen Schnappschuss – und weil die Wirkung nur am Ereignis
„Note geändert“ hängt, kam sie nie nach. Mein Test-Helfer legte den Schnappschuss **immer vor** der Note an; AK 5 („ohne
Schnappschuss wirkt nicht“) ließ mich „kein Schnappschuss“ als einen Fall denken, obwohl es zwei sind (nie entstanden /
noch nicht entstanden). Zweitens fiel ein älterer Migrationstest erst in der vollen Suite – die Domänen-CLAUDE.md nennt das
nur für nullable gemachte Spalten, nicht für neue.

**Vorgeschlagener Mechanismus (nur Vorschlag, Freigabe 3):** eine Zeile in pm-loop Step 4: *„Hängt eine Wirkung an einem
Ereignis (Note geändert) und ihre Vorbedingung entsteht lazy (Schnappschuss beim ersten Zugriff des Tages), testet je ein
Fall beide Reihenfolgen: Vorbedingung vor dem Ereignis und Ereignis vor der Vorbedingung.“* Prüfweg: hätte B-744/B-745 so
gebaut, wäre `Note_am_Klausurtag_vor_jedem_Zugriff_wirkt` vor dem Review entstanden. Bewusst ungedeckt bleibt das
Migrationstest-Muster (ein Tor dafür bräuchte einen Lauf jeder älteren Migrationsklasse gegen jedes neue Modell – die volle
Suite tut das bereits, nur spät).

**Von außen gekommen:** nichts (kein Fund aus `anmerkungen` oder vom Nutzer).

## Abschlussbericht

- **B-745 — abgenommen.** Klausurnote hebt die Stufe voll, senkt höchstens eine; Anker bis sieben Tage besseres Maß;
  Kommanote abgeschnitten; `ClearGrade` dreht nicht zurück; keine Münzen.
- **Branch:** `claude/nachtlauf-2026-12-03-a-dc7180` (auf `main` 46ae88ad aufgesetzt), nicht gepusht, nicht gemergt;
  letzter Commit siehe `git log` (Commit dieses Protokolls).
- **Tests:** volle Suite 3070 von 3070 grün (exit 0); 23 Mutanten + M7b, 22 rot am gemeinten Test, 2 als doppelt gehalten
  ausgewiesen.
- **Migration:** `20261201221258_Anker` (zwei Spalten an `ChildSubjectLevels`), an einer Kopie der echten DB geprobt.
  Spur d legt parallel eine eigene an – beim Merge ist die spätere auf die frühere neu zu erzeugen (Kette verlängern, nicht
  falten); beide berühren `PuglingDbContextModelSnapshot.cs`.
- **Review-Zähler:** 2 von 5.
- **Neue Stories:** [B-1400](backlog/B-1400-gute-klausurnote-sinkt-am-naechsten-tag.md) (`Frage`, wartet auf den Vater),
  [B-1401](backlog/B-1401-notenstufe-lost-update-beim-tageslauf.md) (`Defekt`, P3, 🟢 zurückgestellt).
- **Offene Fragen an den Vater:** (1) B-1400 – soll eine gute Klausurnote die Stufe gegen das Senken schützen (heute sinkt
  sie am nächsten Lauf um eins, wenn die letzte Senkung eine Woche zurückliegt)? (2) Der Anker hebt nach „sieben Tagen“ im
  Takt des Senkens, also wenn zwischen erstem und aktuellem besseren Tag 7 Tage liegen (Tag 1 → Tag 8); Tage ohne Zugriff
  unterbrechen die Serie nicht. So gemeint? (3) Retro-Vorschlag oben landen oder verwerfen.
- **Danach Schluss** (Auftrag: nur diese Spur).

## Runde 3 — Antworten der Orchestrierung, Sprint 2

Die Orchestrierungs-Sitzung hat die drei offenen Fragen **stellvertretend auf Anweisung des Nutzers** beantwortet
(„Beantworte die offenen Fragen der 4 Läufe nach deinen eigenen Empfehlungen“) und einen zweiten Sprint beauftragt:

1. B-1400 → Möglichkeit 2: die Klausur startet den Sieben-Tage-Takt (`LastLoweredOn` = Klausurtag), bauen.
2. Anker-Takt Tag 1 → Tag 8, Tage ohne Zugriff unterbrechen nicht: bestätigt (in B-745 vermerkt).
3. Retro-Vorschlag: landet die Orchestrierung nach dem Merge; `pm-loop` bleibt hier unberührt.

## Sprint 2 — Ziel & Umfang

**Sprint-Ziel:** *Der Sohn behält die Stufe, die ihm eine Klausur gegeben hat, mindestens eine Woche lang, und kein
gleichzeitiger Zugriff kann die vom Vater eingetragene Wirkung still überschreiben.*

**Umfang:** B-1400 (S), B-1401 (S). Fünfer-Zähler neu: 0.

**Entwickler-Brief:**

- **Quelle der Wahrheit:** weiter `SubjectLevelService` (einziger Schreiber von `ChildSubjectLevel`).
- **B-1400:** `ApplyExamAsync` setzt `LastLoweredOn = test.ScheduledDate` bei jeder Wirkung (heben, senken, gleich); nur
  wenn die Arbeit wirkt (jüngste geschriebene), sonst nichts. Doku an `LastLoweredOn` erweitern („oder die Klausur, die die
  Stufe zuletzt gesetzt hat“).
- **B-1401:** `EvaluatedOn` als Concurrency-Token (`PuglingDbContext`); `EvaluateAndMeasureAsync` fängt
  `DbUpdateConcurrencyException` wie den Unique-Fang und hängt die Zeilen ab. Der Klausurpfad liest die Zeile unter dem
  Schreib-Lock seiner Transaktion und kann den Konflikt nicht selbst bekommen.
- **Migration:** eine leere Migration `NotenstufeNebenlaeufigkeit` (nur Modell-Annotation, kein DDL) nach `Anker`.
- **Vorhergesagte Pflichtzeilen (Freigabe 12):** keine Route, kein FK, kein Default – keine. Bei B-1401 möglich: ältere Tests,
  die eine Level-Zeile in einem Kontext lesen und nach einer Änderung aus einem anderen Kontext speichern
  (`SetStoredLevel`-Helfer schreiben nur `Level`, ohne `EvaluatedOn` zu ändern – erwartet grün).
- **Testweg:** B-1400 vier Fälle in `KlassenarbeitStufeTests`; B-1401 ein Test mit `SaveChangesInterceptor`, der zwischen
  Lesen und Speichern des Tageslaufs die Klausur aus einem zweiten Kontext anwendet.

**Review-Zähler Sprint 2:** 0

## Sprint 2 — Iteration 1, umgesetzt

**Backend (kein Vertragsbruch, kein Frontend-Anteil):**

- **B-1400:** `SubjectLevelService.ApplyExamAsync` setzt bei jeder Wirkung `LastLoweredOn` auf den Klausurtag, höchstens
  auf heute. Doku an der Methode und an `ChildSubjectLevel.LastLoweredOn` angepasst; der Satz „open question B-1400“
  ist ersetzt.
- **B-1401:** `ChildSubjectLevel.EvaluatedOn` ist Concurrency-Token (`PuglingDbContext`). `EvaluateAndMeasureAsync` fängt
  `DbUpdateConcurrencyException` und hängt die Zeilen ab, genau wie beim Unique-Fang. Leere Migration
  **`20261202072728_NotenstufeNebenlaeufigkeit`**; der Snapshot-Diff ist genau `.IsConcurrencyToken()`.
- **Tests:** `KlassenarbeitStufeTests` +6, jetzt 24. Darunter ist ein Renn-Test mit `SaveChangesInterceptor`: ein
  zweiter Host, und der Gewinner schreibt per eigener Verbindung vor dem Speichern des Tageslaufs.

**Migrationsprobe an einer frischen Kopie der echten DB** (`kopie-server.sh`, Port 5211, Release): `NotenstufeNebenlaeufigkeit`
ist als letztes Glied nach `Anker` eingespielt. Die sechs Bestandszeilen von `ChildSubjectLevels` sind unverändert.

### Review und Zähler (Sprint 2)

| Fund | Einstufung | Behandlung | Zählt |
|---|---|---|---|
| Ein nach dem Schnappschuss in die Zukunft verschobenes Klausurdatum friert das Senken bis dahin ein | 🟡 Reviewer | behoben: höchstens heute; Test `Verschobenes_Klausurdatum_friert_das_Senken_nicht_ein` | **1** |
| Eine späte Eintragung setzt den Takt hinter eine zwischenzeitliche Senkung zurück (verkürzt ihn) | 🟡 Reviewer | **nicht** behoben, weil es sichtbares Verhalten ist und Entscheidung 1 es wörtlich so will → Frage [B-1402](backlog/B-1402-spaete-noteneintragung-verkuerzt-den-senk-takt.md) | **2** |
| Renn-Test startet einen zweiten Host (Laufzeit?) | 🟢 Reviewer | gemessen: die Klasse läuft in 24 s, kein Handlungsbedarf | nein |
| Doku `LastLoweredOn` um die Kappung ergänzen | 🟢 Reviewer | ergänzt | nein |

**Review-Zähler Sprint 2: 2** (Grenze 5). Das Re-Review über den Fix fand nichts Neues. Es bestätigt außerdem, dass der
Klausurpfad (`Create`/`Update` in der Transaktion, SQLite `BEGIN IMMEDIATE`) den Token-Konflikt nicht selbst bekommen
kann. Vorhergesagte Pflichtzeilen (Freigabe 12): keine vorhergesagt, keine eingetreten.

### Mutanten Sprint 2 (nach der letzten Code-Änderung, `Debug`, `.claude/scripts/mutant-probe.py`)

Test: `KlassenarbeitStufeTests`. Die Grundlinie war davor und danach grün. Die Probe prüft den gemeinten Testnamen.

| Mutante | Stelle | erwartet | gemessen | Fall |
|---|---|---|---|---|
| N1 | SubjectLevelService.cs:263 Takt nicht gesetzt | red | red | B-1400 AK 1–3 |
| N2 | :263 ohne Kappung auf heute | red | red | Review-Fund 1 |
| N3 | :263 Takt ab Eintragung (`today`) | red | red | AK 3 |
| N4 | :263 Takt nur beim Senken durch die Klausur | red | red | AK 2 |
| N5 | :253 ältere Arbeit setzt den Takt vor dem Rücksprung | red | red | AK 4 |
| N6 | PuglingDbContext.cs:997 Concurrency-Token weg | red | red | B-1401 AK 1 |
| N7 | SubjectLevelService.cs:84 Konflikt-Fang greift nie | red | red | B-1401 AK 2 |

## Sprint 2 — Rollengang / Abnahme

Der Gang lief als **API-Gang an der Kopie** (Skript `rollengang.py`, Port 5211, nach der letzten Code-Änderung gebaut). Der
Sieben-Tage-Takt selbst ist über die API nicht in Echtzeit abzulaufen. Er ist durch die Tests mit eingefrorener Uhr belegt;
an der Kopie wurde der gespeicherte Zustand geprüft.

- **Vater: abgenommen.** Er hat für den Testjungen eine Englisch-Arbeit am Klausurtag mit Note 2,0 nachgetragen: Stufe 2
  und `LastLoweredOn` = 2026-12-02, also der Klausurtag. Die Korrektur auf 4,7 ergibt 4, der Bestwert bleibt 2; das
  Löschen der Note dreht nichts zurück. In seinen Worten: „Die gute Arbeit gilt jetzt eine Woche, nicht einen Tag.“
- **Sohn: abgenommen als Leser.** Nach jedem Schritt zeigt `me/subject-levels` dieselben Werte wie die Vater-Sicht. Ein
  gleichzeitiger Login kann die Note nicht mehr überschreiben (Renn-Test).
- **Creator: Regressionszeuge.** Kein Pfad im Diff.

**B-1400: abgenommen. B-1401: abgenommen.**

## Sprint 2 — Retrospektive

**Nachschau:** B-745 (Sprint 1) beim Bau erneut gelesen und zweimal reviewt. An B-745 selbst kein neuer Defekt;
`nachgeschaut: 2026-12-02`.

**Was die eigenen Tore durchgelassen haben:** Der Fund mit dem verschobenen Datum kam vom Reviewer. Ich hatte
`ScheduledDate` als „den Klausurtag“ gelesen. Dass das Datum nach dem Schnappschuss noch verschoben werden kann, hatte ich
schon in Sprint 1 (B-744: nur ein Fachwechsel verwirft den Schnappschuss) gesehen, aber nicht auf den neuen Gebrauch
übertragen. Die Lehre gilt allgemein: Wer ein veränderliches Feld als Stichtag liest, muss prüfen, ob es sich nach dem
Ereignis noch ändern darf.

**Vorgeschlagener Mechanismus (nur Vorschlag, `pm-loop` bleibt unberührt):** Im Entwickler-Brief steht je neu gelesenem
Feld eine Zeile „wer schreibt es noch, und wann?“. Prüfweg: Mit dieser Zeile hätte der Brief von Sprint 2 `PATCH
scheduledDate` als zweiten Schreiber genannt, und der Kappungs-Test wäre vor dem Review entstanden.

**Von außen gekommen:** die drei Antworten der Orchestrierung (stellvertretend für den Nutzer), kein Fund.

## Sprint 2 — Verlauf

- B-1400 und B-1401 gingen von `geschaetzt` auf `in-arbeit`. B-1400 trägt die Entscheidung der Orchestrierung, B-1401 ist
  autonom gegrillt (Freigabe 1, `art: Defekt`).
- Gezielte Läufe: nach B-1400 22 grün, nach B-1401 inklusive Schema- und Migrationstests 55 grün, nach dem Review-Fix 24
  grün in der Klasse.
- `dotnet format Pugling.sln --verify-no-changes` sauber. Volle Suite (Release, `--blame-hang-timeout 8m`): **3076 von 3076
  grün, exit 0**, 16 min 42 s unter der Last der Nachbarspuren.
- Die Dateien, die `DocsCaptureTests` neu geschrieben hat, unterschieden sich nur in den Zeilenenden und sind
  zurückgesetzt. Der Vertrag ist unverändert, wie vorhergesagt.
- Markdownlint auf die eigenen Dateien ist sauber. Zwei MD024-Meldungen in `pm-sitzung-2026-11-30.md` stammen von `main`.

## Sprint 2 — Abschlussbericht

- **B-1400: abgenommen.** Eine Klausur startet den Sieben-Tage-Takt am Klausurtag, höchstens am heutigen Tag. Eine gute
  Note hält jetzt eine Woche statt einen Tag.
- **B-1401: abgenommen.** `EvaluatedOn` ist Concurrency-Token. Ein Tageslauf, der das Rennen gegen eine Klausurnote
  verliert, verwirft seine Bewertung, statt Stufe und Anker zu überschreiben, und endet ohne Fehler.
- **Branch:** `claude/nachtlauf-2026-12-03-a-dc7180`, nicht gepusht, nicht gemergt. Je Story ein Commit (siehe `git log`).
- **Tests:** volle Suite 3076 von 3076 grün. Sieben Mutanten, alle rot am gemeinten Test.
- **Migration:** `20261202072728_NotenstufeNebenlaeufigkeit` ist leer (nur Modell-Annotation) und an einer frischen Kopie
  der echten DB geprobt. Beim Merge gilt wie für `Anker`: hinter Migrationen anderer Spuren neu erzeugen, die Kette nur
  verlängern.
- **Review-Zähler Sprint 2:** 2 von 5.
- **Neue Story:** [B-1402](backlog/B-1402-spaete-noteneintragung-verkuerzt-den-senk-takt.md) (`Frage`, wartet auf den
  Vater).
- **Offene Fragen an den Vater:**
  1. B-1402: Soll eine spät eingetragene Note den Takt auf den Klausurtag zurücksetzen, auch wenn der Lernstand
     zwischendurch schon gesenkt hat, oder gewinnt der spätere Tag?
  2. Retro-Vorschlag Sprint 2: eine Zeile „wer schreibt es noch?“ je neu gelesenem Feld im Entwickler-Brief. Landen oder
     verwerfen?

## Runde 4 — Antwort auf B-1402, Sprint 3

Die Orchestrierung hat B-1402 **stellvertretend auf Anweisung des Nutzers** beantwortet: **Möglichkeit 2, der spätere
Tag gewinnt** (`LastLoweredOn = max(bisher, Klausurtag)`). Das Datum-Verschieben ohne Notenänderung bleibt wie heute.
Beauftragt: bauen mit roter Probe am Montag/Mittwoch/Donnerstag-Beispiel, Review, Suite, Abnahme, Commit. Danach ist die
Spur fertig.

**Sprint-Ziel:** *Eine spät eingetragene Note verkürzt dem Sohn nie die Woche, die eine Senkung ihm lässt.*
**Umfang:** B-1402 (S). Fünfer-Zähler neu: 0. **Vorhergesagte Pflichtzeilen (Freigabe 12):** keine, und keine eingetreten.

### Umgesetzt

- `SubjectLevelService.ApplyExamAsync`: `testDay = min(ScheduledDate, heute)`; `LastLoweredOn` wird nur gesetzt, wenn es
  leer oder früher ist. Die Doku an Methode und Spalte sagt jetzt: „never moves back“.
- Tests: `Spaete_Eintragung_verkuerzt_den_Takt_nicht` (AK 1) und `Senkung_vor_der_Klausur_verdraengt_den_Klausurtag_nicht`
  (AK 2). `KlassenarbeitStufeTests` hat jetzt 26 Tests.

### Review und Zähler (Sprint 3)

| Fund | Einstufung | Behandlung | Zählt |
|---|---|---|---|
| AK 2 ohne haltende Mutante (`if (LastLoweredOn is null)` blieb grün), obwohl die Story „gedeckt“ sagte | 🟡 Reviewer | Test ergänzt, Mutante P6 rot | **1** |
| Spätere Korrektur setzt den Takt nicht zurück; zurückverschobenes Datum verlängert ihn | 🟢 Reviewer | so entschieden (wörtlich „max“), in Doku und Story-Verlauf benannt | nein |
| Doku der Spalte und der Methode ungenau | 🟢 Reviewer | umformuliert | nein |

**Review-Zähler Sprint 3: 1** (Grenze 5). Das Re-Review fand nichts Neues.

### Mutanten Sprint 3 (`Debug`, nach der letzten Code-Änderung)

| Mutante | Stelle | erwartet | gemessen | Fall |
|---|---|---|---|---|
| P1 | SubjectLevelService.cs:267 immer zuweisen (Stand B-1400) | red | red | AK 1 |
| P2 | :267 Takt gar nicht setzen | red | red | B-1400 AK 1–3 |
| P3 | :266 ohne Kappung auf heute | red | red | B-1400 Review-Fund |
| P4 | :266 Takt ab Eintragung | red | red | B-1400 AK 3 |
| P5 | :267 früherer Tag gewinnt (`>`) | red | red | AK 1, AK 2 |
| P6 | :267 vorhandenes Datum nie ersetzen | red | red | AK 2 |

### Rollengang / Abnahme

Es gab keinen neuen API-Gang. Der Pfad des Vaters (`PATCH class-tests/{id}`) ist unverändert, und die Wirkung zeigt sich
erst über mehrere Tage, die sich an der Kopie nicht abspielen lassen. Der gespeicherte Zustand nach einer Note ist im
Gang von Sprint 2 belegt. Die Mehrtagesfälle belegen die Tests mit eingefrorener Uhr.

- **Vater: abgenommen.** „Die Woche nach einer Senkung gehört dem Jungen, auch wenn ich die Note erst später eintrage.“
- **Sohn: abgenommen als Leser**, ohne sichtbare Änderung außer dem späteren Senken.
- **Creator: Regressionszeuge.**

**B-1402: abgenommen.**

### Retrospektive Sprint 3

**Nachschau:** B-1400 (Sprint 2) erneut gelesen und reviewt. Der Fund dieses Sprints betrifft eine Lücke in B-1402s
eigener Behauptung „AK 2 gedeckt von den Tests aus B-1400“, keinen Defekt an B-1400. Gesetzt: `nachgeschaut: 2026-12-02`.

**Was die eigenen Tore durchgelassen haben:** Ich hatte AK 2 „gedeckt“ genannt, ohne eine Mutante zu nennen, die ihn hält.
Alle B-1400-Tests begannen mit leerem `LastLoweredOn`, darum konnte ein Vergleich mit einem vorhandenen Wert nie fallen.
Das ist die CLAUDE.md-Regel „je Fall benennen, welche Änderung ihn rot macht“, angewandt auf ein Kriterium, das auf fremde
Tests verweist.

**Vorschlag (nur Vorschlag, `pm-loop` unberührt):** Ein AK, das sich auf „bestehende Tests“ beruft, braucht wie jedes
andere eine benannte Mutante. Prüfweg: Mit dieser Regel hätte P6 vor dem Review in der Mutantenliste gestanden.

### Verlauf Sprint 3

- Gezielte Läufe: 25 grün nach dem Bau, 26 nach dem Review-Fix.
- `dotnet format Pugling.sln --verify-no-changes` sauber. Volle Suite (Release, `--blame-hang-timeout 8m`): **3078 von 3078
  grün, exit 0**, 18 min 4 s. Die von `DocsCaptureTests` neu geschriebenen Dateien hatten nur andere Zeilenenden und sind
  zurückgesetzt.

## Abschlussbericht der Spur a (alle drei Sprints)

- **B-745: abgenommen** (Sprint 1, 23c5d0cf).
- **B-1400: abgenommen** (Sprint 2, d3b8586a).
- **B-1401: abgenommen** (Sprint 2, 3df2e11a).
- **B-1402: abgenommen** (Sprint 3, Commit nach diesem Protokoll).
- **Branch:** `claude/nachtlauf-2026-12-03-a-dc7180`, nicht gepusht, nicht gemergt.
- **Tests:** Endstand 3078 von 3078 grün. Mutanten: Sprint 2 sieben, Sprint 3 sechs, alle rot am gemeinten Test.
- **Migrationen der Spur:** `20261201221258_Anker` und `20261202072728_NotenstufeNebenlaeufigkeit` (leer). Beide sind an
  Kopien der echten DB geprobt. Beim Merge mit anderen Spuren hinter deren Migrationen neu erzeugen, die Kette nur
  verlängern.
- **Review-Zähler:** Sprint 1 2/5, Sprint 2 2/5, Sprint 3 1/5.
- **Offene Fragen an den Vater:** keine Story wartet mehr. Offen sind nur die Retro-Vorschläge, die die Orchestrierung
  nach dem Merge landet oder verwirft:
  - Sprint 1: beide Reihenfolgen einer lazy entstehenden Vorbedingung testen.
  - Sprint 2: „wer schreibt es noch?“ im Entwickler-Brief.
  - Sprint 3: Ein AK, das auf bestehende Tests verweist, braucht eine benannte Mutante.
