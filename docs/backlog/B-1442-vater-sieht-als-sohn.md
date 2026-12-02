---
tags: [typ/story, status/ausformuliert, bereich/training, rolle/supervisor, rolle/student]
aliases: [Als Sohn ansehen, Sohn-Vorschau, Probelauf aus Sohn-Sicht]
status: ausformuliert
prio: P2
art: Wunsch
groesse: ""
wo: ""
migration: ""
vertragsbruch: ""
quelle: "Wunsch des Vaters im Gespräch, 2026-12-02"
grund: ""
ersetzt_durch: []
wartet_auf: ""
---

# B-1442 · Der Vater sieht die Übungen seines Sohnes aus dessen Sicht und spielt sie folgenlos durch

Der Vater will sehen, welche Übungen sein Sohn hat und wie sie aufgebaut sind, und sie so durchspielen, wie der Sohn sie
spielt – ohne dass dem Sohn dabei Münzen gutgeschrieben werden. Heute darf der Supervisor die Spiel-Endpunkte des Kindes
zwar mitspielen (Vorschau/Nachtrag), aber das wirkt **echt**: B-433 belegt, dass eine Vater-Runde schon `IntroducedAt`
setzt. Die Recherche unten zeigt: eine Übungsrunde des Vaters bucht dem Kind heute sogar Münzen, Leitner-Stufen und
Zielpunkte.

## User Story

Als **Supervisor** eines Kindes möchte ich mit einem Klick die Sohn-Oberfläche meines Kindes öffnen, so wie es sie heute
sieht, und seine Übungen und Tests genauso durchspielen wie das Kind, **damit** ich verstehe, welche Übungen es hat und wie
sie aufgebaut sind. Dabei soll sich an seinen Münzen, seinem Lernstand, seiner Pflicht und seiner Serie **nichts** ändern.

## Vorgaben des Vaters (2026-12-02)

Im Gespräch vorgelegt und vom Vater ohne Abweichung übernommen. Sie sind der Rohstoff für die Grill-Runde. Gegen den Code
geprüft sind sie noch nicht, darum stehen sie hier und noch nicht unter `## Entscheidungen`:

1. **Reiner Probelauf ohne jede Spur beim Sohn**, nicht nur ohne Münzen: keine Leitner-Stufe, kein Lernstand, keine
   Kennenlernkarte „gesehen“, keine erfüllte Pflicht (der Malus bliebe sonst aus), keine Serie, kein verbrauchter
   Testversuch, keine Gems, Truhen, Missionen oder Auszeichnungen.
2. **Stand von heute aus seiner Sicht:** dieselbe Fahrplan-Stufe, dieselben fälligen Karten und dieselben neuen Wörter,
   die der Sohn heute sähe. Eine freie Wahl von Tag oder Stufe gehört nicht dazu.
3. **Einstieg über einen Button „Als ‹Name› ansehen“ in der Vater-Oberfläche.** Er öffnet die echte Sohn-Oberfläche mit
   einem deutlichen Banner „Vorschau – zählt nicht“. Die PIN des Sohnes braucht es nicht, und es ist **kein** echter
   Login als Sohn: der Server muss den Vater vom Sohn unterscheiden können.
4. **Ganze Sohn-Oberfläche lesbar**, also auch Shop, Wallet, Skins und Lernstand. Schreibendes außerhalb des Spielens
   (kaufen, einlösen, Skins wählen) ist gesperrt.
5. **Jeder Supervisor des Kindes** darf das, also Vater, Mutter oder Oma über ihren `SupervisorLink`. Ein Lehrer-Konto,
   das nur Creator ist, darf es nicht.
6. **Der bestehende Nachtrag bleibt unverändert.** Der Supervisor-Nachtrag, der für das Kind zählt, bleibt, wie er ist.
   Die Vorschau kommt als eigener, nebenwirkungsfreier Modus daneben.

## Ist-Stand am Code

Stand `turmspiel-gdscript` 42efd460, geprüft am 2026-12-02.

**Der Supervisor darf die Spiel-Endpunkte schon mitspielen, und das wirkt echt.** Die Spiel-Controller tragen nur
`[Authorize]` und trennen inline (`Controllers/Student/PositionPracticeController.cs:22`, `PositionTestsController.cs:23`).
Der Zugriff läuft über `AuthAccess.OwnsPlanAsync`, das Supervisor und Student OR-verknüpft
(`backend/Pugling.Api/Auth/AuthAccess.cs:103-109`). Die Kommentare nennen das „preview/catch-up“
(`PositionPracticeController.cs:103`). Fachlich ist es aber der **Nachtrag**, und eine „Vorschau“ ohne Folgen gibt es auf
diesem Weg nicht:

| Was eine **Übungsrunde** des Supervisors heute bucht | Beleg |
| --- | --- |
| Münzen und Gems des Kindes (`ChildPointsEntries` auf `plan.ChildId`) | `PositionPracticeController.cs:799`, `:827`, `:925` |
| Neue-Wort-Bonus als bezahlt markiert (`NewBonusPaidAt`) | `PositionPracticeController.cs:786`, `:926` |
| Leitner-Kasten und Fälligkeit (`ApplyReview`) | `PositionPracticeController.cs:790`, `:818` |
| Plan-übergreifender Lernstand je Vokabel (`ItemProgress`), laut Kommentar bewusst als Nachtrag (B-542) | `PositionPracticeController.cs:684-689`, `:764`, `:941`, `:956` |
| Zielpunkte, Missionen und Tagesbox am Rundenende (`payable` ist für den Supervisor immer wahr) | `PositionPracticeController.cs:998`, `:1006-1010` |

Abgeschirmt ist in der Übungsrunde nur `IntroducedAt` (B-433, `PositionPracticeController.cs:690`, `:911`) samt
Einprägen (`:920`, `:931`) und Förderrunde (`:836`).

**Ein Test des Supervisors ist schon weitgehend folgenlos.** Der Versuch trägt `BySupervisor`
(`PositionTestsController.cs:200`, Modell `Models/StudyPlanEntities.cs:218`). Er zählt nicht als Versuch des Kindes, nicht
fürs Ziel und nicht für Streichung oder Planer (`Services/Shared/PositionPlayService.cs:127`,
`PositionProgressService.cs:212`, `DailyTaskStrikeService.cs:97`, `DailyPlanner.cs:255`). Er führt auch keine Wörter ein
(`PositionTestsController.cs:220`). Ausnahme: `Submit` schreibt den plan-übergreifenden Lernstand trotzdem
(`PositionTestsController.cs:479`) und stößt die Auswertungen an (`:510-515`). Die Auswertungen ignorieren
Supervisor-Versuche, sie laufen also leer. Die Stufe kann der Supervisor frei wählen (`:164`); ohne Wahl gilt die Stufe des
Kindes für den Tag.

**Die übrige Sohn-Oberfläche ist für den Supervisor gesperrt.** Drei Arten von Sperren gibt es:

- Student-only per Attribut: `student/me/*` mit Wallet, Shop, Skins, Lob und Sparziel (`Controllers/Student/MeController.cs`,
  Kauf `:181`, `:365`, Sparziel `:332`), außerdem `student/study-plans`, `me/interests`, `me/subject-levels` und
  `interest-tags`.
- Inline-Sperren für den Supervisor: Tagesbox (`DailyBoxController.cs:36`), Extra-Training (`ExtraTrainingController.cs:45`),
  Mischrunde (`MixedReviewController.cs:42`) und Turmspiel (`TowerGameController.cs:41` ff.).
- Offen, weil sie eine `childId` im Pfad tragen: `children/{childId}/today`, `…/learn`, `…/class-tests`,
  `…/vocabulary-progress` und `…/progress-curve`.

**Das Frontend kennt nur den echten Sohn.** `SohnApp` zeigt das Login, sobald `session.role !== "Student"` ist
(`frontend/src/sohn/SohnApp.tsx:76`). Die Shell hängt an `session.id`, und alle Wallet- und Shop-Aufrufe gehen auf
`student/me/*` (`frontend/src/lib/api.ts:882-995`). Es gibt eine Sitzung je Browser, die Weiche in `App.tsx:26` routet nach
Rolle.

**Ein folgenloses Probespielen gibt es nur für den Creator und ohne Kind.** `creator/exercises/{id}/preview` und `…/check`
(`Controllers/Creator/ExercisePreviewController.cs:22`, `:46`, `:64`; Frontend `vater/ExercisePreviewModal.tsx`) spielen
eine Katalog-Übung ohne Plan, Position, Stufe des Tages oder Leitner-Stand. Das zeigt nicht das, was das Kind sieht.

## Die echte Lücke

1. **Ein Modus „zählt nicht“ für Übungsrunden.** Eine Supervisor-Übungsrunde ist heute ein Nachtrag mit allen Buchungen.
   Es fehlt ein Merkmal am Lauf, das Münzen, Gems, Leitner, `ItemProgress`, `NewBonusPaidAt` und die Auswertungen am
   Rundenende unterdrückt. Für Tests fehlt nur, dass der Vorschau-Versuch auch `ItemProgress` nicht schreibt.
2. **Leserechte des Supervisors auf die Sohn-Oberfläche** (`me/*`, `study-plans`, Bonusbereich) für **ein** bestimmtes
   Kind, ohne die Kaufpfade zu öffnen.
3. **Eine Sohn-Shell im Vorschaumodus** mit Banner und Ausgang zurück zum Vater, ohne dass die Vater-Sitzung verloren geht.
4. **Kein Tor**, das verhindert, dass ein künftiger Schreibpfad die Vorschau vergisst. Die Anti-Cheat-Zweige hängen heute
   an `IsStudent()`; jeder neue Zweig ist eine Stelle, an der die Vorschau wieder bucht.

## Offene Punkte

1. **Wie erkennt der Server die Vorschau?**
   - a) **Vorschau-Token:** Der Supervisor tauscht sein Token gegen ein kurzlebiges Token für das Kind, mit Rolle
     `Student`, `cid` des Kindes und einem Claim wie `pvw` mit seiner `aid`. Die Sohn-Oberfläche läuft dann unverändert,
     und alle Anti-Cheat-Regeln des Kindes gelten auch für den Vater (Plan aktiv, Stufe des Tages, Versuchsgrenze).
   - b) **Flag am Spielstart** (`preview: true` im Start-DTO, nur für den Supervisor). Dann bräuchte jeder `me/*`-Endpunkt
     eine Kind-Variante, und das Frontend eine zweite Datenquelle.

   *Empfehlung:* a). Vorgabe 2 verlangt „genau wie der Sohn“, und das liefert nur die Rolle `Student` samt ihren Regeln.
   Der Preis ist Punkt 2.
2. **Wie wird verhindert, dass unter einem Vorschau-Token etwas gebucht wird?** *Empfehlung:* zwei Schichten.
   - Ein zentraler Filter lehnt unter `pvw` jeden schreibenden Aufruf ab, außer einer kurzen, benannten Liste von
     Spiel-Endpunkten (Übung starten, Karten, Review, Ende, Test starten, Antwort, Abgabe, Heartbeat).
   - Diese Endpunkte markieren den Lauf als Vorschau und buchen dann nichts.
   - Ein `ConventionGuardTests`-Tor prüft, dass jede schreibende Action unter `student/` entweder auf der Liste steht oder
     abgewiesen wird.
3. **Wie wird eine Vorschau-Runde gespeichert?** Die Spielzustände (Cursor, Reihenfolge) brauchen eine Zeile.
   *Empfehlung:* ein Flag `Preview` an `PracticeSession` und `TestAttempt` (Migration). Beim Test ist es neben
   `BySupervisor` nötig, weil `BySupervisor` heute für den Nachtrag-Test steht und dort `ItemProgress` schreiben soll. Alle
   Leser, die heute schon `!BySupervisor` filtern, filtern auch `!Preview`. Die Leser von `PracticeSession` sind dabei zu
   inventarisieren (Planer, Streichung, Tagesauswertung, Dashboard), denn dort gibt es noch kein solches Filter.
4. **Was sieht der Vater bei einer Antwort, die Münzen brächte?** *Empfehlung:* dieselbe Rückmeldung wie das Kind
   („+10 🪙“), aber mit dem Zusatz „zählt nicht“. Er will sehen, was sein Sohn sieht. Dafür rechnet der Server die Punkte
   wie gewohnt und lässt nur das Buchen weg.
5. **Was gilt für den Bonusbereich** (Mischrunde, Extra-Training, Turmspiel, Tagesbox)? *Empfehlung:* sichtbar, aber nicht
   spielbar, mit dem Hinweis „in der Vorschau nicht verfügbar“. Diese Wege haben je eigene Buchungen; sie folgenlos zu
   machen, wäre eine eigene Story.
6. **Wie lange gilt das Vorschau-Token, und wie kommt der Vater zurück?** *Empfehlung:* eine Stunde Laufzeit, ohne
   Refresh. Das Token liegt in einem eigenen Speicherplatz neben der Vater-Sitzung, die dabei erhalten bleibt. Ein Knopf
   „Vorschau beenden“ im Banner führt zurück nach `/vater`.
7. **Soll der Vorschau-Start protokolliert werden?** Er wäre etwa im Log mit `aid` des Supervisors und `cid` des Kindes
   sichtbar. *Empfehlung:* ja, nur ein Log-Eintrag, keine Tabelle. Bei mehreren Supervisoren je Kind lässt sich so
   nachvollziehen, wer hineingeschaut hat.

## Akzeptanzkriterien (Entwurf)

1. In der Vater-Oberfläche steht je betreutem Kind ein Knopf „Als ‹Name› ansehen“. Er öffnet `/sohn` mit dem Banner
   „Vorschau – zählt nicht“ und braucht keine PIN des Kindes.
2. Ein Supervisor ohne `SupervisorLink` zum Kind und ein Konto, das nur Creator ist, bekommen kein Vorschau-Token (`403`).
3. Startseite, Positionen, Stufen und fällige Karten in der Vorschau entsprechen dem, was das Kind am selben Tag sähe.
   Ein Integrationstest vergleicht `today` und die ausgelieferten Karten von Kind und Vorschau.
4. Eine Vorschau-Übungsrunde und ein Vorschau-Test bis zum Ende, mit richtigen und falschen Antworten, ändern nichts beim
   Kind. Der Integrationstest prüft dafür vorher und nachher: `ChildPointsEntries`, Wallet, `PositionItemProgress` (Kasten,
   `DueOn`, `IntroducedAt`, `NewBonusPaidAt`), `ItemProgress`, Zielstatus der Position, Serie, Testversuche des Kindes,
   Missionen, Auszeichnungen und Tagesbox.
5. Die Rückmeldung in der Vorschau zeigt die Punkte, die das Kind bekommen hätte, mit dem Zusatz „zählt nicht“.
6. Unter einem Vorschau-Token werden Kauf, Skin-Kauf, Skin-Wahl, Sparziel, Interessen, Lob „gesehen“ und Bonusbereich mit
   `403` abgelehnt. Die Oberfläche zeigt sie gesperrt statt mit einem Fehler.
7. Ein Tor in `ConventionGuardTests` wird rot, wenn eine neue schreibende Action unter `student/` weder auf der
   Vorschau-Liste steht noch abgewiesen wird.
8. Der bestehende Supervisor-Nachtrag (Übung und Test mit dem eigenen Token) bucht unverändert. Die vorhandenen Tests dazu
   bleiben grün.
9. „Vorschau beenden“ führt zurück nach `/vater`, und die Vater-Sitzung ist noch angemeldet.

## Verlauf

- **2026-12-02** — angelegt (Quelle: Wunsch des Vaters im Gespräch; sechs Vorgaben vom Vater übernommen). Id
  B-1442 statt der nächsten freien auf diesem Branch (B-1304), weil andere Branches bis B-1441 vergeben haben.
- **2026-12-02** — ausformuliert: Supervisor-Übungsrunde bucht heute Münzen/Leitner/Ziele (Nachtrag), Test ist bis auf `ItemProgress` schon abgeschirmt, `me/*` und Bonusbereich sind für den Supervisor gesperrt; sieben offene Punkte mit Empfehlung.
