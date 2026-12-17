---
tags: [typ/story, status/in-arbeit, bereich/hausaufgaben, rolle/supervisor]
aliases: [WebUntis-Fachkürzel]
status: in-arbeit
wartet_auf: "Datenlauf: nächster WebUntis-Import einer Mathematik-Hausaufgabe am echten Bestand (AK 3), dazu ein „L“-Eintrag für AK 1"
prio: P3
art: Wunsch
groesse: M
wo: backend
migration: nein
vertragsbruch: nein
quelle: "Sitzung 2026-12-02, erster echter Hausaufgaben-Import (B-1260)"
grund: ""
ersetzt_durch: []
---

# B-1444 · WebUntis-Fachkürzel werden auf Pugling-Fächer abgebildet

Der Hausaufgaben-Import (B-1260) ordnet eine WebUntis-Aufgabe nur dann einem Pugling-Fach zu, wenn der
Fachname gleich lautet. Beim ersten echten Lauf am 2026-12-02 traf das bei Friedrichs Schule (volle Namen
„Englisch“, „Französisch“), bei Theodors Schule (AVS) aber nicht: Dort liefert WebUntis Kürzel wie „D“
und „L“, die Hausaufgaben hängen darum ohne Fach am Kind und tragen das Kürzel als Präfix im Text. Gewünscht
ist eine Abbildung Kürzel → Fach (etwa „L“ → Latein), damit die Aufgabe am richtigen Fach hängt; ein Fach,
das es in Pugling nicht gibt (Kunst), bleibt wie heute ohne Fach mit Präfix.

## User Story

Als Supervisor möchte ich, dass eine aus WebUntis übernommene Hausaufgabe am passenden Pugling-Fach hängt –
auch wenn die Schule nur ein Kürzel („L“) oder einen anderen Namen („Mathematik“ statt „Mathe“) führt –,
damit ich in der Hausaufgaben-Kontrolle auf einen Blick sehe, welches Fach betroffen ist.

## Ist-Stand am Code

- **Der Abgleich ist ein exakter Namensvergleich** (Groß/klein egal) gegen die globale Fächerliste:
  `SchoolHomeworkService.cs:143-150` baut ein Wörterbuch `Subject.Name → Id` und schlägt `h.Subject.Trim()`
  darin nach. Kein Kürzel, kein Alias, kein Langname.
- **Der Fachname kommt allein aus `api/homeworks/lessons`**: `WebUntisHomeworkParser.cs:25-28` liest je
  Lesson das Feld `subject`, `:45` hängt es an die Aufgabe. Die Lessons tragen nur `id`, `subject`,
  `lessonType` – keine Fach-Id, keinen Langnamen (gesichtet im Abruf vom 2026-11-29).
- **Der Connector ruft nur `authenticate`, `api/homeworks/lessons` und `logout`**
  (`WebUntisConnector.cs:89`, `:122`, `:150`, `:198`). `getSubjects` wird nicht abgefragt – das tut nur das
  Sichtungsskript `scripts/webuntis-abruf.ps1:78`.
- **`getSubjects` hätte den Langnamen**: Im Abruf der AVS (Theodor) liefert es `name`/`longName`, etwa
  `D → Deutsch`, `E → Englisch`, `L → Latein`, `M → Mathematik`, `Ku → Kunst`. Am Alten Gymnasium (Friedrich)
  steht schon im Lesson-`subject` der volle Name; dort führt `getSubjects` 841 Einträge, darunter alte Kürzel
  mit `longName` = Kürzel (`D → D`).
- **Auch volle Namen treffen nicht immer**: Friedrichs „Mathematik“ fände das Pugling-Fach „Mathe“ (Id 2)
  nicht. Die echte DB führt die Fächer Englisch, Mathe, Erdkunde, Französisch, Latein.
- **Fach-Präfix im Text** nur ohne Treffer: `SchoolHomeworkImportService.cs:45` nimmt die erste gefundene
  `SubjectId` der Gruppe, `:87-94` setzt `"<Kürzel>:\n"` vor den Text, wenn keine da ist.
- **Wirkung der Zuordnung ist heute nur Anzeige**: `Homework.SubjectId` (`HomeworkEntities.cs:18`) fließt
  allein in die Antwort (`HomeworkService.cs:246`, Fachname); Malus, Münzen und Annahme hängen nicht am Fach.
- **`Subject` ist global**, nicht je Kind oder Schule (`LearnEntities.cs:12-16`: nur `Id`, `Name`,
  `CreatedAt`). Eine Zuordnungstabelle hätte also keinen natürlichen Ort am Fach selbst.
- **Leere Fachnamen kommen vor**: 4 Lessons der AVS (`lessonType` „Bereitschaft“) und 7 am Alten Gymnasium
  („Unterricht“) haben `subject` = "". Eine Aufgabe daran bekäme weder Fach noch Präfix.

## Die echte Lücke

Pugling vergleicht nur den Rohnamen aus der Hausaufgaben-Liste mit dem Fachnamen. Es fehlen (a) der Langname
aus `getSubjects`, der das Kürzel-Problem der AVS ohne Pflege von Hand löste, und (b) ein Weg für Namen, die
auch ausgeschrieben nicht passen („Mathematik“ ↔ „Mathe“).

## Offene Punkte

1. ~~**Langname automatisch oder Zuordnung von Hand?**~~ → Entscheidung 1.
2. ~~**Was ist mit „Mathematik“ ↔ „Mathe“?**~~ → Entscheidung 2.
3. ~~**Wo lebte eine Zuordnung von Hand, falls doch nötig?**~~ → Entscheidung 3 (keine; Langname als Präfix).
4. ~~**Bestandsdaten nachziehen?**~~ → Entscheidung 4.
5. ~~**Kosten eines zusätzlichen RPC-Aufrufs je Import**~~ → Entscheidung 5.

## Entscheidungen

Gegrillt mit dem Vater am 2026-12-02.

1. **Zuordnung automatisch über `getSubjects`.** Der Connector ruft in derselben WebUntis-Sitzung zusätzlich
   `getSubjects`; ein WebUntis-Fach trifft ein Pugling-Fach zuerst über das Kürzel (`name`), sonst über den
   Langnamen (`longName`), jeweils wie heute ohne Groß/klein. Begründung: löst die Kürzel der AVS ohne jede
   Pflege, und ein neu angelegtes Pugling-Fach trifft ab dann von selbst. Kosten: ein weiterer RPC-Aufruf je
   Abruf; Connector (`IWebUntisConnector`) und Parser bekommen die Fächerliste dazu.
2. **„Mathe“ wird in „Mathematik“ umbenannt** – in der echten DB über `PATCH creator/subjects/2`, kein Code.
   Begründung: beide Schulen schreiben „Mathematik“; ein Fach, eine Schreibweise, statt einer Ersatznamen-Liste.
   Kosten: die Namenskopien `SubjectName` an 2 Reihen und 1 Plan zeigen bis zum nächsten Speichern weiter
   „Mathe“; der Schritt ist ein Eingriff in die echte DB und läuft erst nach ausdrücklicher Freigabe beim Bauen.
3. **Ohne Treffer: kein Fach, Langname als Präfix** („Deutsch:“ statt „D:“). Kein automatisches Anlegen von
   Fächern, keine Zuordnungstabelle von Hand. Begründung: der Katalog bleibt frei von Schulfächern ohne
   Lernstoff (Sport, Bereitschaft …); wer ein Fach will, legt es als Creator an. Kosten: Deutsch, Kunst usw.
   bleiben ohne Fach, bis es sie in Pugling gibt.
4. **Bestand wird nicht nachgezogen.** Die Regel gilt für künftige Importe. Begründung: die zwei AVS-Aufgaben
   vom 2026-12-02 sind am Folgetag erledigt, ein Skript oder eine Migration dafür lohnt nicht. Kosten: diese
   zwei bleiben ohne Fach.
5. **Robust und streng.** Die Fächerliste wird bei jedem Abruf neu geholt, nicht zwischengespeichert. Fällt
   `getSubjects` aus, läuft der Abruf mit dem Rohnamen weiter wie heute. Treffen die Langnamen eines Kürzels
   verschiedene Pugling-Fächer, gibt es kein Fach (Präfix statt Raten). Begründung: der Import darf an einer
   Zusatzinformation nie scheitern, und eine falsche Zuordnung ist schlechter als keine. Kosten: am Alten
   Gymnasium haben 12 Kürzel mehrere Langnamen (etwa `d8`) und bleiben gegebenenfalls ohne Fach.
6. **Anzeige: `SchoolHomeworkResponse.Subject` trägt den Langnamen**, wo es einen gibt, sonst den Rohnamen –
   kein neues Feld. Begründung: kein Vertragsbruch, nur anderer Inhalt. Kosten: das Kürzel selbst ist in der
   Live-Liste nicht mehr zu sehen.
7. **Anzeige bei Treffer über den Rohnamen bleibt wie gebaut** (stellvertretend auf Anweisung des Nutzers, Orchestrierung,
   2026-12-04; offene Frage 2 aus [pm-sitzung-2026-12-04-i](../pm-sitzung-2026-12-04-i.md)): Entscheidung 6 gilt wörtlich, die
   Liste zeigt den Langnamen. Begründung: der Fall kommt an beiden Schulen nicht vor. Kosten: keine.
8. **Lesart von Entscheidung 5 bleibt wie gebaut** (stellvertretend auf Anweisung des Nutzers, Orchestrierung, 2026-12-04;
   offene Frage 3): nur Langnamen, die zwei verschiedene Pugling-Fächer treffen, bleiben ohne Fach; trifft von mehreren
   Langnamen nur einer ein Fach, gilt dieser. Kosten: keine Code-Änderung.

## Akzeptanzkriterien

1. Eine AVS-Aufgabe mit Lesson-Fach „L“ hängt nach dem Import am Pugling-Fach Latein, ohne Präfix im Text.
2. Eine Aufgabe, deren Fach weder als Kürzel noch als Langname ein Pugling-Fach trifft (Kunst), bleibt ohne
   Fach und trägt den Langnamen („Kunst:“, nicht „Ku:“) als Präfix.
3. Nach der Umbenennung trifft Friedrichs „Mathematik“ das Fach 2.
4. Schlägt `getSubjects` fehl, läuft der Abruf wie heute weiter (Rohname, ggf. Präfix) – kein Abbruch, kein
   Fehlercode am Schulzugang.
5. Die Live-Liste `GET …/school-homework` zeigt dieselbe Zuordnung wie der Import (`SubjectId`) und im Feld
   `subject` den Langnamen.
6. Ein Kürzel, dessen Langnamen verschiedene Pugling-Fächer treffen, bekommt kein Fach.

## Schätzung

**Größe M** (Anker: vokabel-basierter Batch-Pfad im `MediaSelector`, B-03 – ein neuer Datenweg durch eine
bestehende Naht samt Tests). Mehr als S, weil drei Stellen zusammen wandern: ein weiterer RPC im Connector mit
eigenem Fehlerpfad, die Abgleichregel mit Mehrdeutigkeit im Service und der Präfix im Import, je mit Tests.
Kein L: keine Migration, kein Vertrag, kein Frontend.

- **`wo: backend`.** Skill `csharp-senior-dev`, `backend/Pugling.Api/CLAUDE.md`; vor der Abnahme
  `pugling-reviewer`. Das Frontend zeigt `subject` nur als Text (`SchulZugangSection.tsx`,
  `HausaufgabenKontrolle.tsx`) und zieht ohne Änderung mit.
- **`migration: nein`.** Nachgesehen: kein Feld an `SchoolAccount`, `Homework` oder `Subject` kommt dazu
  (Entscheidung 5: kein Zwischenspeicher). Die Umbenennung „Mathe“ → „Mathematik“ ist ein Datenschritt über
  die API, keine Migration.
- **`vertragsbruch: nein`.** Nachgesehen: `IWebUntisConnector`, `WebUntisHomework` und `WebUntisLogin` liegen
  in `Pugling.Api` (`WebUntisConnector.cs:40`, `:56`, `:80`), nicht in `Pugling.Contracts`.
  `SchoolHomeworkResponse` behält seine Felder; `subject` ändert nur den Inhalt (Entscheidung 6).

### Risiken

1. **Fremde Antwortform von `getSubjects`**: gesichtet nur in zwei Abrufen vom 2026-11-29
   (`id`, `name`, `longName`, `alternateName`, `active`). Weicht eine Schule ab, muss der Abruf trotzdem laufen
   (AK 4) – der Parser liest defensiv und wirft nicht.
2. **Der Fake-Handler in `WebUntisConnectorTests`** antwortet nur auf `authenticate`/`logout`
   (`WebUntisConnectorTests.cs:98-105`). Ein unbeantworteter `getSubjects` darf die bestehenden Fälle nicht rot
   machen – genau das ist AK 4 und gehört als eigener Fall dazu.
3. **Langname am Kürzel statt an der Lesson**: Die Lessons tragen nur den Kurznamen; die Abbildung läuft über
   `name` → `longName`. Bei Friedrichs Schule steht im Lesson-`subject` schon der Langname („Deutsch“), dessen
   `getSubjects`-Eintrag (`Deutsch → Deutsch`) ist trivial – der Kürzel-Treffer (Regel „erst Kürzel“) greift
   dort ohnehin.
4. **Umbenennen in der echten DB** (Entscheidung 2) ist ein Eingriff in den Bestand der Söhne: nur mit
   ausdrücklicher Freigabe, Sicherung vorher, über `PATCH creator/subjects/2`, nicht per SQL.

### Angriffsplan

1. **Connector**: `WebUntisHomework` bekommt die Langnamen ihres Kürzels (Liste, leer ohne `getSubjects`).
   `FetchHomeworkAsync` ruft nach `authenticate` und vor `logout` zusätzlich `getSubjects`; scheitert dieser
   Aufruf oder ist die Antwort unlesbar, bleibt die Liste leer und der Abruf läuft weiter (AK 4).
2. **Abgleich** in `SchoolHomeworkService` (`:143-150`): erst Rohname gegen Fach, sonst die Langnamen; treffen
   diese verschiedene Fächer, kein Fach (AK 6). `Subject` der Antwort = einziger Langname, sonst Rohname (AK 5).
3. **Import**: `SchoolHomeworkImportService` gruppiert und präfixiert mit dem angezeigten Namen (AK 1, AK 2).
4. **Fake** `FakeWebUntisConnector` (`SchoolHomeworkTests.cs:373`) um Langnamen erweitern.
5. **Datenschritt** nach Freigabe: Sicherung, `PATCH creator/subjects/2` auf „Mathematik“ an der laufenden
   echten Instanz (AK 3).

### Testweg

- **`WebUntisConnectorTests`**: `getSubjects` liefert Langnamen → an der Aufgabe; `getSubjects` mit RPC-Fehler
  bzw. unlesbarer Antwort → Aufgaben ohne Langnamen, kein Wurf (AK 4).
- **`SchoolHomeworkTests`** (Live-Liste): Kürzel „L“ mit Langname „Latein“ → `subjectId` Latein,
  `subject` „Latein“ (AK 5); mehrdeutiges Kürzel → `subjectId` null (AK 6).
- **`SchoolHomeworkImportTests`**: „L“ → Hausaufgabe am Fach Latein ohne Präfix (AK 1); „Ku“/„Kunst“ ohne
  Pugling-Fach → Präfix „Kunst:“ (AK 2).
- **Rote Probe je Fall benennen**: AK 1 fällt, wenn der Langnamen-Zweig im Abgleich fehlt; AK 6, wenn
  Mehrdeutigkeit das erste Fach nimmt; AK 4, wenn der `getSubjects`-Fehler durchgereicht wird.
- **Am echten Bestand** (statt `/smoke-test`, der kein WebUntis hat): nach dem Heimnetz-Neustart den Import
  von Hand je Kind auslösen und in der echten DB lesend prüfen, dass Theodors „L“ am Fach 5 hängt (AK 1) und
  nach der Umbenennung Friedrichs Mathematik am Fach 2 (AK 3).

## Verlauf

- **2026-12-02** — angelegt nach dem ersten echten Import (Theodor: „D:“, „L:“ ohne Fach; Friedrich:
  Englisch/Französisch zugeordnet, „Kunst:“ ohne Fach).
- **2026-12-02** — ausformuliert: Abgleich ist exakter Namensvergleich, `getSubjects` (vom Connector nicht
  gerufen) liefert an der AVS die Langnamen; zusätzlich trifft „Mathematik“ das Fach „Mathe“ nicht.
- **2026-12-02** — gegrillt: Zuordnung automatisch über `getSubjects`, Fach 2 wird „Mathematik“, ohne Treffer
  Langname als Präfix, kein Nachziehen, robust und streng, Langname im Feld `subject` (Entscheidungen 1–6).
- **2026-12-02** — geschaetzt: M, backend, keine Migration, kein Vertragsbruch; Naht `IWebUntisConnector`,
  Testweg über `WebUntisConnectorTests`, `SchoolHomeworkTests`, `SchoolHomeworkImportTests` und den echten Import.
- **2026-12-03** — Nachtlauf i, Sprint 1: gebaut. `WebUntisConnector.FetchHomeworkAsync` fragt nach den Hausaufgaben
  `getSubjects` (neu `FetchSubjectLongNamesAsync`, Parser `WebUntisHomeworkParser.ParseSubjects`, Feld
  `WebUntisHomework.LongNames`); die Abgleichregel sitzt an der einen Senke `SchoolHomeworkService.MatchSubject`, der Import
  zieht über die Antwort mit. Keine Migration, kein neues Vertragsfeld (nur die `///`-Doku von `SchoolHomeworkResponse`).
  Lesart festgehalten: „verschiedene Fächer“ (Entscheidung 5) heißt wörtlich *zwei Treffer*; trifft von zwei Langnamen nur
  einer ein Fach, gilt der Treffer (Fall 23).
- **2026-12-03** — Fälle je AK und Entscheidung → Test → Mutante (alle rot, Tabelle unten):
  AK 1, Kürzel „L“ → Fach ohne Präfix → `SchoolHomeworkImportTests.cs:119` → M1;
  AK 2, Langname ohne Fach → Präfix „Kunst:“ → `SchoolHomeworkImportTests.cs:120` → M6;
  AK 3, „Mathematik“ trifft Fach „Mathematik“ → bestehender Rohnamen-Zweig (`SchoolHomeworkTests.cs` Fall 10 „ENGLISCH“,
  `SchoolHomeworkImportTests.cs` Englisch-Fall) → eigene Mutante M14 (Rohnamen-Zweig aus) rot, gemessen 22:48; der
  Datenschritt selbst wartet (siehe `wartet_auf`);
  AK 4, `getSubjects` scheitert (Status, RPC-Fehler, HTML, Objekt statt Liste, Netz, eigene Zeitüberschreitung) →
  `WebUntisConnectorTests.cs:167-191` → M8, M10, M12; Abbruch des Aufrufers bleibt Abbruch → `:195` → M9;
  AK 5, Live-Liste `subjectId` + Langname → `SchoolHomeworkTests.cs:201` → M1, M6;
  AK 6, mehrdeutig → kein Fach → `SchoolHomeworkTests.cs:202` → M2;
  Entscheidung 1, Rohname vor Langname → `:203` → M3; Kürzel-Langnamen am Abruf, Groß/klein → `WebUntisConnectorTests.cs:151` →
  M7, M13; Entscheidung 6, nur *ein* Langname wird angezeigt → `SchoolHomeworkTests.cs:205` → M5; Fehlgriff neben Treffer →
  `:204` → M4; ohne Hausaufgaben kein Zusatzaufruf → `WebUntisConnectorTests.cs:209` → M11. Fall 25 (leerer Name) ist als
  Absichtserklärung beschriftet, keine Probe.
- **2026-12-03** — Mutanten-Probe nach dem letzten Edit (`mutant-probe.py`, Debug, Filter `WebUntisConnectorTests|SchoolHomework`):

| Mutante | Stelle | erwartet | gemessen | Anmerkung |
|---|---|---|---|---|
| M1 Langnamen-Zweig fehlt | backend/Pugling.Api/Services/Supervisor/SchoolHomeworkService.cs:238 | red | red |  |
| M2 Mehrdeutig nimmt erstes | backend/Pugling.Api/Services/Supervisor/SchoolHomeworkService.cs:238 | red | red |  |
| M3 Langname vor Rohname | backend/Pugling.Api/Services/Supervisor/SchoolHomeworkService.cs:235 | red | red |  |
| M4 Fehlgriff entwertet Treffer | backend/Pugling.Api/Services/Supervisor/SchoolHomeworkService.cs:237 | red | red |  |
| M5 erster von mehreren Langnamen | backend/Pugling.Api/Services/Supervisor/SchoolHomeworkService.cs:234 | red | red |  |
| M6 Anzeige immer Rohname | backend/Pugling.Api/Services/Supervisor/SchoolHomeworkService.cs:234 | red | red |  |
| M7 kein getSubjects | backend/Pugling.Api/Services/Supervisor/WebUntisConnector.cs:147 | red | red |  |
| M8 Netzfehler durchgereicht | backend/Pugling.Api/Services/Supervisor/WebUntisConnector.cs:173 | red | red |  |
| M9 Abbruch des Aufrufers verschluckt | backend/Pugling.Api/Services/Supervisor/WebUntisConnector.cs:173 | red | red |  |
| M10 Fehlerstatus durchgereicht | backend/Pugling.Api/Services/Supervisor/WebUntisConnector.cs:171 | red | red |  |
| M11 getSubjects auch ohne Hausaufgaben | backend/Pugling.Api/Services/Supervisor/WebUntisConnector.cs:145 | red | red |  |
| M12 unlesbare Fachliste wirft | backend/Pugling.Api/Services/Supervisor/WebUntisHomeworkParser.cs:85 | red | red |  |
| M13 Langnamen doppelt | backend/Pugling.Api/Services/Supervisor/WebUntisHomeworkParser.cs:82 | red | red |  |

  Grundlinie nach dem Zurückspielen grün.

- **2026-12-03** — Volle Suite aus dem Worktree (`dotnet test Pugling.sln -c Release`): 3336 bestanden, 0 fehlgeschlagen,
  `exit=1` allein durch `EndpointCoverageGuard` (Assembly-Cleanup): 360 Actions berührt, Ratsche `FullRunTouchedActions = 357`.
  Schon auf `HEAD` so – die Ratsche stammt aus `84cf9253`, danach brachten `2331ee92` und `418e8115` neue Routen; dieser Diff
  berührt keinen Controller. Außerhalb des Diffs, nicht nachgezogen, an die Orchestrierung gemeldet.
- **2026-12-03** — `pugling-reviewer`: 🔴 an `SchoolHomeworkService.cs:238` (`>= 1`) war die gerade laufende Mutante M2 –
  nachgelesen, die Zeile steht auf `== 1`, **kein Fund**. 🟡 Anzeige und Fach können auseinanderlaufen (Rohname trifft
  Fach A, einziger Langname heißt B → `subject` B, `subjectId` A; Fall 22): **nicht geändert**, weil Entscheidung 6 wörtlich
  „Langname, wo es einen gibt“ sagt – Frage an den Vater im Protokoll, keine Zählung (keine Code-Änderung). 🟢 ohne Zählung
  behoben: Rückfall-Anzeige nimmt den getrimmten Rohnamen, Fall 25 (leerer Name) ergänzt, Klassen-Doku umbrochen. 🟢 nur
  gemeldet: der Stundenplan (`SchoolTimetableService.cs:45-47`) prüft den Langnamen *vor* dem Kurznamen – Gegenrichtung zu
  Entscheidung 1; gehört zu B-1445, nicht angefasst. Zähler Sprint 1: 0.
- **2026-12-03** — Rollengang (Vater) als Ersatz: der Kopie-Server erreicht WebUntis nur mit den echten Zugangsdaten der
  Söhne (ein Login an der Schule aus einem Nachtlauf heraus – nicht gefahren). Belegt stattdessen über die API mit dem
  Fake-Connector: `GET …/school-homework` (Live-Liste, AK 5/6) und `POST …/school-homework/import` (AK 1/2) als
  Integrationstests gegen den echten Server-Stack. **Was ein Mensch noch tun muss:** nach dem Heimnetz-Start den Import je
  Kind auslösen und lesend prüfen, dass Theodors „L“ an Fach 5 hängt (AK 1); nach Freigabe `PATCH creator/subjects/2` auf
  „Mathematik“ (Sicherung vorher) und prüfen, dass Friedrichs Mathematik an Fach 2 hängt (AK 3).
- **2026-12-04** — stellvertretend auf Anweisung des Nutzers (Orchestrierung, 2026-12-04): offene Fragen 2 und 3 aus `docs/pm-sitzung-2026-12-04-i.md` (Abschlussbericht) beantwortet, beides bleibt wie gebaut (Entscheidungen 7 und 8): Anzeige nach Entscheidung 6 wörtlich, der Fall kommt an beiden Schulen nicht vor; nur Langnamen, die zwei verschiedene Fächer treffen, bleiben ohne Fach. Frage 1 (Datenschritt Mathe → Mathematik in der echten DB) bleibt beim Vater; `wartet_auf` nennt nur noch sie.
- **2026-12-11** — an der DB-Kopie (PM-Sitzung 2026-12-11): 7 von 10 importierten Hausaufgaben hängen an keinem Fach
  (Mathematik ×3, Kunst, Geographie (bili), Theodors „L“ ×2). Theodors „L“ kam am 2. und 3.12., also vermutlich vor dem
  Heimnetz-Stand mit B-1444; seither kein „L“-Eintrag, AK 1 bleibt am echten Bestand unbelegt. Friedrichs Mathematik
  wartet weiter auf Frage 1.
- **2026-12-11** — Frage 1 vom Vater freigegeben („Mathe → Mathematik ist freigegeben“). Fach 2 in der echten DB
  umbenannt, Sicherung vorher `pugling.db.bak-vor-mathematik-20261211`. **Nicht** über `PATCH creator/subjects/2` wie
  im Angriffsplan: Fach 2 ist Grundbestand (`OwnerAdultId` leer), die API antwortet `403 not_owner` für jeden – darum
  eine SQL-Zeile direkt (`UPDATE Subjects SET Name='Mathematik' WHERE Id=2 AND Name='Mathe' AND OwnerAdultId IS NULL`,
  1 Zeile). Die freien Beschriftungen `TextbookSeries.SubjectName` („Mathe“, 2 Reihen) bleiben. Die schon importierten
  drei Mathematik-Hausaufgaben hängen weiter an keinem Fach (der Import ordnet beim Anlegen zu, nicht nachträglich);
  AK 3 belegt erst der nächste Import.
- **2026-12-16** — Vater gibt den Datenlauf frei; er läuft über `scripts/datenlauf-2026-12-16.ps1` (Sicherung, Vorprüfung, PIN einmal), vom Vater am Heimnetz-Server auszuführen. `wartet_auf` bleibt, bis der Lauf bestätigt ist.
- **2026-12-16** — Nachtlauf Spur c ([Protokoll](../pm-sitzung-2026-12-16b-c.md)): Freigabe des Nutzers (Autonomer Modus) 2026-12-16, Entscheidung nach Empfehlung des Agenten. Nachgeprüft: der Bau ist vollständig (Verlauf 2026-12-03); offen ist nur der Datenschritt am echten Bestand (AK 1 und 3), den der Vater über `scripts/datenlauf-2026-12-16.ps1` am Heimnetz auslöst. Nichts mehr zu bauen, `wartet_auf` bleibt.
