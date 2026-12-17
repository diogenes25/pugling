---
tags: [typ/story, status/abgenommen, bereich/lehrplan, rolle/supervisor]
aliases: [Tagesvorschau morgen je Kind]
status: abgenommen
prio: P1
art: Wunsch
groesse: M
wo: beides
migration: nein
vertragsbruch: nein
quelle: docs/plan-stundenplan-tagesvorbereitung.md (Chat 2026-12-03, Schritt 2 N3)
grund: ""
ersetzt_durch: []
---

# B-1447 · Tagesvorschau „morgen“ je Kind

Als **Supervisor** und als **Kind** möchte ich sehen, welche Fächer und welches Thema morgen in der Schule dran sind,
damit das Kind am Abend genau den Stoff für den nächsten Tag übt.

## Ist-Stand am Code

Geprüft am 2026-12-03 auf `nachtlauf/2026-12-03-stundenplan` (nach B-1445).

- Der Stundenplan ist ein Wochenmuster je Kind (`backend/Pugling.Api/Models/TimetableEntities.cs`, `TimetableEntry`:
  Fach × Wochentag, `TimeOfDay`, seit B-1445 `Source` und `Topic`). Gelesen wird er nur vom Tagesplaner als Gewichtung
  (`backend/Pugling.Api/Services/Supervisor/DailyPlanner.cs:342-347`, „Fach heute oder morgen" → `DailyPlanRules.cs:200`)
  und von der Vater-Liste. Eine Sicht „morgen" gibt es nicht.
- **Thema aus WebUntis:** `TimetableEntry.Topic` trägt den Unterrichtstext, den WebUntis zur Stunde führt (B-1445). Ob die
  Schule dort ein Thema einträgt, zeigt erst der echte Abruf.
- **Unit des Fachs von Hand:** gibt es schon als Pflegedaten: `Textbook` je Kind mit `SubjectId` und `CurrentUnitId`
  (`backend/Pugling.Api/Models/AdminEntities.cs:201-234`), gepflegt im Vater-Web über `TextbooksController`
  (`backend/Pugling.Api/Controllers/Supervisor/TextbooksController.cs:24`). Die Unit trägt `Label` und `Topics`
  (`backend/Pugling.Api/Models/CurriculumEntities.cs:67-81`).
- „Heute" und „morgen" entstehen nur in `LearningDay` (Tor `Tage_Entstehen_Nur_Im_Lerntag`).
- Muster für eine Lesesicht, die Kind **und** Vater lesen: `ChildClassTestsController`
  (`backend/Pugling.Api/Controllers/Student/ChildClassTestsController.cs:18-22`, Route `student/children/{childId}/…`,
  `[Authorize]` + `ChildOwnershipFilter`). Im Sohn-Web zeigt `KlassenarbeitKarte` eine solche Sicht.

## Die echte Lücke

Eine Sicht „morgen in der Schule": je Stunde des morgigen Wochentags Fach und Thema, das Thema aus WebUntis, sonst aus der
aktuellen Unit des Buchs im Fach. Für Vater und Kind lesbar, ohne Pflicht und ohne Malus.

## Akzeptanzkriterien

1. `GET student/children/{childId}/day-preview` liefert den Tag nach heute (`LearningDay`) und je Stundenplan-Eintrag
   dieses Wochentags Fach, Uhrzeit-Text und Thema. Rot: den Wochentag von heute nehmen.
2. Thema-Quelle: trägt der Eintrag ein WebUntis-Thema aus einem Import, dessen Fenster morgen enthielt, ist es das Thema
   (`topicSource = School`); sonst die aktuelle Unit des Buchs, dessen Fach passt (`topicSource = Unit`, mit Unit-Id, Label
   und Themen; bei zwei Büchern das ältere); sonst kein Thema (`None`). Rot: Unit vor dem WebUntis-Thema, die Unit eines
   Buchs aus einem anderen Fach oder eines anderen Kindes, ein veraltetes Schulthema.
3. Kein Eintrag morgen (Wochenende) → leere Liste, kein Fehler.
4. Die Vorschau ist nur ein Vorschlag (Entscheidung 2): sie legt weder Pflicht noch Plan noch Buchung an. Rot: ein
   Ledger-Eintrag oder Tagesplan entsteht beim Lesen.
5. Kind liest seine eigene, der Supervisor die seines Kindes; fremdes Kind 404.
6. Das Vater-Web zeigt „Morgen in der Schule" im Stundenplan-Bereich, die Sohn-App eine Karte auf der Startseite (nur wenn
   morgen Stunden sind).

## Schätzung

**M**, `wo: beides`, `migration: nein` (liest nur), `vertragsbruch: nein` (neuer Endpunkt).

### Risiken

1. Das Wochenmuster kennt keine Ferien und keine ausfallenden Stunden – die Vorschau zeigt dann Stunden, die es nicht gibt.
   Folge der Speicherung aus B-1445; als Vorschlag ohne Malus tragbar.
2. Zwei Bücher im selben Fach: genommen wird das älteste mit gesetzter Unit (deterministisch über die Id).

### Angriffsplan

Service `DayPreviewService` → Controller unter `student/children/{childId}/day-preview` → Contracts → Client → Vater-Web
(`TimetableSection`) → Sohn-Karte mit i18n.

### Testweg

`DayPreviewTests` (Integration gegen die Testfabrik, Kind-Fixture), Vitest für beide Oberflächen, Reviewer.

## Entscheidungen

1. **Thema der Stunde: der WebUntis-Eintrag zuerst, sonst die Unit des Fachs, die von Hand angegeben wird.** Folge: Die
   Zuordnung Fach → Unit muss es als Pflegedaten geben. Kosten: manuelle Pflege je Fach, wenn WebUntis kein Thema liefert.
2. **Stundenplan-Pflicht: zunächst nur ein Vorschlag.** Erst wenn die Tagesvorschau zwei Wochen lang ohne Fehler läuft,
   wird neu entschieden, ob daraus eine Pflicht mit Malus wird (B-621). Folge: Die Tagesvorschau erzeugt keinen Malus.

Aus dem Ist-Stand, keine neue Entscheidung: Die „Unit des Fachs von Hand" ist die vorhandene `Textbook.CurrentUnitId` je
Fach (Entscheidung 1 verlangt Pflegedaten, die es gibt). „Morgen" heißt der Kalendertag nach heute, wie im Titel; am
Freitag ist die Vorschau leer.

## Verlauf

- **2026-12-03** — angelegt aus dem Plan `docs/plan-stundenplan-tagesvorbereitung.md`, Schritt 2 (N3). `unverifiziert` bleibt bis zum Ausformulieren.
- **2026-12-03** — Entscheidungen übernommen: alle fünf Empfehlungen aus `docs/fragen-vater-stundenplan-2026-12-03.md`, bestätigt durch den Nutzer (Quelle: Chat 2026-12-03). Stufe bleibt `idee`, bis ausformuliert.
- **2026-12-03** — Nachtlauf Stundenplan ([Protokoll](../pm-sitzung-2026-12-03-stundenplan.md)): **ausformuliert** und
  **gegrillt** (Themenquelle Entscheidung 1, kein Malus Entscheidung 2, Ausgabe an beide aus der User Story), **geschaetzt** M.
- **2026-12-03** — gebaut auf `nachtlauf/2026-12-03-stundenplan` (715ad909), Review-Fixes 6fa035d6. Keine Migration.
  Endpunkt `GET student/children/{childId}/day-preview` ([Authorize] + `ChildOwnershipFilter`), `DayPreviewService`,
  Vertrag `DayPreviewResponse`/`DayPreviewLessonResponse`/`DayPreviewTopicSource`, Client `GetDayPreviewAsync`;
  Sohn-Karte `MorgenKarte` neben der Klassenarbeit-Karte, Vater-Block `MorgenInDerSchule` im Stundenplan-Bereich.
- **2026-12-03** — Review `pugling-reviewer`: ein Schulthema ist der Text **einer** datierten Stunde des letzten Imports;
  ohne neuen Import zeigte die Vorschau jede Woche den alten Text als „morgen" und verdeckte die aktuelle Unit → das
  Schulthema gilt nur, wenn das Fenster des Imports (Importtag + 6) morgen enthielt, sonst springt die Unit ein (folgt aus
  Entscheidung 1 „Thema aus WebUntis, sonst Unit", keine neue Entscheidung; AK 2 dazu geschärft). Nicht blockierend, offen
  gelassen: Sortierung nach dem Freitext „10. Stunde" vor „3. Stunde"; Bücher ohne `SubjectId`, deren Reihe ein Fach trägt.
  `frontend-reviewer`: die Vater-Sicht blendete sich bei jedem Neu-Lesen aus und verschluckte Fehler → alte Vorschau bleibt
  stehen, `ListenAusfall` mit „Erneut laden"; Doku-Kommentar des `TimetableSection` zurück an seinen Platz; `aria-labelledby`.
- **2026-12-03** — Belege je AK (Mutantenprobe nach dem letzten Edit, Debug bzw. Vitest):
  AK 1 morgen statt heute → `DayPreviewTests.Morgen_Zeigt_…` (D1 `AddDays(0)` → rot), Wochentag (D3 → rot);
  AK 2 Schule vor Unit (D5 → rot), Unit mit Label (D6 → rot), Buch des Geschwisters (D4 → rot), älteres Buch (D8 → rot),
  veraltetes Schulthema → `Ein_Altes_Schulthema_Gilt_Nicht_…` (D7 → rot); AK 3 → `Ohne_Stunden_Morgen_Ist_Die_Liste_Leer`,
  Stundenplan des Geschwisters (D2 → rot); AK 4 → `Kind_Liest_Seine_Vorschau_Ohne_Dass_…` (zählt Ledger und Tagespläne –
  schwach: das Kind hat keinen Plan, ein eingeschmuggelter Abrechnungsaufruf bliebe grün); AK 5 → derselbe Fall mit
  Kind-Token und `Fremdes_Kind_Ist_Nicht_Zu_Sehen`; AK 6 Sohn-Karte → `MorgenKarte.test.tsx` (FK1 Thema, FK2 Leerfall → rot),
  Vater-Block → `stundenplanImport.test.tsx` (FV1–FV6 → rot).

  | Mutante | Stelle | erwartet | gemessen |
  |---|---|---|---|
  | D1 | DayPreviewService.cs:16 | red | red |
  | D2 | DayPreviewService.cs:18 | red | red |
  | D3 | DayPreviewService.cs:18 | red | red |
  | D4 | DayPreviewService.cs:24 | red | red |
  | D5 | DayPreviewService.cs:35 | red | red |
  | D6 | DayPreviewService.cs:39 | red | red |
  | D7 | DayPreviewService.cs:38 | red | red |
  | D8 | DayPreviewService.cs:28 | red | red |
  | FK1 | MorgenKarte.tsx:29 | red | red |
  | FK2 | MorgenKarte.tsx:21 | red | red |
  | FV1–FV3 | ChildCarePanels.tsx (vor dem Review-Fix) | red | red |
  | FV4 | ChildCarePanels.tsx:130 | red | red |
  | FV5 | ChildCarePanels.tsx:137 | red | red |
  | FV6 | ChildCarePanels.tsx:139 | red | red |

  Gemessen 2026-12-03 12:05–12:40 an 715ad909 bzw. 6fa035d6 + Arbeitsbaum, Grundlinie jeweils grün. D1, D3, D4, D6 liefen vor
  dem Review-Fix; der Fix fügte nur eine Bedingung und Tests hinzu, deren Zeilen D7/D8 nach dem Fix maßen.
- **2026-12-03** — Rollengang an der Kopie der echten DB (`kopie-server.sh`, Port 5203, nach dem letzten Edit gestartet,
  Skript `rollengang.py`, Ausgabe im Protokoll): Friedrich (Kind 3) mit leerem Stundenplan → `lessons: []` für den 04.12.; nach drei Einträgen für Freitag zeigt die Vorschau Englisch mit „Unit 1 Australia – country and continent" (`Unit`, 13 Themen aus dem echten Buch), Französisch und Mathe aus ihren Büchern; der Sohn liest dieselbe Vorschau mit eigenem Token, Theodors gibt ihm `404`.
  **Nicht gelaufen:** der Klick-Rollengang in Vater-Web und Sohn-App – das Vorschau-Werkzeug startet nur das Frontend des
  Haupt-Checkouts, ein Dev-Server per Hand ist hier nicht erlaubt. Die Oberfläche ist nur durch Komponententests belegt
  (Vitest 157 Dateien / 1758 Tests grün). Ein Mensch klickt noch: die Karte „Morgen in der Schule" auf der Sohn-Startseite (mit und ohne Plan) und der Block im Stundenplan des Vater-Webs.
- **2026-12-03** — Abnahme-Stand: volle Suite `dotnet test Pugling.sln -c Release` **3277 / 3277 grün** (9 min, aus dem
  Worktree), `dotnet build Pugling.sln` 0 Fehler, `dotnet format Pugling.sln --verify-no-changes` sauber, Vitest 1758 grün,
  `tsc -b` sauber; Reviewer `pugling-reviewer` und `frontend-reviewer` gelaufen, Funde eingearbeitet. **Bleibt `in-arbeit`:** der Rollengang der Oberfläche fehlt (volle Regel).
- **2026-12-16** — Nachtlauf Spur c ([Protokoll](../pm-sitzung-2026-12-16b-c.md)): Freigabe des Nutzers (Autonomer Modus) 2026-12-16, Entscheidung nach Empfehlung des Agenten. **Klick-Rollengang gefahren** (Wegwerf-Instanz Port 5430/5431, Browser-Pane): Vater-Web `?bereich=schule` zeigt „Morgen in der Schule (17.12.2026)“ mit Latein (Thema der Schule), Englisch (Unit 3 Sport, Buch) und Mathe (kein Thema bekannt); die Sohn-Startseite zeigt dieselbe Karte mit Fach-Chips. Ohne Plan beim Kind erscheint die Karte ebenfalls. Leerfall (Wochenende) bleibt durch `MorgenKarte.test.tsx` belegt. **abgenommen.**
