# Plan: Stundenplan steuert die Tagesvorbereitung

Stand 2026-12-03. Entwurf aus dem Chat mit dem Vater. Noch nicht als Stories angelegt; die neuen Ids
bekommen sie beim Anlegen. Jeder Ist-Stand unten ist gegen den Code oder den Backlog geprüft, Lücken sind
als solche benannt.

## Ziel

Am Abend vor einem Schultag weiß Pugling, welches Fach morgen dran ist, welches Thema dort behandelt wird,
ob die Hausaufgabe dafür erledigt ist, und stellt die passenden Übungen bereit. Die Klassenarbeit hat immer
Vorrang: ihr Stoff ist vollständig im Plan, und der Tagesplan unterbricht ihn nie.

## Priorität

1. **Klassenarbeit.** Ihr Vorbereitungs-Bündel gilt vor allem anderen und wird nie durch Tagesübungen
   verdrängt.
2. **Hausaufgabe erledigt?** Offene Hausaufgaben sind der Vorbereitung für den Schultag vorgelagert.
3. **Stoff des nächsten Schultags** wird vorbereitet.
4. Alles Übrige (Bonus, Kür, Förderung) füllt den Tag, ohne die drei oberen Punkte zu verdrängen.

## Bestand (belegt)

| Thema | Stand | Beleg |
| --- | --- | --- |
| WebUntis-Hausaufgaben lesen | abgenommen (B-654, B-655) | `WebUntisConnector.cs` ruft `homeworks/lessons` ab |
| Hausaufgaben-Import täglich 14 Uhr | in-arbeit (B-1260); echte DB hat noch keinen Schulzugang | B-1260 Verlauf |
| Stundenplan manuell pflegen | vorhanden | `TimetableEntities.cs`, `TimetableController.cs` |
| Stundenplan fließt in die Tagesmission | vorhanden, nur als Gewichtung | `DailyPlanRules.cs:200` „Fach laut Stundenplan heute oder morgen“ |
| Klassenarbeit-Vorbereitungs-Pflicht (Bündel, Fenster, Malus, Deckel) | abgenommen (B-752, B-758, B-750, B-751) | Verlauf B-752 |
| Hausaufgaben-Abgabe und Abnahme mit Malus | abgenommen (B-760), Malus bei Pause entfällt (B-1023) | Verlauf |
| Tagesplaner aus Auswertung und Stundenplan | B-644 verworfen, geteilt in B-730…B-739; B-733, B-734, B-1036, B-1037, B-1038, B-1203 abgenommen | B-644 Verlauf |

## Lücken

- **Stundenplan aus WebUntis:** Der Connector liest nur die Hausaufgaben. Ein Abruf des Stundenplans fehlt.
  Ein Zugriff auf den Stundenplan ist im Code nicht gefunden.
- **Stundenplan aus Datei („Disk“):** Ein Import aus einer Datei ist im Code nicht gefunden. Gepflegt wird
  der Plan nur von Hand.
- **Thema je Schulstunde:** Ein Feld für das Thema einer Stunde ist im Code nicht gefunden. Ob WebUntis das
  Thema liefert, ist nicht geprüft; das muss an einer echten Antwort nachgesehen werden.
- **Tagesvorschau „morgen“:** nicht vorhanden. Der Stundenplan wirkt nur über die Gewichtung der Mission.
- **Hausaufgaben-Check vor Schulbeginn:** B-760 bestraft eine offene Pflicht, sorgt aber nicht dafür, dass
  der Stoff der Stunde vorbereitet wird.
- **Vorrang der Klassenarbeit gegenüber Tagesübungen:** nicht als Regel festgeschrieben. B-1034 („Klassenarbeit
  ohne Übungen und der Planer“) ist verworfen; die Begründung lautet „Kein Druck ohne Stoff (Option 1)“.
- **Veraltete Sperren im Backlog:** B-618, B-619, B-621 und B-622 warten auf „B-644 gegrillt“. B-644 ist
  verworfen, die Sperre gilt nicht mehr und muss neu entschieden werden. B-656 wartet auf B-654, das
  abgenommen ist.

## Sprint-Vorschlag

Die Reihenfolge folgt der Priorität. Jeder Schritt hängt nur an den davor stehenden.

### Schritt 1: Quellen (Stundenplan und Thema)

- **N1 Stundenplan aus WebUntis lesen.** Der Connector bekommt einen Abruf des Stundenplans neben den
  Hausaufgaben. Wo: backend. Migration: ja, wenn die Einträge gespeichert werden. Vertrag: additiv.
  Test: Connector-Test gegen eine Fixture-Antwort, E2E über `/smoke-test`.
- **N2 Stundenplan aus Datei importieren** (Fallback, wenn kein Zugang). Wo: beides. Format nach Entscheidung
  (siehe Fragen). Test: Parser-Test mit Beispieldatei.
- **B-1260 abschließen.** Der Vater richtet den Schulzugang ein. Das ist der einzige Schritt, den nur der
  Vater tun kann.

### Schritt 2: Tagesvorschau

- **N3 Tagesvorschau „morgen“.** Je Kind: Welche Stunden hat es morgen, welches Fach, welches Thema? Das
  Thema stammt aus dem WebUntis-Eintrag, sonst aus der zugeordneten Unit des Fachs. Wo: beides. Ausgabe
  an Vater und Kind.
- **N4 Hausaufgaben-Check vor Schulbeginn.** Ist die Hausaufgabe des Fachs erledigt? Wenn nicht, kommt
  eine Vorab-Übung zum Stoff in den Tagesplan. Der Malus bleibt der bestehende aus B-760, es gibt keine
  zweite Strafe. Wo: backend.
- **B-656 Übung aus Hausaufgabe (Sperre aufheben).** Der KI-Creator erzeugt die Übung zum Thema. Wo: backend.

### Schritt 3: Klassenarbeit-Vorrang

- **N5 Vorrang-Regel im Planer.** Die Bündel-Übungen der Klassenarbeit stehen vor der Tagesvorbereitung.
  Die Tagesübungen füllen nur, was übrig bleibt. Test: ein Fall, in dem das Tageskontingent voll ist und
  das Bündel trotzdem vollständig im Plan steht.
- **B-621 Obergrenze je Tag neu entscheiden.** Die Sperre durch B-644 ist aufgehoben. Der Vater entscheidet,
  ob die Stundenplan-Pflicht bleibt oder nur als Vorschlag erscheint.

### Schritt 4: Oberfläche

- **B-622 Stundenplan-Pflicht im Vater-Web und in der Sohn-App.** Erst nach Schritt 3, sonst zeigt die
  Oberfläche eine Regel, die der Planer noch nicht trägt. Wo: frontend.

## Fragen an den Vater (mit Empfehlung)

1. **Quelle des Stundenplans:** WebUntis, wenn der Zugang steht, sonst Datei-Import. *Empfehlung: beides,
   WebUntis zuerst.*
2. **Woher das Thema der Stunde kommt:** WebUntis-Eintrag, sonst die Unit des Fachs von Hand. *Empfehlung:
   WebUntis-Eintrag, Fallback Unit.*
3. **Klassenarbeit gegen Tagesübung:** *Empfehlung: Klassenarbeit gewinnt immer; die Tagesübung wird
   gekürzt, nicht die Arbeit.*
4. **Unerledigte Hausaufgabe:** *Empfehlung: nur der bestehende Malus und eine Vorab-Übung, keine zweite
   Strafe.*
5. **Stundenplan-Pflicht:** Bleibt sie eine Pflicht mit Malus (B-621), oder wird sie ein Vorschlag?
   *Empfehlung: Vorschlag, bis die Tagesvorschau (N3) zwei Wochen lang ohne Fehler läuft.*

## Nicht Teil dieses Plans

- Foto-Nachweis der Hausaufgabe (B-761 bis B-763): eigener Strang mit Löschfrist, nicht vor N4.
- Plan aus einer ganzen Unit (B-580): wartet auf die Entscheidung, ob es das Leitbild noch gibt.
- Bonusaufgabe (B-1205): wartet auf eine Vorschlagsregel des Vaters.
