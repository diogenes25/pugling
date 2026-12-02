---
tags: [typ/story, status/geschaetzt, bereich/hausaufgaben, rolle/supervisor]
aliases: [WebUntis-Fachkürzel]
status: geschaetzt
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
