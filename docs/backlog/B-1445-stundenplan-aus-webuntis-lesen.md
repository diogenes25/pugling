---
tags: [typ/story, status/geschaetzt, bereich/lehrplan, rolle/supervisor]
aliases: [Stundenplan aus WebUntis lesen]
status: geschaetzt
prio: P1
art: Wunsch
groesse: M
wo: beides
migration: ja
vertragsbruch: nein
quelle: docs/plan-stundenplan-tagesvorbereitung.md (Chat 2026-12-03, Schritt 1 N1)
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
zählen nicht.

## Akzeptanzkriterien

Je Kriterium die Änderung, die es rot macht.

1. Der Connector ruft `getTimetable` für die Schüler-Id des Zugangs mit Start- und Enddatum (`yyyyMMdd`) auf und liest
   Datum, Fach (Lang- und Kurzname) und Unterrichtstext; abgesagte Stunden fallen weg. Rot: `cancelled` mitnehmen, die
   Schüler-Id nicht senden.
2. `POST supervisor/children/{childId}/timetable/school-import` holt die nächsten 7 Tage ab heute, macht daraus je
   Wochentag × zugeordnetem Fach einen Eintrag mit Quelle `WebUntis` und gibt die Einträge sowie die nicht zuordenbaren
   Fachnamen zurück. Rot: Fach nicht zuordnen (Eintrag mit falschem Fach) oder unbekannte Fächer stumm verwerfen.
3. Ein zweiter Import ersetzt nur die `WebUntis`-Einträge des Kindes; von Hand gepflegte bleiben, und ein Fach, das schon
   von Hand am selben Wochentag steht, wird nicht doppelt angelegt. Rot: alle Einträge löschen oder Dubletten zulassen.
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
