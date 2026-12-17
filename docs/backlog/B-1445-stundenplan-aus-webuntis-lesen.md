---
tags: [typ/story, status/in-arbeit, bereich/lehrplan, rolle/supervisor]
aliases: [Stundenplan aus WebUntis lesen]
status: in-arbeit
prio: P1
art: Wunsch
groesse: M
wo: beides
migration: ja
vertragsbruch: nein
quelle: docs/plan-stundenplan-tagesvorbereitung.md (Chat 2026-12-03, Schritt 1 N1)
wartet_auf: "Probe gegen den echten WebUntis-Zugang (liefert die Schule `getTimetable` dem Elternlogin?) – Datenlauf mit dem Vater"
grund: ""
ersetzt_durch: []
---

# B-1445 · Stundenplan aus WebUntis lesen

Als **Supervisor** möchte ich, dass Pugling den Stundenplan meines Kindes aus WebUntis liest, damit die Tagesvorbereitung
weiß, welches Fach an welchem Tag dran ist, ohne dass ich ihn von Hand pflege.

## Ist-Stand am Code

Geprüft am 2026-12-03 auf `main` b56c8b1d.

- Der Connector kennt nur einen Abruf: `IWebUntisConnector.FetchHomeworkAsync`
  (`backend/Pugling.Api/Services/Supervisor/WebUntisConnector.cs:84`). Er meldet sich per JSON-RPC `authenticate` an
  (`:145-196`), ruft `api/homeworks/lessons` ab (`:121-123`) und meldet sich ab (`:141`). Ein Stundenplan-Abruf fehlt.
- Dass der Elternzugang den Stundenplan sehen darf, ist belegt: B-651 hält aus dem Probe-Login vom 2026-11-18 fest, dass
  „Prüfungen, Stundenplan, Abwesenheiten …" freigeschaltet sind (`docs/backlog/B-651-webuntis-hausaufgaben-als-pflicht.md:69`).
  **Welcher Endpunkt** mit der Sitzung antwortet, ist nicht an der echten Schule geprüft (der Lauf darf WebUntis nicht abrufen).
- Der Stundenplan ist ein Wochenmuster: `TimetableEntry` = Kind × Fach × Wochentag, dazu freier Text `TimeOfDay`
  (`backend/Pugling.Api/Models/TimetableEntities.cs:7-18`). Eine Quelle gibt es nicht.
- Gepflegt wird er nur von Hand: `TimetableController` mit `GET`/`POST`/`DELETE` unter
  `supervisor/children/{childId}/timetable` (`backend/Pugling.Api/Controllers/Supervisor/TimetableController.cs:14,28,41,60`).
  Ein Fach je Wochentag (`:48-49`, 409 `timetable_slot_taken`).
- Leser des Stundenplans: der Tagesplaner (`backend/Pugling.Api/Services/Supervisor/DailyPlanner.cs:342-347`, Fach heute
  oder morgen → `DailyPlanRules.cs:200`), das Löschen eines Fachs (`Controllers/Creator/SubjectsController.cs:163`) und die
  Liste selbst. Keiner unterscheidet nach Herkunft.
- Vertrag: `EntryResponse(Id, ChildId, SubjectId, SubjectName, DayOfWeek, TimeOfDay)` und `CreateEntryDto`
  (`backend/Pugling.Contracts/Supervisor/ProfileDtos.cs:71,74`). Frontend: `TimetableSection`
  (`frontend/src/vater/ChildCarePanels.tsx:119`), Client `frontend/src/lib/api.ts:433-438`.
- Zugang, Wächter und Fächer-Zuordnung gibt es schon für die Hausaufgaben: `SchoolHomeworkService.FetchAsync`
  (`backend/Pugling.Api/Services/Supervisor/SchoolHomeworkService.cs:91-158`) prüft Zugang, Host-Regel, gesperrten Login
  und lesbares Passwort, bildet Fehler auf `school_login_failed`/`school_unreachable` ab und ordnet das WebUntis-Fach per
  Namen (ohne Groß/klein) einem Pugling-Fach zu (`:143-150`). Die Testfabrik ersetzt den Connector durch
  `FakeWebUntisConnector` (`backend/Pugling.Api.Tests/SchoolHomeworkTests.cs:373`).

## Die echte Lücke

1. Ein Abruf des Stundenplans im Connector, testbar gegen eine erfundene Antwort in der dokumentierten Form.
2. Ein Weg, der daraus Einträge des Wochenmusters macht, die der Planer schon liest – neben den von Hand gepflegten.
3. Eine Herkunft je Eintrag, damit ein erneuter Abruf nur seine eigenen Einträge ersetzt und B-1446 denselben Weg nutzt.

## Ausformulierung: Speicherung (vom Nutzer an die Ausformulierung delegiert)

Der Auftrag vom 2026-12-03 lässt „eigene Tabelle oder `TimetableEntry` mit Quelle" offen. Gewählt: **`TimetableEntry`
mit Quelle** (`Manual`, `WebUntis`; B-1446 ergänzt seinen Wert) und einem optionalen **Thema** (der Unterrichtstext, den WebUntis zur Stunde
führt, `lstext`). Gründe aus dem Code: alle drei Leser (oben) lesen `TimetableEntries` und wirken dann ohne Umbau; B-1445
Entscheidung 1 verlangt, dass B-1446 „dieselben Einträge" schreibt. Kosten: das Wochenmuster kennt keine einzelnen Daten –
ausfallende Stunden einer Woche sieht es nicht. Gespeichert wird (nicht je Abruf geladen), weil der Planer nachts ohne
Schulzugang rechnen muss; also **Migration**, die Bestandszeilen als `Manual` übernimmt.

Endpunkt in WebUntis: JSON-RPC `getTimetable` mit `element = {id: StudentId, type: 5}` – derselbe RPC-Pfad und dieselbe
Sitzung wie `authenticate`, offiziell dokumentiert (WebUntis JSON-RPC-Schnittstelle). Abgesagte Stunden (`code: cancelled`)
gehören weiter zum Wochenmuster, nur ohne ihren Text (nach Review, siehe Verlauf).

## Akzeptanzkriterien

Je Kriterium die Änderung, die es rot macht.

1. Der Connector ruft `getTimetable` für die Schüler-Id des Zugangs mit Start- und Enddatum (`yyyyMMdd`) auf und liest
   Datum, Fach (Lang- und Kurzname) und Unterrichtstext; eine abgesagte Stunde zählt zum Wochenmuster, ihr Text wird kein
   Thema. Rot: die Schüler-Id nicht senden, die abgesagte Stunde verwerfen, ihren Text als Thema nehmen.
2. `POST supervisor/children/{childId}/timetable/school-import` holt die nächsten 7 Tage ab heute, macht daraus je
   Wochentag × zugeordnetem Fach einen Eintrag mit Quelle `WebUntis` und gibt die Einträge sowie die nicht zuordenbaren
   Fachnamen zurück. Rot: Fach nicht zuordnen (Eintrag mit falschem Fach) oder unbekannte Fächer stumm verwerfen.
3. Ein zweiter Import ersetzt nur die `WebUntis`-Einträge des Kindes, und nur an Wochentagen, an denen die abgerufene Woche
   Stunden zeigt; von Hand gepflegte bleiben, und ein Fach, das schon von Hand am selben Wochentag steht, wird nicht doppelt
   angelegt. Eine Ferienwoche (keine Stunde) und ein freier Tag löschen nichts. Rot: alle Einträge löschen, Dubletten
   zulassen, einen Wochentag ohne Stunden ersetzen.
4. Kein Zugang, abgelehnter Login, nicht erreichbare Schule und unlesbares Passwort antworten mit denselben Codes wie der
   Hausaufgaben-Abruf; die Einträge bleiben dann unverändert. Rot: bei einem Fehler vorher löschen.
5. `GET …/timetable` liefert zusätzlich `source` und `topic` (additiv). Rot: Feld fehlt.
6. Die Bestandszeilen der echten DB tragen nach der Migration `source = Manual` (Probe an der Kopie). Rot: Vorgabe falsch.
7. Das Vater-Web zeigt die Herkunft und hat einen Knopf „Aus WebUntis übernehmen", der das Ergebnis meldet.
8. Nur ein Supervisor des Kindes darf importieren (fremdes Kind 404, Kind-Token 403).

## Schätzung

**Größe: M** (Anker B-03: neuer Pfad in bestehendem System). `wo: beides` – der Knopf gehört dazu (Frontend-Norm „jeder
Endpunkt braucht ein UI"). `migration: ja` (zwei Spalten an `TimetableEntries`). `vertragsbruch: nein` (Felder additiv).

### Risiken

1. **Endpunkt nicht an der echten Schule geprüft.** `getTimetable` ist dokumentiert, aber ob die Schule es dem Elternlogin
   für das Kind liefert, zeigt erst der echte Abruf → `wartet_auf` nach dem Bau.
2. **Fachnamen.** WebUntis schreibt teils Kürzel („Franz."); zugeordnet wird über Lang- **oder** Kurznamen, der Rest wird
   gemeldet, nicht geraten.
3. **Gemeinsamer Wächter.** Die Prüfungen des Hausaufgaben-Abrufs werden geteilt, nicht kopiert – ein Umbau an
   `FetchAsync` darf dessen Tests nicht ändern.

### Angriffsplan

1. Connector: `FetchTimetableAsync` + `WebUntisTimetableParser` (Fixture-Test).
2. Modell + Migration (`TimetableSource`, `Topic`), Probe an der Kopie.
3. `SchoolHomeworkService`: Login-Wächter herauslösen; `SchoolTimetableService.ImportAsync`.
4. Endpunkt in `TimetableController`, DTOs additiv, Client.
5. Frontend: Knopf und Herkunft in `TimetableSection`.

### Testweg

`WebUntisConnectorTests` (Parser + Aufruf), neue `SchoolTimetableTests` gegen `SchoolWebAppFactory` (AK 2–5, 8),
Migrationsprobe an der Kopie (AK 6), Vitest für den Knopf, Reviewer `pugling-reviewer` + `frontend-reviewer`.

## Entscheidungen

1. **Quelle des Stundenplans: beides, WebUntis zuerst.** Die Datei (B-1446) ist der Ausweg, falls kein Zugang besteht.
   Folge: Der Connector braucht einen zusätzlichen Abruf, und B-1446 muss denselben Datenweg bedienen. Kosten: ein
   zweiter Eingangsweg, der dieselben Einträge schreibt.

Zurückgestellt (keine neue Entscheidung, eigene Idee bei Bedarf): ein täglicher Abruf durch den Import-Timer (B-1260). Die
Story verlangt nur, dass der Vater nicht von Hand pflegt; ein Knopfdruck erfüllt das.

## Verlauf

- **2026-12-03** — angelegt aus dem Plan `docs/plan-stundenplan-tagesvorbereitung.md`, Schritt 1 (N1). `unverifiziert` bleibt bis zum Ausformulieren.
- **2026-12-03** — Entscheidungen übernommen: alle fünf Empfehlungen aus `docs/fragen-vater-stundenplan-2026-12-03.md`, bestätigt durch den Nutzer (Quelle: Chat 2026-12-03). Stufe bleibt `idee`, bis ausformuliert.
- **2026-12-03** — Nachtlauf Stundenplan ([Protokoll](../pm-sitzung-2026-12-03-stundenplan.md)): **ausformuliert** gegen
  `main` b56c8b1d; **gegrillt**, weil die offenen Punkte gedeckt sind – Quelle durch Entscheidung 1, Speicherung und „speichern
  oder laden" vom Nutzer im Auftrag an die Ausformulierung delegiert, der tägliche Abruf zurückgestellt; **geschaetzt** M.
- **2026-12-03** — gebaut auf `nachtlauf/2026-12-03-stundenplan` (9844f339), Review-Fixes 77742eef (Backend) und 9159c38c
  (Frontend). Migration `20261203101929_StundenplanQuelle` (Spalten `Source`, `Topic`; Rückfüllung `Manual`) an der Kopie der
  echten DB geprobt (`kopie-server.sh`, Port 5203): eingespielt, 20.282 Datenzeilen unverändert, keine FK-Verletzung; die
  echte DB hat 0 Stundenplan-Zeilen, die Rückfüllung belegt darum `StundenplanQuelleMigrationTests` (liest den Rohwert).
- **2026-12-03** — Review `pugling-reviewer`: (1) eine Ferienwoche löschte alle WebUntis-Zeilen, ein Ausfall nahm dem
  Wochentag das Fach → ersetzt wird nur an Wochentagen mit Stunden, der Ausfall bleibt im Muster ohne Text; (2) zwei
  Importe oder Import gegen Handeintrag endeten als 500 → `concurrency_conflict` bzw. `timetable_slot_taken`.
  **AK 1 und 3 dazu nachgeschärft** – der alte Satz „abgesagte Stunden fallen weg" war meine Ausformulierung, keine
  Entscheidung; er widersprach dem eigenen Grund der Speicherung („das Wochenmuster kennt keine ausfallenden Stunden").
  Zur Bestätigung durch den Vater im Protokoll vermerkt. Nicht blockierend, offen gelassen: Fehler `-8509` (falsche
  Schüler-Id) meldet „später erneut" statt eines eigenen Texts. `frontend-reviewer`: Thema nur im Tooltip → sichtbar;
  Meldung blieb beim Kindwechsel stehen → `key` je Kind; Einzahl „1 Eintrag".
- **2026-12-03** — Belege je AK (Mutantenprobe nach dem letzten Edit, `.claude/scripts/mutant-probe.py`, Debug):
  AK 1 Schüler-Id/Datum/Sitzung → `WebUntisConnectorTests.Stundenplan_Abruf_Fragt_GetTimetable_…`, Ausfall im Muster ohne
  Text → `Stundenplan_Parser_Liest_Datum_Fach_Und_Text_Ohne_Ausfall` (R2 Text behalten → rot, R3 Ausfall verwerfen → rot);
  fremde Form → `Stundenplan_In_Fremder_Form_Ist_Unreachable`. AK 2 → `SchoolTimetableTests.Import_Ordnet_Faecher_Zu_…`;
  AK 3 → `Zweiter_Import_Ersetzt_Nur_…`, `Ferienwoche_Und_Freier_Tag_Loeschen_…` (R1 Wochentag-Filter weg → rot);
  AK 4 → `Gescheiterter_Abruf_Laesst_…`, `Ohne_Zugang_Kommt_…`; AK 5 → `Rows(...)` in beiden Import-Tests;
  AK 6 → `StundenplanQuelleMigrationTests`; AK 7 → `stundenplanImport.test.tsx` (3 Fälle); AK 8 →
  `Nur_Ein_Betreuer_Des_Kindes_Darf_Importieren`. Erste Probe M1–M8/F1–F2 (2026-12-03 11:40) alle rot; Nachprobe:

  | Mutante | Stelle | erwartet | gemessen |
  |---|---|---|---|
  | R1 | SchoolTimetableService.cs:59 | red | red |
  | R2 | WebUntisTimetableParser.cs:44 | red | red |
  | R3 | WebUntisTimetableParser.cs:43 | red | red |

  Gemessen an `9844f339 + Arbeitsbaum`, 2026-12-03 11:56, Grundlinie danach grün. Ungemessen: der `DbUpdateException`-Zweig
  (ein Wettlauf ist im In-Process-Test nicht verlässlich herzustellen).
- **2026-12-03** — Rollengang an der Kopie der echten DB (`kopie-server.sh`, Port 5203, nach dem letzten Edit gestartet,
  Skript `rollengang.py`, Ausgabe im Protokoll): Vater liest `GET …/timetable` (Felder `source`/`topic`), legt drei Einträge von Hand an (201, `source: Manual`); der Import antwortet an der Kopie `409 school_secret_lost` – die Kopie trägt eine Zugangszeile, aber nicht den Schlüssel, derselbe Pfad wie beim Hausaufgaben-Abruf; ein echter Abruf gegen WebUntis fand wie beauftragt nicht statt. Sohn: Import `403`.
  **Nicht gelaufen:** der Klick-Rollengang in Vater-Web und Sohn-App – das Vorschau-Werkzeug startet nur das Frontend des
  Haupt-Checkouts, ein Dev-Server per Hand ist hier nicht erlaubt. Die Oberfläche ist nur durch Komponententests belegt
  (Vitest 157 Dateien / 1758 Tests grün). Ein Mensch klickt noch: „Aus WebUntis übernehmen" mit Meldung, „· WebUntis" und das Thema am Eintrag, Wechsel des Kindes.
- **2026-12-03** — Abnahme-Stand: volle Suite `dotnet test Pugling.sln -c Release` **3277 / 3277 grün** (9 min, aus dem
  Worktree), `dotnet build Pugling.sln` 0 Fehler, `dotnet format Pugling.sln --verify-no-changes` sauber, Vitest 1758 grün,
  `tsc -b` sauber; Reviewer `pugling-reviewer` und `frontend-reviewer` gelaufen, Funde eingearbeitet. **Bleibt `in-arbeit`:** der Rollengang der Oberfläche fehlt (volle Regel), dazu die Probe gegen echtes WebUntis.
- **2026-12-16** — Nachtlauf Spur c ([Protokoll](../pm-sitzung-2026-12-16b-c.md)): Freigabe des Nutzers (Autonomer Modus) 2026-12-16, Entscheidung nach Empfehlung des Agenten. **Klick-Rollengang gefahren** (Wegwerf-Instanz, Schulzugang auf `nessa.localhost` mit `WebUntis:AllowedHostSuffix=localhost`, kein Netzverkehr): Knopf „Aus WebUntis übernehmen“ → 502, Meldung „WebUntis der Schule ist gerade nicht erreichbar. Später noch einmal abrufen.“ sichtbar; Herkunft „· WebUntis“ und Thema am Eintrag lesbar (Zeile per DB gesetzt, der Erfolgspfad des Knopfs selbst ist nur durch Vitest und die Backend-Tests belegt). **Befund und Fix:** die Rückmeldung stand erst hinter der Wochenliste, außerhalb des Bildschirms – jetzt direkt unter den Import-Knöpfen (`ChildCarePanels.tsx`, Test `meldet das Ergebnis direkt unter den Import-Knöpfen…`, rote Probe 1 von 10). **Bleibt `in-arbeit`** nur wegen Risiko 1 der Schätzung (echter Endpunkt ungeprüft); alle Akzeptanzkriterien sind gegen die dokumentierte Form belegt, mehr kann ohne echten Zugang nicht geprüft werden. Folge-Ideen: B-3500, B-3501.
