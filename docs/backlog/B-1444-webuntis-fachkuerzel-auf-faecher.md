---
tags: [typ/story, status/gegrillt, bereich/hausaufgaben, rolle/supervisor]
aliases: [WebUntis-Fachkürzel]
status: gegrillt
prio: P3
art: Wunsch
groesse: ""
wo: ""
migration: ""
vertragsbruch: ""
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

## Verlauf

- **2026-12-02** — angelegt nach dem ersten echten Import (Theodor: „D:“, „L:“ ohne Fach; Friedrich:
  Englisch/Französisch zugeordnet, „Kunst:“ ohne Fach).
- **2026-12-02** — ausformuliert: Abgleich ist exakter Namensvergleich, `getSubjects` (vom Connector nicht
  gerufen) liefert an der AVS die Langnamen; zusätzlich trifft „Mathematik“ das Fach „Mathe“ nicht.
- **2026-12-02** — gegrillt: Zuordnung automatisch über `getSubjects`, Fach 2 wird „Mathematik“, ohne Treffer
  Langname als Präfix, kein Nachziehen, robust und streng, Langname im Feld `subject` (Entscheidungen 1–6).
