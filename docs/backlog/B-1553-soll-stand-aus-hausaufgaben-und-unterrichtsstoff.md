---
tags: [typ/story, status/verworfen, bereich/lernen, bereich/auswertung, rolle/supervisor]
aliases: [Soll-Stand, 100-Prozent-Basis, Stoff aus Hausaufgaben, Beherrschung gegen Unterrichtsstoff]
status: verworfen
prio: P2
art: Wunsch
groesse: ""
wo: ""
migration: ""
vertragsbruch: ""
quelle: Wunsch des Vaters, 2026-12-06 (Auswertung von Friedrich, 92 % Beherrschung bei 1,7 Wörtern je Lerntag)
unverifiziert: false
grund: geteilt
ersetzt_durch: [B-3100, B-3101, B-3102]
---

# B-1553 · Der Stand zum Soll: die 100-%-Basis aus dem Unterrichtsstoff ermitteln, den die Hausaufgaben verraten

Die Auswertung zeigt heute eine **Trefferquote** (richtige / alle Antworten im Zeitfenster) und die gefestigten
Wörter je Lerntag. Beides misst, was das Kind **geübt** hat – nicht, was es **können müsste**. Wer drei Wörter
perfekt übt, steht bei 100 %, obwohl hundert verlangt waren.

Gewünscht ist ein **Stand zum Soll**: Die **Hausaufgaben (und was sie über das Kapitel verraten) bestimmen den
Unterrichtsstoff**, den das Kind beherrschen müsste – das ist die **100-%-Basis**. Die Beherrschung ist dann der
Anteil dieses Stoffs, den das Kind sicher kann. Hundert Wörter Soll, alle zu 100 % gekonnt → 100 %.

**Nicht gemeint:** ob die Hausaufgabe erledigt wurde. Das ist B-762/B-1260 (Haken, Abgabe, Malus) und bleibt dort.
Hier dienen die Hausaufgaben **nur als Quelle des Stoffs**.

## Leitgedanke (Vater bestätigt, 2026-12-06)

Zwei Größen, getrennt gehalten:

- **Soll – was er wissen müsste:** aus dem Unterrichtsstoff und den Büchern der App (Unit mit Wortliste und Übungen),
  begrenzt durch das, was Hausaufgaben und Klassenarbeit über den bisherigen Stoff verraten. Eine **Näherung**, keine
  Wahrheit – darum ist die Zuordnung sichtbar und vom Vater bestätigt.
- **Ist – was er tatsächlich weiß:** je Wort bekannt (Box, Trefferquote, sicher ja/nein); daran ist nichts zu schätzen.

**Stand zum Soll = sichere Wörter ÷ Wörter des Stoffs.** Die Trefferquote misst nur den geübten Teil des Ist und bleibt
daneben als eigene Zahl stehen (Anzeige seit 2026-12-06 so beschriftet).

Wo die Näherung trägt oder bricht: sie bricht im **Soll** (falsch zugeordnete Unit oder Bereich verfälscht den Nenner);
sie fehlt bei **Büchern ohne erfasste Wortliste** und bei **Nicht-Vokabel-Fächern** (kein Wort-Soll). Dort steht „kein
Soll bekannt“ – nie 0 % und nie 100 %.

## Ist-Stand am Code (2026-12-06, gelesen)

- Ein `Homework` trägt nur `Text` (Freitext), `SubjectId?` und `DueOn` ([HomeworkEntities.cs](../../backend/Pugling.Api/Models/HomeworkEntities.cs)).
  **Es gibt keine Verbindung zu Unit, Übung oder Wörtern** – der Text ist nicht ausgewertet.
- Ein Soll gibt es heute nur über die **Klassenarbeit**: `ClassTestReadinessService` zählt, wie viele der Wörter ihres
  Bündels sicher sind (ungeübte zählen als nicht sicher). Ohne Klassenarbeit gibt es kein Soll.
- Die Auswertung (`DailyEvaluationService.Window`, `VaterAuswertung.tsx`) zeigt seit 2026-12-06 „Stand zum Soll“
  ausschließlich aus diesen Klassenarbeiten; Spalten heißen „Trefferquote“ und „Gefestigt je Lerntag“.
- Das Kind kennt sein Buch und die laufende Unit (`Textbook.SeriesId`/`CurrentUnitId`); eine `SeriesUnit` trägt Wortliste
  und Übungen. Das ist der naheliegende Anker für „der Stoff“.

## Offene Punkte (zu grillen)

1. **Wie wird aus Hausaufgaben-Text der Stoff?** Der Text verrät **Kapitel/Unit und Umfang**, etwa „Kapitel 3,
   Vokabeln 1 bis 5“ oder „Unit 2, S. 45“ (Vater, 2026-12-06). Der Stoff ist also nicht nur eine ganze Unit, sondern
   oft ein **Ausschnitt** (Wörter 1–5 einer Unit, eine Seite). Optionen: (a) Regeln: „Kapitel/Unit n“, „Vokabeln a bis
   b“, Seitenzahlen auf `SeriesUnit` und die Wortreihenfolge abbilden; (b) der KI-Creator liest den Text und schlägt
   Unit und Bereich vor; (c) der Vater ordnet von Hand zu. Empfehlung zum Grillen: (a)/(b) liefern einen **Vorschlag**,
   den der Vater sieht und bestätigt (c) – nie eine stille Zuordnung, weil ein falsch gelesenes „1 bis 5“ das Soll
   verfälscht.
   - Zu klären: Meint „Vokabeln 1 bis 5“ die **Wortnummern** der Unit-Liste oder **Nummern der Übungen/Aufgaben** im
     Buch? Das Buch nummeriert nicht überall gleich; die App kennt je Unit nur die Reihenfolge der Wörter
     (`ExerciseItem`-Position). Eine Nummer ohne Anker in der Wortliste kann nicht gezählt werden.
   - Der Text hat unterschiedliche Quellen (Freitext des Vaters, WebUntis-Import, Foto): die Erkennung muss mit allen
     umgehen oder bei Unklarheit nachfragen, statt zu raten.
2. **Was ist „der Stoff bis heute“?** Alle Wörter der Units, die in den Hausaufgaben bisher vorkamen (wächst mit dem
   Schuljahr)? Oder nur die laufende Unit? Und zählt eine Klassenarbeit als Obergrenze, wenn sie den Stoff nennt?
3. **Wann ist ein Wort „sicher“?** Gleiche Schwelle wie die Bereitschaft (`WeakBelowPercent`) oder die Notenstufe
   (B-742)? Zwei Messungen derselben Sache dürfen nicht auseinanderlaufen.
4. **Wo steht der Wert?** In der Auswertung je Fach, im Heute-Blick je Kind – und als Ersatz für die jetzt nur
   umbenannte „Beherrschung“? Das Tempo (Wörter je Lerntag) braucht dagegen ein **Ziel je Tag** (Rest-Soll ÷ Tage bis
   zur nächsten Klassenarbeit), sonst bleibt „1,7“ ohne Maßstab.
5. **Nicht-Vokabel-Fächer** (Mathe): es gibt kein Wort-Soll; was ist dort der Stoff? Erst klären, ob der Wunsch auf
   Vokabelfächer begrenzt ist (Empfehlung: ja, wie die Bereitschaft heute).
6. **Rückwirkend?** Vorhandene Hausaufgaben (auch aus dem WebUntis-Import) bekämen eine Zuordnung nachträglich.

## Akzeptanzkriterien (Entwurf)

1. Aus „Kapitel 3, Vokabeln 1 bis 5“ erkennt die App Unit und Wortbereich und schlägt sie vor; der Vater kann die
   Zuordnung bestätigen, ändern oder von Hand setzen (Unit, ganz oder Bereich). Sie ist sichtbar, nie still.
2. Die Auswertung zeigt je Fach den **Stand zum Soll** = sichere Wörter ÷ Wörter des bisherigen Stoffs, mit Zähler und
   Nenner („31 von 100 Wörtern“), nicht nur einem Prozentwert.
3. Ein Kind, das nur wenige Wörter übt, sie aber perfekt kann, steht **niedrig** (Gegenprobe zum heutigen Fehler).
4. Ein Fach ohne zugeordneten Stoff zeigt „kein Soll bekannt“, nie 0 % und nie 100 %.
5. Das Tempo wird gegen ein Tagesziel gestellt, das aus dem Rest-Soll und der Zeit bis zur Klassenarbeit folgt.

## Entscheidungen

1. **Geteilt in drei Stories** nach der Abhängigkeit: Zuordnung ([B-3100](B-3100-hausaufgabe-stoff-zuordnung.md)), Stand zum Soll ([B-3101](B-3101-stand-zum-soll-auswertung.md)), Tagesziel ([B-3102](B-3102-tagesziel-tempo-aus-rest-soll.md)). Die Offenen Punkte 1–6 sind dort entschieden: 1 → B-3100 E1–E4, 2 und 3 und 4 → B-3101 E1–E3, 5 → B-3100 E5, 6 → B-3100 E4; das Tempo-Tagesziel aus Punkt 4 → B-3102.

## Verlauf (Nachtlauf)

- **2026-12-14** — Nachtlauf 2/B ([Protokoll](../pm-sitzung-2026-12-14-b2.md)), Freigabe des Nutzers (Autonomer Modus) 2026-12-14, Entscheidung nach Empfehlung des Agenten: zu groß, geteilt und gegrillt (siehe Entscheidung 1); nicht gebaut.
