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
