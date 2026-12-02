---
tags: [typ/story, status/abgenommen, bereich/training, rolle/supervisor, rolle/student]
aliases: [Als Sohn ansehen, Sohn-Vorschau, Probelauf aus Sohn-Sicht, Ansicht als Kind]
status: abgenommen
prio: P2
art: Wunsch
groesse: L
wo: beides
migration: ja
vertragsbruch: nein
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

Alle sieben in der Grill-Runde vom 2026-12-02 entschieden, siehe Entscheidung 1–7.

1. ~~Wie erkennt der Server die Vorschau? Vorschau-Token oder Flag am Spielstart.~~ → Entscheidung 1
2. ~~Wie wird verhindert, dass unter einem Vorschau-Token etwas gebucht wird?~~ → Entscheidung 2
3. ~~Wie wird eine Vorschau-Runde gespeichert?~~ → Entscheidung 3
4. ~~Was sieht der Vater bei einer Antwort, die Münzen brächte?~~ → Entscheidung 4
5. ~~Was gilt für den Bonusbereich?~~ → Entscheidung 5
6. ~~Wie lange gilt das Vorschau-Token, und wie kommt der Vater zurück?~~ → Entscheidung 6
7. ~~Soll der Vorschau-Start protokolliert werden?~~ → Entscheidung 7

## Entscheidungen

Begriff: Der Modus heißt **„Ansicht als Kind“**, im Vertrag und im Code `impersonation`. „Vorschau“/`preview` ist
schon doppelt belegt: durch den Creator-Probelauf (`ExercisePreview`) und durch die Kommentare am Supervisor-Nachtrag
(„preview/catch-up“). Ein dritter Sinn hätte das Wort unbrauchbar gemacht.

1. **Ein Ansicht-als-Kind-Token statt eines Flags am Spielstart.** Ein Supervisor tauscht sein Token gegen ein
   kurzlebiges JWT mit der Rolle `Student`, dem `cid` des Kindes und einem Claim `imp` mit seiner `aid`. Ausgestellt
   wird es nur bei `SupervisorLink` zum Kind, nicht an ein Konto, das nur Creator ist. Begründung: Nur so laufen die
   Sohn-Oberfläche und alle Anti-Cheat-Regeln des Kindes unverändert (aktiver Plan, Stufe des Tages, kein fremder Tag,
   keine freie Stufenwahl, Versuchsgrenze), und der Vater sieht „heute aus seiner Sicht“ (Vorgabe 2). Kosten: Jede
   Prüfung auf `IsStudent()` hält den Vater für das Kind. Darum ist Entscheidung 2 Pflicht und kein Zusatz. Dazu kommt
   ein neuer Endpunkt zum Ausstellen und ein neuer Claim im Token.
2. **Zentraler Filter mit Freigabeliste, folgenlose Spielwege, ein Tor.** Unter `imp` lehnt ein zentraler Filter jeden
   schreibenden Aufruf der **ganzen** API mit `403` ab. Ausgenommen ist eine benannte Liste der Spiel-Endpunkte von Übung
   und Test: Start, Karten, leichter, Review, Heartbeat, gezeigt, Ende, Test-Start, Antwort, Abgabe. Diese Endpunkte
   buchen unter `imp` nichts. Ein Tor in `ConventionGuardTests` wird rot, wenn ein Eintrag der Liste den Fall nicht
   nachweislich behandelt oder einen Endpunkt nennt, den es nicht mehr gibt. Begründung: Mit der Rolle `Student` kommt
   das Token auch an `remarks/…` und an jeden Endpunkt, der nur `[Authorize]` trägt. Mit einer Freigabeliste ist ein
   neuer Endpunkt zu, bis ihn jemand bewusst öffnet. Kosten: Jeder neue Spielweg ist in der Ansicht als Kind gesperrt,
   bis er auf der Liste steht. Ein Zurückrollen per Transaktion scheidet aus, weil Cursor und Reihenfolge einer Runde
   mehrere Aufrufe überdauern müssen.
3. **Spalte `Impersonated` mit globalem EF-Abfragefilter.** `PracticeSession` und `TestAttempt` bekommen die Spalte
   (Migration, Bestandszeilen `false`). `PuglingDbContext` blendet die Zeilen per `HasQueryFilter` für alle Leser aus.
   Nur die beiden Spiel-Controller laden ihren eigenen Lauf mit `IgnoreQueryFilters`. Begründung: Gelesen werden die
   Tabellen an 7 bzw. 17 Stellen (Pflicht und Ziel, Metriken, Tagesauswertung, Streichung, Planer-Stichtag, Dashboards).
   Ein Filter je Stelle wäre an jeder künftigen Stelle ein Leck. Kosten: eine Migration und ein unsichtbarer Filter, der
   einen Kommentar mit Grund im DbContext braucht. `BySupervisor` bleibt daneben bestehen, denn es steht für den
   Nachtrag-Test, der `ItemProgress` schreiben soll. **Zurückgestellt:** alte Ansicht-als-Kind-Läufe aufräumen. Sie sind
   unsichtbar und klein, ein Aufräumen ist eine eigene kleine Story, wenn es je drückt.
4. **Dieselbe Rückmeldung wie beim Kind, markiert „zählt nicht“.** Der Server bewertet und rechnet die Punkte wie gewohnt
   (Basis, Combo, Speed, Neue-Wort-Bonus) und gibt sie zurück. Er schreibt aber keinen `ChildPointsEntry`, bewegt keinen
   Kasten, setzt weder `IntroducedAt`, `ImprintedAt` noch `NewBonusPaidAt`, schreibt kein `ItemProgress` und stößt am
   Ende keine Auswertung an (Ziel, Missionen, Tagesbox). Begründung: Der Vater will sehen, wie lohnend eine Übung für sein
   Kind ist. Kosten: ein sauberer Schnitt im Review zwischen „bewerten und rechnen“ und „speichern“. Die Punkte werden
   gegen einen Kasten-Stand gerechnet, der nicht gespeichert wird. Combo und Serie *innerhalb* der Runde laufen mit, denn
   sie hängen an der Runde, nicht am Kind.
5. **Bonusbereich sichtbar, aber gesperrt.** Mischrunde, Extra-Training, Turmspiel und Tagesbox zeigen ihre Lesesicht.
   Ihre Startknöpfe sind gesperrt mit „In der Ansicht als Kind nicht verfügbar“; serverseitig erledigt das schon
   Entscheidung 2. Gesperrt sind ebenso Kauf, Skin-Kauf, Skin-Wahl, Sparziel, Interessen und Lob „gesehen“ (Vorgabe 4).
   Begründung: Jeder dieser vier Wege hat eigene Buchungen; das Turmspiel allein hat zehn schreibende Endpunkte. Kosten:
   „Durchspielen wie der Sohn“ gilt im ersten Wurf nur für Pflichtübungen und Tests. Das folgenlose Spielen des
   Bonusbereichs ist die Folge-Story [B-1443](B-1443-ansicht-als-kind-bonusbereich.md).
6. **Eine Stunde, eigener Token-Platz je Tab, „Beenden“ führt zurück.** Das Token gilt eine Stunde ohne Verlängerung und
   liegt im `sessionStorage` des Tabs. Die Vater-Sitzung im bisherigen Speicher bleibt unberührt, und `/sohn` nimmt
   zuerst das Ansicht-als-Kind-Token. Das Banner „Ansicht als ‹Name› – zählt nicht“ hat einen Knopf „Beenden“; er löscht
   das Token und führt zur Kind-Seite in `/vater`. Nach Ablauf landet der Vater mit dem Hinweis „Ansicht als Kind
   beendet“ ebenfalls dort, nicht auf dem Login des Kindes. Begründung: Ein vergessener Tab bleibt nicht tagelang „das
   Kind“, und der Vater muss sich nicht neu anmelden. Kosten: zwei Token-Plätze im Frontend; das zentrale `request` in
   `lib/api.ts` muss wählen.
7. **Ein Log-Eintrag beim Ausstellen, keine Tabelle.** Der Server protokolliert `aid` des Supervisors, `cid` des Kindes
   und die Uhrzeit. Jeder spätere Aufruf ist über den `imp`-Claim ohnehin zuordenbar. Begründung: Bei mehreren
   Supervisoren je Kind bleibt nachvollziehbar, wer hineingeschaut hat. Kosten: praktisch keine. Eine sichtbare Anzeige
   („zuletzt angesehen von …“) bräuchte Tabelle und Vertrag und wird erst gebaut, wenn jemand sie will.
8. **Der Supervisor-Nachtrag bleibt unverändert** (Vorgabe 6). Mit dem eigenen Supervisor-Token gespielt, bucht eine
   Übungsrunde weiter echt. Begründung: Der Nachtrag ist gewollt (B-542). Kosten: Zwei Wege führen in dieselben
   Spiel-Endpunkte. Unterschieden werden sie allein am Token, und die Tests müssen beide Wege festhalten.

## Akzeptanzkriterien

1. Auf der Kind-Seite der Vater-Oberfläche steht je betreutem Kind ein Knopf „Als ‹Name› ansehen“. Er öffnet `/sohn` mit
   dem Banner „Ansicht als ‹Name› – zählt nicht“ und braucht keine PIN des Kindes.
2. Das Ausstellen des Tokens liefert `404` für einen Supervisor ohne `SupervisorLink` zum Kind (wie jeder kindbezogene
   Endpunkt über den `ChildOwnershipFilter`) und `403` für ein Konto, das nur Creator ist, und für ein Kind. Bei Erfolg steht ein Log-Eintrag mit `aid`, `cid` und Uhrzeit.
3. Startseite, Positionen, Stufen und ausgelieferte Karten in der Ansicht als Kind entsprechen dem, was das Kind am selben
   Tag sähe. Ein Integrationstest vergleicht `today` und die Karten einer Übungsrunde beider Tokens. Unter `imp` gelten
   die Anti-Cheat-Regeln des Kindes: kein fremder Tag, keine Stufenwahl, kein inaktiver Plan.
4. Eine Übungsrunde und ein Test bis zum Ende, mit richtigen und falschen Antworten, ändern unter `imp` nichts beim Kind.
   Der Integrationstest vergleicht vorher und nachher: `ChildPointsEntries`, Wallet, `PositionItemProgress` (Kasten,
   `DueOn`, `IntroducedAt`, `ImprintedAt`, `NewBonusPaidAt`), `ItemProgress`, Zielstatus der Position, Serie, verbleibende
   Testversuche des Kindes, Missionen, Auszeichnungen und Tagesbox. Die Läufe tragen `Impersonated = true` und erscheinen
   in keiner Auswertung des Kindes (Tagesauswertung, Dashboard, Streichung).
5. Die Antwort auf ein Review unter `imp` enthält dieselben Punktangaben, die das Kind bekommen hätte. Die Oberfläche zeigt
   sie mit „zählt nicht“.
6. Unter `imp` lehnt der Server jeden schreibenden Aufruf außerhalb der Freigabeliste mit `403` ab. Dazu gehören Kauf,
   Skin-Kauf und -Wahl, Sparziel, Interessen, Lob „gesehen“, Mischrunde, Extra-Training, Turmspiel, Tagesbox, `remarks/…`
   und `auth/…`. Die Oberfläche zeigt diese Knöpfe gesperrt mit Hinweis statt mit einer Fehlermeldung.
7. Ein Tor in `ConventionGuardTests` wird rot, wenn die Freigabeliste einen Endpunkt nennt, den es nicht gibt, oder wenn
   ein Eintrag den `imp`-Fall nicht behandelt. Rote Probe: ein zusätzlicher Eintrag, der bucht, macht es rot.
8. Der Supervisor-Nachtrag mit dem eigenen Token bucht unverändert; die vorhandenen Tests dazu bleiben grün.
9. „Beenden“ und der Ablauf nach einer Stunde führen zur Kind-Seite in `/vater`, und die Vater-Sitzung ist weiter
   angemeldet. Ein abgelaufenes Token wird vom Server mit `401` abgelehnt.
10. Eine E2E fährt den Weg „Vater → Als Kind ansehen → Übung spielen → Beenden“ und prüft danach das Wallet des Kindes
    unverändert. Sie gilt als Rollengang.

## Schätzung

**Größe: L.** Der Anker für L ist eine DB-Umbau-Etappe wie E6, und diese Story ist vergleichbar breit. Sie hat eine
Migration und einen globalen Abfragefilter. Dazu kommen ein neuer Token-Weg mit zentralem Schreibfilter samt Tor und ein
Eingriff in die beiden größten Spiel-Controller (Review, Ende, Abgabe). Im Frontend kommen ein zweiter Token-Platz, das
Banner, gesperrte Knöpfe an rund zehn Stellen und eine E2E dazu. Kleiner als L ist es nicht, weil jeder der drei
Backend-Teile allein etwa M ist. XL ist es nicht, weil kein Teil ohne die anderen etwas liefert. Statt zu teilen gibt es
**zwei Sprints in derselben Story** (siehe Angriffsplan).

**`migration: ja`** wegen der Spalte `Impersonated` an `PracticeSession` und `TestAttempt`
(`Models/StudyPlanEntities.cs:123`, `:218`). Die Migration hängt sich an die Kette an, Bestandszeilen bekommen `false`,
und die Söhne verlieren nichts.

**`vertragsbruch: nein`**, geprüft:

- Neu ist nur ein Endpunkt zum Ausstellen. Er liefert das vorhandene `LoginResponse`
  (`Pugling.Contracts/Auth/AuthDtos.cs:17`), höchstens ergänzt um ein Feld. Das wäre additiv.
- Die Punktangaben, die Entscheidung 4 zurückgibt, stehen schon in `ReviewOutcome`
  (`Pugling.Contracts/Student/PracticeDtos.cs:201`, `Awarded` und weitere).
- Ein Hinweis „zählt nicht“ an der Antwort wäre ebenfalls additiv; das Frontend kann ihn aber auch aus dem Token-Claim
  ableiten.

**Risiken:**

1. **Das Review hat viele Buchungsstellen** (Münzen `PositionPracticeController.cs:799`, `:827`, `:925`, Kasten `:790`,
   `:818`, Lernstand `:764`, `:941`, `:956`). Jede einzeln per `if` abzuschalten, ist fehleranfällig. *Gegenmittel:* Die
   Review-Logik läuft unverändert, und unter `imp` verwirft der Controller vor dem Speichern alle Änderungen im
   ChangeTracker außer an der eigenen Runde. Das trägt, weil `ItemProgressService` nicht selbst speichert
   (`Services/Shared/ItemProgressService.cs:12`, `:26`). Die Punkte stehen dann schon in der Antwort, und kein `if` kann
   fehlen. Ob ein Abschnitt im Review vorzeitig speichert, ist beim Bauen zu prüfen: Der Controller ruft
   `SaveChangesAsync` achtmal auf.
2. **Die Auswertungen am Ende speichern selbst.** `PositionProgressService` ruft `SaveChangesAsync` intern auf (`:699`,
   `:733`). Unter `imp` werden `EvaluateAndAwardAsync`, Gamification und Tagesbox darum gar nicht aufgerufen
   (`PositionPracticeController.cs:1006-1010`, `PositionTestsController.cs:510-515`), statt sie hinterher zu verwerfen.
3. **Der globale Abfragefilter trifft auch Supervisor-Sichten.** Das ist gewollt, denn der Vater soll seine Ansicht nicht
   als Aktivität des Kindes sehen. Ein Test muss aber zeigen, dass der Nachtrag (ohne `Impersonated`) weiter in
   Tagesauswertung und Dashboard erscheint.
4. **Eine Rolle `Student` ohne echtes Kind-Konto.** Das Token trägt `cid`, aber keine Konto-Id des Kindes. Wo der Server
   `aid` als Kind-Konto liest (etwa Konto-Endpunkte), muss es bei der Ablehnung durch den Schreibfilter bleiben, oder der
   Lesepfad wird geprüft. *Gegenmittel:* Die `aid` im Token ist die des Supervisors. Ein Integrationstest ruft alle
   lesenden Sohn-Endpunkte der Shell unter `imp` auf und erwartet `200`.
5. **Rate-Limiting und Token-Lebenszeit.** Der Ausstell-Endpunkt ist kein PIN-Login, also gilt die Policy `login` nicht.
   Er braucht aber eine eigene, kurze Lebenszeit; `TokenService` ist dafür zu erweitern, nicht zu kopieren.

**Angriffsplan (Backend zuerst):**

- **Sprint 1, Backend:**
  1. Spalte und Migration, Abfragefilter im `PuglingDbContext` mit Kommentar. `SchemaGuardTests` grün.
  2. `TokenService`: Ansicht-als-Kind-Token mit `imp`-Claim und einer Stunde Laufzeit. Endpunkt zum Ausstellen unter
     `supervisor/children/{childId}/impersonation` mit `SupervisorOwnsChildAsync` und Log-Eintrag.
  3. Zentraler Schreibfilter (MVC-Filter in `AddControllers`, `Program.cs:33`) mit der Freigabeliste als Konstante. Das
     Tor in `ConventionGuardTests` gleicht die Liste gegen die Actions ab.
  4. Spielwege: `Impersonated` beim Start setzen. Im Review die ChangeTracker-Verwerfung. Am Ende und bei der Abgabe die
     Auswertungen überspringen.
  5. Integrationstests für AK 2–4, 6–9. Reviewer `pugling-reviewer`.
- **Sprint 2, Frontend:**
  1. Zweiter Token-Platz im `sessionStorage` neben `pugling.token` (`frontend/src/lib/api.ts:44-51`). `request` wählt das
     Ansicht-als-Kind-Token, wenn eines da ist. `SohnApp` akzeptiert es (`SohnApp.tsx:76`).
  2. Knopf auf der Kind-Seite, Banner mit „Beenden“, Ablauf mit Hinweis zurück nach `/vater`.
  3. Gesperrte Knöpfe mit Hinweis in Shop, Skins, Sparziel, Interessen und Bonusbereich. Die Rückmeldung zeigt „zählt
     nicht“.
  4. E2E und Komponententests. Reviewer `frontend-reviewer`.

**Testweg:**

- **Integrationstests** in `Pugling.Api.Tests`, eine neue Klasse `ImpersonationTests`:
  - Ausstellen (`403`-Fälle, Erfolg) für AK 2.
  - Gleiche Sicht wie das Kind (`today` und Karten beider Tokens verglichen) für AK 3.
  - Folgenlosigkeit für AK 4: Übungsrunde und Test bis zum Ende, Vorher-Nachher-Schnappschuss aller in AK 4 genannten
    Tabellen.
  - Punktangaben in `ReviewOutcome` für AK 5.
  - Schreibfilter je gesperrtem Endpunkt (`403`) für AK 6.
  - Nachtrag bucht weiter für AK 8.
  - Abgelaufenes Token liefert `401` für AK 9.
- **Tor** in `ConventionGuardTests` (AK 7), mit roter Probe: ein bewusst falscher Eintrag auf der Freigabeliste.
- **Rote Probe für AK 4:** Die ChangeTracker-Verwerfung auskommentieren. Dann muss der Schnappschuss-Test fallen, und zwar
  an `ChildPointsEntries`, nicht schon beim Start.
- **Vitest** für den Token-Platz in `lib/api.ts` und für das Banner.
- **E2E** `frontend/e2e/ansicht-als-kind.spec.ts` (AK 10): Vater → Als Kind ansehen → Übung spielen → Beenden, danach
  Wallet des Kindes unverändert. Sie gilt als Rollengang.
- **`/smoke-test`** einmal nach Sprint 1 gegen die Wegwerf-DB.
- **Migration** an einer Kopie der echten `pugling.db` proben, bevor das Heimnetz neu startet.

## Verlauf

- **2026-12-02** — angelegt (Quelle: Wunsch des Vaters im Gespräch; sechs Vorgaben vom Vater übernommen). Id
  B-1442 statt der nächsten freien auf diesem Branch (B-1304), weil andere Branches bis B-1441 vergeben haben.
- **2026-12-02** — ausformuliert: Supervisor-Übungsrunde bucht heute Münzen/Leitner/Ziele (Nachtrag), Test ist bis auf `ItemProgress` schon abgeschirmt, `me/*` und Bonusbereich sind für den Supervisor gesperrt; sieben offene Punkte mit Empfehlung.
- **2026-12-02** — gegrillt: sieben Entscheidungen (Ansicht-als-Kind-Token, Freigabeliste + Tor, `Impersonated` + Abfragefilter, Rechnen ohne Buchen, Bonusbereich gesperrt, eine Stunde im Tab-Speicher, Log-Eintrag) plus Nachtrag unverändert; Folge-Story B-1443 angelegt.
- **2026-12-02** — geschaetzt: L, beides, Migration ja (Spalte `Impersonated`), Vertragsbruch nein (`LoginResponse`/`ReviewOutcome` tragen schon alles); zwei Sprints (Backend, Frontend), Kern-Risiko Review-Buchungen per ChangeTracker-Verwerfung.
- **2026-12-02** — in-arbeit, Sprint 1 (Backend) gebaut: `POST supervisor/children/{id}/impersonation` (1 h, Claim `imp`), Schreibfilter mit Freigabeliste (9 Spielwege, Tor in `ConventionGuardTests`), zwei Wände (ChangeTracker-Verwerfung + `ImpersonationCommandWall` für Massenanweisungen), Spalte `Impersonated` + globaler Abfragefilter, Migration `AnsichtAlsKind` (Bestand liest 0, `AnsichtAlsKindMigrationTests`). `ImpersonationTests` 11 Fälle; rote Proben je Wand, Filter, Tor und Migration am erwarteten Fall. Manueller curl-Smoke gegen :5280 grün (`smoke-checks.sh` ist veraltet, `subjectId` fehlt seit B-539). pugling-reviewer: keine Blocker; 🟡 Massenanweisungen auf Lesewegen (Tagesauswertung, Fachstand friert Klassenarbeits-Note ein) → zentral durch die Befehlswand geschlossen, 🟡 Lesegang-Test ergänzt, 403 im Vertrag ergänzt; bewusst offen: abgehängter Supervisor behält die Ansicht bis zu 1 h, Ansicht-Runden nicht nach Aussteller getrennt, Anzeige-Schiefe bei Förderrunden-Zähler und Anmerkungen. AK 2 präzisiert: fremdes Kind 404, Creator-only und Kind 403. Offen: Sprint 2 (Frontend), E2E, Rollengang; Migration vor dem Heimnetz-Neustart an einer DB-Kopie proben.
- **2026-12-02** — Sprint 2 (Frontend) gebaut: Knopf „👀 Als ‹Name› ansehen“ auf der Kind-Seite, Ansicht-Token im Speicher des Tabs (Gedächtnis im `sessionStorage`), Band „Ansicht als ‹Name› – zählt nicht“ mit „Beenden“, Rückkehr nach Ablauf mit Hinweis, Sperren mit Hinweis in Shop, Skins, Sparziel, Truhe, Interessen, Hausaufgaben, Bonus, Mischrunde und Turmspiel; Lob, Meldungshinweis, Kartenmeldung, „anderes Bild“ und Abmelden fallen in der Ansicht weg, Münzen tragen „zählt nicht“. Tests: Vitest 1634 grün (neu `ansichtAlsKind.test.ts` 8, `AnsichtAlsKind.test.tsx` 2, rote Proben je Token-Regel), E2E `ansicht-als-kind.spec.ts` grün (rote Probe an „zählt nicht“, Zeile 86) und 13 benachbarte Kind-Specs grün. frontend-reviewer: 🔴 Rückfall aufs Vater-Token bei abgelaufener Ansicht oder gescheitertem Tab-Speicher (die Runde hätte als Nachtrag echt gebucht) → Token-Wahl aus dem Speicher, nie Rückfall in `/sohn`; 🟡 Rückleitung blieb hängen, Runde blieb nach „Beenden“ offen (404, jetzt 200), Turmspiel offen, „zählt nicht“ fehlte am Blatt → alle behoben. Bewusst offen: (1) **eine nie gesehene Karte bleibt in der Ansicht eine Lernkarte** – die Ansicht speichert keine Einführung, „Jetzt abfragen“ beginnt darum mit dem Kennenlernen neu; die E2E lässt das Kind die Wörter vorher kennenlernen; (2) Planwahl, Sprache und Ton der Arcade liegen im `localStorage` des Geräts und folgen der Ansicht; (3) gesperrte Knöpfe verweisen nicht per `aria-describedby` auf den Hinweis. Status bleibt `in-arbeit` bis zur Entscheidung zu (1).
- **2026-12-02** — abgenommen nach Entscheidung „nachbauen“ zu (1): die Ansicht merkt sich ihre Einführungen aus den eigenen Runden des Tages (`PositionPlayService.ViewIntroductionsAsync`: jede Karte vor dem Cursor ist eingeführt, eine Karte, deren letzter Platz passiert ist, eingeprägt), nur im Speicher – die Wand verwirft sie beim Speichern weiter. Neuer Fall `Ansicht_Kommt_Nach_Ihren_Lernkarten_Zur_Abfrage` (rote Probe an der Abfrage-Zusicherung), E2E `ansicht-als-kind.spec.ts` jetzt mit neuen Wörtern: der Vater lernt sie auf Lernkarten kennen und kommt zur Abfrage (1 Test grün), dazu 10 benachbarte Kind-Specs grün. Volle Suite 3039 grün, `dotnet build Pugling.sln` und `dotnet format --verify-no-changes` sauber. pugling-reviewer: keine Blocker; Box aus einer Zeile ohne Einführung übernommen, Runden je Anfrage nur einmal gelesen. Bewusst offen (im Code benannt): eine Antwort ohne Urteil oder abseits des Cursors gilt in der Ansicht als eingeprägt, und der Positionstest sieht die Einführungen der Ansicht nicht. Rollengang: als E2E gegen eine Wegwerf-DB gefahren, nicht an der Heimnetz-App – dort fehlt bis zum Neustart die Migration `AnsichtAlsKind` (vorher an einer Kopie der echten DB proben).
