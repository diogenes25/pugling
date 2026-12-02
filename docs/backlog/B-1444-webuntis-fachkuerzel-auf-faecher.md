---
tags: [typ/story, status/ausformuliert, bereich/hausaufgaben, rolle/supervisor]
aliases: [WebUntis-Fachkürzel]
status: ausformuliert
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

1. **Langname automatisch oder Zuordnung von Hand?** Empfehlung: zuerst automatisch – der Connector holt
   `getSubjects` in derselben Sitzung und gleicht Kürzel *und* Langname ab. Löst die AVS ohne jede Pflege.
2. **Was ist mit „Mathematik“ ↔ „Mathe“?** Empfehlung: das Pugling-Fach umbenennen („Mathematik“) statt einer
   Alias-Tabelle – ein Fach, eine Schreibweise. Alternative: Aliasliste je Fach, kostet Migration und UI.
3. **Wo lebte eine Zuordnung von Hand, falls doch nötig?** Am Schulzugang (je Kind/Schule, Kürzel → Fach-Id)
   oder global am Fach? Empfehlung: zurückstellen, bis Punkt 1+2 gebaut sind und noch etwas übrig bleibt.
4. **Bestandsdaten nachziehen?** Die zwei AVS-Aufgaben vom 2026-12-02 („D:“, „L:“) haben kein Fach.
   Empfehlung: nicht nachziehen – sie sind morgen erledigt, eine Datenmigration dafür lohnt nicht.
5. **Kosten eines zusätzlichen RPC-Aufrufs je Import**: `getSubjects` liefert am Alten Gymnasium 841
   Einträge. Empfehlung: in Kauf nehmen (ein Aufruf je Kind und Tag), nicht zwischenspeichern.

## Akzeptanzkriterien (Entwurf)

1. Eine AVS-Aufgabe mit Lesson-Fach „L“ hängt nach dem Import am Pugling-Fach Latein, ohne Präfix im Text.
2. Eine Aufgabe, deren Fach weder als Kürzel noch als Langname ein Pugling-Fach trifft (Kunst), bleibt ohne
   Fach und trägt den Langnamen (nicht das Kürzel) als Präfix.
3. Friedrichs „Mathematik“ trifft das Mathe-Fach (Weg nach Entscheidung zu Punkt 2).
4. Schlägt `getSubjects` fehl, läuft der Import wie heute weiter (Rohname, ggf. Präfix) – kein Abbruch.
5. Die Live-Liste `GET …/school-homework` zeigt dieselbe Zuordnung wie der Import (`SubjectId`).

## Verlauf

- **2026-12-02** — angelegt nach dem ersten echten Import (Theodor: „D:“, „L:“ ohne Fach; Friedrich:
  Englisch/Französisch zugeordnet, „Kunst:“ ohne Fach).
- **2026-12-02** — ausformuliert: Abgleich ist exakter Namensvergleich, `getSubjects` (vom Connector nicht
  gerufen) liefert an der AVS die Langnamen; zusätzlich trifft „Mathematik“ das Fach „Mathe“ nicht.
