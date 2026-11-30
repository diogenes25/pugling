---
tags: [typ/story, status/abgenommen, bereich/turmspiel, rolle/student, lerntechnik/vokabeln]
aliases: [Turm verbessern durch Schreiben, Turm-Upgrade]
status: abgenommen
prio: P2
art: Wunsch
groesse: L
wo: "beides"
migration: ja
vertragsbruch: nein
quelle: "Nutzer-Idee im Gespräch, 2026-11-30"
unverifiziert: false
nachgeschaut: ""
grund: ""
ersetzt_durch: []
entgangen_bei: []
nachgeschaut: ""
---

# B-1159 · Turmspiel: ein Turm wird erst besser, wenn seine Vokabeln aufgeschrieben wurden

## User Story

Als **Vater** möchte ich, dass ein Turm im Turmspiel erst besser wird, wenn das Kind die Wörter, die er bekommen hat, aus
dem Kopf aufschreibt, damit das Schreiben im Spiel nicht nur nebenbei, sondern als Hürde zum Fortkommen vorkommt. Als
**Sohn** möchte ich dabei dieselben Hilfen wie in der Web-App (Kästchen, dann Buchstaben), damit ich auch ein wackliges Wort
noch schaffe, wenn es dann weniger Punkte gibt.

## Ablauf (Wunsch des Vaters)

1. Hat ein Turm **mindestens 5 Vokabeln** bekommen, erscheint ein kleines Symbol über ihm: „Verbesserung möglich".
2. Steht der Held am Turm, gibt es neben „Geben" einen zweiten Knopf **Verbessern**.
3. Der Druck darauf zeigt eine Vokabel des Turms (z. B. „laufen"); der Spieler schreibt die Übersetzung („run").
4. **Vereinfachen** wie in der Web-App: erst die Buchstabenzahl als Kästchen, noch einfacher mit den Buchstaben zum Antippen.
5. Punkte je Vokabel: frei geschrieben **5**, Kästchen z. B. **3**. **25 Punkte in einem Rutsch** verbessern den Turm; wer
   vorher abbricht, behält nichts. Beispiel des Vaters: 7 Wörter im Turm, fünf frei geschrieben = 25; oder zwei mit Kästchen
   (3+3) und die übrigen frei = 26.
6. Ein Turm verbessert sich also nicht mehr allein durch erhaltene Wörter, sondern erst, wenn man sie „aktiviert".

## Ist-Stand am Code

- **Ein Turm „enthält" heute keine Vokabeln, er zählt sie nur.** `TowerLevel` kennt `words` (Anzahl richtiger Wörter), `power`
  (Summe der Wortwerte) und `kills` (`game/core/tower_level.gd:11-17`). Welche Wörter es waren, steht nirgends: der Turm hält
  nur ein aktuelles `target` und tauscht es nach jedem Treffer (`level.gd:426`). Die „5 Vokabeln" muss das Spiel also erst
  mitführen, oder der Server tut es.
- **Ein Turm fragt nach einer Bedeutung, der Spieler bringt das fremdsprachige Wort.** `AssignAsync` vergleicht das Wort des
  Turms mit dem des Tokens (`TowerGameService.cs:352-354`) und gibt `expected` erst nach der Antwort zurück (`:372`).
  Geschrieben wird im Spiel nirgends.
- **Das Wachstum ist heute automatisch.** Jedes richtige Wort addiert seinen Wert (`TowerLevel.add`, `:32`), der Turm
  steigt ab den Schwellen 4, 12, 24, 40 … (`needed`, `:27-28`), und der Rang folgt Stufe und Wörterzahl (`TowerKind.rank_for`,
  laut B-1042). `_grow` bucht das in `level.gd:440-447`. Das Gate „erst nach dem Schreiben" ändert also eine bestehende
  Mechanik, es ergänzt keine neue.
- **Der Spielfluss hat den Knopf-Platz schon:** `Level._update_context` zeigt „Geben" neben einem fragenden Turm
  (`level.gd:345-352`, `Controls.show_carry`, `controls.gd:117`), eine Pause gibt es (`toggle_pause`, `:124`) und einen
  Wartezustand `_busy` während des Servers (`:390-401`).
- **Eine Texteingabe gibt es im Spiel nicht.** Einzige `LineEdit`s sind die Anmeldung, dort mit
  `virtual_keyboard_enabled = false` und eigenem Ziffernblock (`login.tscn:42/49`, `login.gd:99-107`). Für Buchstaben mit
  Akzenten (Friedrichs Französisch) braucht es eine eigene Tastatur.
- **Server-Prüfung von Tippantworten gibt es für Übungen, nicht für das Spiel.** Die Stufen `LetterBoxes`, `FreeText`,
  `LetterScramble` samt Hilfeleiter stehen in `BuiltInExerciseTypes.cs:198-200` (`EaseLadder` des Lückentexts), Kästchen-Länge
  und Muster kommen aus `StageFacets` (`:213-215`). `AccentSlip`/`ErrorKind` unterscheiden Schreibfehler
  (`ItemProgressEntities.cs:102-115`). Das Spiel ruft nichts davon auf; `TowerGameController` kennt nur `Assign`,
  `Heartbeat`, `End` (`TowerGameController.cs:51-84`).
- **Anti-Cheat:** Das Spiel darf die Lösung vor dem Schreiben nicht kennen. `expected` kommt erst in der Antwort; die
  Lösungsfeld-Regel (CLAUDE.md) gilt für den neuen Endpunkt.
- **Anknüpfung Lernstand:** Treffer im Spiel schreiben `ItemReviewEvent` mit Stufe 0, Quelle `Game`
  (`TowerGameService.cs:363`), `errorKind: null` (`:366`); nach [B-1158](B-1158-wissens-prozent-je-vokabel.md) höchstens
  40 %.
- **Nicht gefunden:** eine Pause des Spiels, wenn eine Eingabe offen ist (nur der Pause-Knopf); keine Zeitzählung je Turm.

## Die echte Lücke

Ein Turm lernt heute nur mit, wenn das Wort *zugeordnet* wird; geschrieben, also aus dem Gedächtnis geholt, wird nichts. Es
fehlen: (1) die Liste der Wörter je Turm, (2) ein Server-Weg, der eine Schreibantwort mit Hilfsstufen prüft und bucht,
(3) eine Tastatur und ein Eingabebildschirm im Spiel, (4) die Regel, dass das Schreiben den Turm freischaltet.

## Offene Punkte

1. ~~Was ist die „Verbesserung"?~~ → Entscheidung 1.
2. ~~Was geschieht mit den Wörtern danach?~~ → Entscheidung 2.
3. ~~Welche Wörter werden abgefragt?~~ → Entscheidung 6 (vom Agenten aus den Entscheidungen 1–4 abgeleitet, bitte gegenlesen).
4. ~~Punktetabelle und Fehlversuche.~~ → Entscheidungen 3 und 4.
5. ~~„In einem Rutsch", Pause.~~ → Entscheidung 5.
6. ~~Wie gelangt die Liste je Turm auf den Server?~~ → Entscheidung 7 (abgeleitet, bitte gegenlesen).
7. ~~Zählt das Schreiben für den Lernstand?~~ → Entscheidung 8.
8. ~~Eingabe auf dem Handy.~~ → Entscheidung 9.
9. ~~Anti-Farming.~~ → gedeckt durch Entscheidung 2 (Wörter verbraucht) und 8 (Tageswert).
10. ~~Verhältnis zu B-1042.~~ → Entscheidung 10.
11. **Stufenfolge nach dem ersten Upgrade** (wie viele Wörter und Punkte das nächste verlangt, ob die Schwellen 4/12/24/40 aus
    `TowerLevel.needed` bleiben): **ausdrücklich zurückgestellt auf `geschaetzt`**, weil sie vom Spielgleichgewicht abhängt
    und gemessen werden muss.

## Entscheidungen

1. **Das Schreiben ersetzt das automatische Wachstum.** Ein Turm steigt nur noch durch ein bestandenes Upgrade; Wörter und
   Abschüsse füllen Munition und Wortzähler, bringen aber keine Stufe mehr.
   *Kosten:* wer nie schreibt, bleibt bei Stufe 1; das Spielgefühl ändert sich für alle (Kraftanzeige des Turms, `TowerLevel`,
   Rang-Aufstieg und die Spiel-Tests müssen umgebaut werden); ein Kind mit Schreibschwäche (LRS) kann den Turm kaum
   verbessern, darum die Hilfsstufen in Entscheidung 3.
2. **Die Wörter werden verbraucht.** Nach einem bestandenen Upgrade steht der Wortzähler des Turms wieder auf 0; für das
   nächste Upgrade müssen wieder mindestens 5 neue Wörter her.
   *Kosten:* ein Turm braucht dauerhaft Nachschub an Wörtern; das Spiel wird wortlastiger.
3. **Punkte je Wort:** frei geschrieben **5**, Buchstabenkästchen **3**, Buchstaben zum Antippen **1**; **25 Punkte in einem
   Rutsch** verbessern den Turm.
   *Kosten:* mit genau 5 Wörtern geht es nur, wenn alle frei geschrieben werden (ein Kästchen = 23 mit den übrigen vier);
   Reserve entsteht erst mit mehr Wörtern. Die Werte stehen in einer Tabelle und lassen sich nachjustieren, die Rangfolge
   frei > Kästchen > Buchstaben ist die Entscheidung.
4. **Ein Fehler gibt 0 Punkte für dieses Wort, dann kommt das nächste.** Vereinfachen ist nur *vor* der ersten Eingabe zum Wort
   möglich (Kästchen, dann Buchstaben), nicht nach einem Fehler.
   *Kosten:* ein Vertipper kostet bis zu 5 Punkte; wer unsicher ist, wählt vorher die Hilfe.
5. **Während die Schreibmaske offen ist, pausiert das Spiel;** Verlassen der Maske verwirft den Rutsch ohne Teilpunkte.
   *Kosten:* die Pause darf dem Spieler keine Spielzeit ersparen und das Tageslimit nicht aushebeln; der Server muss die
   Schreibzeit sauber behandeln (`Heartbeat`, `TowerGameService.cs:380-395`) – beim Schätzen zu klären.
6. **Abgefragt wird jedes Wort des Turms höchstens einmal je Rutsch, in zufälliger Reihenfolge.** Der Rutsch endet sofort mit
   Erfolg, sobald 25 Punkte erreicht sind, und sofort ohne Erfolg, wenn 25 auch mit den restlichen Wörtern nicht mehr
   erreichbar ist (dann bleiben die Wörter im Turm). *(Abgeleitet, bitte gegenlesen.)*
   *Kosten:* ein verlorener Rutsch kann sofort wiederholt werden; der Spieler sieht die Wörter vorher nicht.
7. **Der Server führt die Wortliste je Turm.** `assign` merkt sich, welcher Turm welches richtige Wort bekam, und der
   Schreib-Endpunkt fragt nur Wörter ab, die dort stehen. Der Client schickt nur die Antwort, nie die Lösung, und bekommt die
   Lösung erst mit dem Ergebnis (Lösungsfeld-Regel). *(Abgeleitet, bitte gegenlesen.)*
   *Kosten:* neue Tabelle oder Spalte am Lauf (voraussichtlich eine **Migration**), neuer Vertrag und Client-Methode; ein
   Client, der Wörter nur behauptet, wird abgewiesen.
8. **Das Schreiben zählt für den Lernstand wie in den Übungen:** als Tippantwort (`FreeText`, Kästchen als `LetterBoxes`,
   Buchstaben als `LetterScramble`), einmal je Wort und Tag, Quelle `Game`. Dadurch kann der Wissensgrad
   ([B-1158](B-1158-wissens-prozent-je-vokabel.md)) im Spiel über 40 % steigen.
   *Kosten:* B-1158 muss die Grenze „Spiel höchstens 40 %" auf das Zuordnen beschränken; beide Stories hängen aneinander.
9. **Eine eigene, geteilte Bildschirmtastatur im Querformat:** links und rechts je eine Daumenhälfte, **alle Buchstaben der
   Sprache** (nicht reduziert), eine Belegung je Sprache (aus `TowerToken.Language`). Akzente laufen über eine
   **Vorwahl-Taste** (´ ` ^ ¨ vor dem Buchstaben, ergibt é è ê ë), nur im Französischen, dazu ç und œ; Englisch und Latein
   brauchen nur Buchstaben, Leerzeichen, Apostroph und Bindestrich. Bei offener Maske pausiert das Spiel, die ganze
   Bildschirmfläche gehört der Maske (oben Bedeutung und Kästchen, unten die Tastatur).
   *Warum nicht reduziert:* fehlende Buchstaben verrieten einen Teil der Lösung und machten die freie Eingabe (5 Punkte)
   der Buchstaben-Stufe (1 Punkt) ähnlich; die reduzierte Auswahl gibt es schon als diese Hilfsstufe.
   *Kosten:* ein neuer Bildschirm samt Belegungen je Sprache (und was noch kommt) und eine Handy-Runde auf dem Xiaomi, ob die
   Tasten bei der echten Bildschirmgröße treffbar sind (Annahme etwa 180 px je Taste, nicht gemessen); dafür keine
   Systemtastatur, die das Spiel verdeckt.
10. **Schreiben (diese Story) und Skelettmünzen-Ausbau ([B-1042](B-1042-turmspiel-skelettmuenzen-turm-ausbau.md)) sind zwei
    getrennte Stränge:** Schreiben bestimmt die Stufe des Turms, Münzen kaufen Zusatzfunktionen.
    *Kosten:* zwei Fortschrittsanzeigen am Turm, die sich im HUD vertragen müssen; Überschneidungen zeigen sich erst beim Bau
    von B-1042.

## Akzeptanzkriterien

- Ein Turm mit mindestens 5 erhaltenen Wörtern zeigt das Symbol „Verbesserung möglich"; darunter nicht.
- Steht der Held am Turm, gibt es neben „Geben" den Knopf „Verbessern"; er öffnet die Schreibmaske und pausiert das Spiel.
- Die Maske zeigt die Bedeutung eines Wortes des Turms (zufällig, jedes höchstens einmal je Rutsch) und eine geteilte
  Bildschirmtastatur mit allen Buchstaben der Sprache des Wortes; Akzente (Französisch) gehen über eine Vorwahl-Taste.
- Der Server bewertet die Eingabe (Schreibweise und Akzentregel wie in den Übungen); der Client kennt die Lösung erst nach der
  Antwort.
- „Vereinfachen" gibt erst Kästchen (3 Punkte), dann die Buchstaben (1 Punkt); frei geschrieben bringt 5; ein Fehler 0, und
  die Hilfe lässt sich nur vor der ersten Eingabe zum Wort wählen.
- Bei 25 Punkten endet der Rutsch mit Erfolg: der Turm steigt, sein Wortzähler steht wieder auf 0. Ist 25 nicht mehr erreichbar
  oder wird die Maske verlassen, bleibt der Turm unverändert und behält seine Wörter.
- Ohne bestandenes Upgrade steigt der Turm nicht, weder durch Wörter noch durch Abschüsse (das bisherige Wachstum entfällt).
- Eine geschriebene Antwort wird als Tippantwort in den Lernstand gebucht, einmal je Wort und Tag.
- Die Schreibzeit zählt weder als Spielzeit noch hebelt sie das Tageslimit aus.
- Je Hilfsstufe belegt ein eigener Test die Punktzahl; die Schwelle 25 zu verschieben macht mindestens einen Test rot
  (Defektinjektion), ebenso die Rangfolge der Stufen und die Abbruchregel „25 nicht mehr erreichbar".
- Der Wächter der Lösungsfeld-Regel (`ConventionGuardTests`) deckt den neuen Endpunkt ab.

## Schätzung

**Größe L**, an der oberen Grenze: der Server bekommt einen Zustand (eine Schreibrunde), das Spiel einen neuen Bildschirm samt
Tastatur und einen umgebauten Wachstumsweg. Drei Commit-Etappen, damit nichts halb liegt; wird es in der Arbeit mehr, ist die
Naht zwischen Etappe 1 und 2 der Schnitt für eine Teilung (Server `M`, Spiel `L`).

- **`wo: beides`**, Backend zuerst (API-First): `pugling-reviewer` vor der Abnahme; das Spiel (GDScript) hat keinen
  Frontend-Reviewer, dafür die Spiel-Tests, `smoke_screens`/`ui_driver` und die Handy-Runde.
- **`migration: ja`**: eine neue Tabelle am Lauf (Wörter je Turm-Platz) und der Zustand der Schreibrunde. Neue Migration,
  an die Kette gehängt (`20261128232515_FeedbackPracticeAnswer` ist heute das letzte Glied); die echte `pugling.db` hat keine
  Bestandszeilen dafür (Läufe gab es vorher ohne), die Probe gegen eine Kopie bleibt Pflicht.
- **`vertragsbruch: ja`**: `AssignTowerTokenDto(RunId, TokenId, TowerId)` trägt keinen Platz des körperlichen Turms
  (`TowerGameDtos.cs:85`); `TowerId` ist das versiegelte Wort (`Seal(…'T')`, `TowerGameService.cs:318`), nicht der Turm im Spiel.
  Ein neues Pflichtfeld bricht den einzigen Client (das Spiel, `game/autoload/api.gd:39`, `fake_api.gd:128`); dazu drei neue
  Endpunkte samt `Pugling.Client`-Methoden. OpenAPI und `DocsCaptureTests` ziehen nach.

### Angriffsplan (Reihenfolge)

1. **Etappe 1 – Server.**
   - `AssignTowerTokenDto` um den **Turm-Platz** (0 … `TowerSlots`-1, geprüft gegen `TowerRunResponse.TowerSlots`) ergänzen;
     `AssignAsync` schreibt bei richtigem Wort eine Zeile „Lauf, Platz, Wort" (neue Entität, eindeutiger Index auf
     Lauf+Platz+Wort, damit dasselbe Wort an demselben Turm nur einmal zählt).
   - **Schreibrunde als Zustand in der DB**, nicht als versiegelter Zustand beim Client (der könnte einen alten Stand
     wiederholen): Runde starten (liefert die Reihenfolge der Wörter nur als Bedeutungen), Hilfe wählen (liefert
     Kästchenmuster bzw. gemischte Buchstaben), Antwort prüfen (liefert Punkte, Stand, am Ende Erfolg/Misserfolg und
     erst jetzt `Expected`). Prüfung und Buchung über die bestehenden Dienste (`StageMechanics`, `ItemProgressService`,
     `AccentSlip`), nicht noch einmal.
   - Bei Erfolg: die Wörter dieses Platzes verbrauchen, Stufe des Platzes hochzählen; der Spielstand der Stufe kommt vom
     Server zurück, das Spiel zeigt sie an.
   - Tore: `ConventionGuardTests` (Lösungsfeld-Regel), `SchemaGuardTests`, Doku-Capture.
2. **Etappe 2 – Spiel: Tastatur und Schreibmaske** gegen `FakeApi`. Die Belegungen (Englisch, Französisch, Latein) und die
   Akzent-Vorwahl als reine Klasse ohne Szene, wie `TowerAmmo`/`TowerLevel`, damit sie in `game/tests/` mit
   `run_tests.gd` laufen. Die Maske hält das Spiel an (`toggle_pause`-Weg, `level.gd:124`), schickt keine Heartbeats.
3. **Etappe 3 – Spiel: Wachstum umbauen.** Symbol über dem Turm, Knopf „Verbessern" neben „Geben" (`Controls`,
   `controls.gd:117`, `Level._update_context`, `level.gd:345`); `TowerLevel` bekommt die Stufe nur noch vom Server-Ergebnis
   (Entscheidung 1), die Rang-Logik und `test_tower_level.gd` ziehen mit. Danach APK bauen und die Handy-Runde auf dem
   Xiaomi (Tastengröße, Akzente).

### Annahmen, die ich beim Schätzen getroffen habe (bitte gegenlesen)

- **Der „Turm" im Sinn dieser Story ist der körperliche Turm im Spiel, nicht das versiegelte Wort-Ziel des Servers.** Die
  Wortlisten hängen am Platz (Stellplatz des Turms), weil ein Turm nacheinander verschiedene Bedeutungen verlangt
  (`RunSession.next_target`, `run_session.gd:27-34`). Der Platz kommt vom Client, der Server prüft nur den Bereich; ein
  Client kann also Wörter zwischen Plätzen verschieben, aber keine erfinden.
- **Die Burg bekommt ebenfalls Wörter** (`factor`, `Balance.CASTLE_LEVEL_FACTOR`, `tower_level.gd:21`). Ob sie auch durch
  Schreiben verbessert wird, hat keine Entscheidung; ich setze „nein, die Burg wächst wie heute", bis du etwas anderes sagst.
- **Das Zeitlimit:** Während der Maske sendet das Spiel keine Heartbeats (`run_session.gd:40-41`). Der Server addiert beim
  nächsten Takt höchstens `MaxSecondsPerBeat` (`TowerGameService.cs:484-490`), die Schreibzeit zählt also höchstens einmal
  mit dieser Grenze. Schreib-Endpunkte schlagen wie `assign` mit `Beat` an und weisen einen beendeten oder zu langen Lauf ab
  (`:342-343`).

### Risiken

1. **Der Wachstumsumbau trifft jede Stufe des Spiels, nicht nur das Schreiben.** Heute hängen Munition, Schusskosten, Rang und
   Kraftanzeige an `TowerLevel` (`tower_level.gd`, `Balance.shot_cost`, Rang nach `TowerKind.rank_for`). Wächst ein Turm ohne
   Schreiben nicht mehr, stehen Wellen 3+ gegen Stufe-1-Türme; das Gleichgewicht (`balance.gd`) muss mit dem Umbau neu
   gemessen werden – eine zweite Handy-Runde, nicht nur ein Test.
2. **Zustand auf dem Server.** Eine Schreibrunde ist der erste Zustand im Turmspiel, der über mehrere Aufrufe lebt. Offene
   Fragen beim Bauen: Aufräumen verwaister Runden, wenn die App stirbt (ein Abbruch heißt „Punkte verfallen"), und gleichzeitige
   zweite Runde am selben Platz.
3. **Anti-Cheat im Hinweis.** Die gemischten Buchstaben der Hilfsstufe sind die Buchstaben der Lösung; das ist dieselbe Hilfe
   wie in den Übungen und das Muster liefert dort schon `StageFacets`, trotzdem gehört die Hilfe auf dem Server erst nach der
   Wahl der Stufe in die Antwort (Entscheidung 4: Wahl vor der ersten Eingabe).
4. **Tastatur ohne Messung.** Die „180 Pixel je Taste" ist eine Rechnung, keine Messung (Bildschirmgröße des Xiaomi nicht
   gelesen); die Etappe 2 kann an der Treffbarkeit scheitern und dann eine andere Aufteilung brauchen.
5. **Kopplung an B-1158 und B-1042.** B-1158 deckelt Spiel-Treffer bei 40 %; Entscheidung 8 hebt das für geschriebene
   Antworten auf – die Deckel-Regel dort muss auf das Zuordnen beschränkt werden, sonst widersprechen sich die Stories.
   B-1042 baut an derselben Anzeige am Turm.
6. **Sprachen.** Welche Sprachen es gibt, ist offen (Latein hat eigene Konventionen, z. B. Längenzeichen); die Belegung nimmt
   zunächst nur Englisch, Französisch, Latein.

### Testweg

- **Server (`Pugling.Api.Tests`, neben `TowerGameTests.cs`):** je Hilfsstufe die Punktzahl, die Schwelle 25 (24 gegen 25), die
  Abbruchregel „25 nicht mehr erreichbar", Wörter verbraucht nach Erfolg und **nicht** nach Misserfolg, Lernstand-Buchung
  einmal je Wort und Tag, abgelehnter Platz außerhalb des Bereichs, beendeter Lauf, `Expected` erst im Ergebnis.
  Migrationstest nach Vorbild `TowerGameCollectMigrationTests`. Defektinjektion: Schwelle verschieben, Punktetabelle
  vertauschen, Verbrauch weglassen – jeder Eingriff muss einen Test rot machen.
- **Spiel (`game/tests/`, `run_tests.gd`):** Tastatur-Belegungen und Akzent-Vorwahl je Sprache, Wachstum nur über das Ergebnis
  des Servers; Bildschirm-Probe über `smoke_screens`/`ui_driver`.
- **Bestehende, die kippen:** `test_tower_level.gd`, `DocsCaptureTests` (schreibt `docs/api-examples`), das OpenAPI-Dokument,
  `fake_api.gd` (spiegelt den Server).
- **Handy:** APK bauen, Handy-Runde auf dem Xiaomi (Tastengröße, Akzente, Pause beim Schreiben) und `/smoke-test` gegen die
  Wegwerf-DB; der Rollengang als Sohn ist die Handy-Runde selbst (sinnliches Urteil, laut Backlog-Regeln beim Menschen).

## Handy-Runde: Prüfliste

Voraussetzung: ein Server mit den Upgrade-Endpunkten, also entweder nach dem Merge nach main und einem Neustart des
Heimnetz-Servers (dann läuft die Migration `TowerUpgrade`) oder eine Wegwerf-API auf einer DB-Kopie über
`tools\handy-installieren.ps1 -ApiPort <port>`. Gegen den alten Heimnetz-Server wachsen die Türme wie bisher, und es gibt
nichts zu verbessern.

1. Fünf richtige Wörter an einen Turm: Zeigt die Rückmeldung „Wörter 1/5 … 5/5“, und wippt danach „▲ Verbessern“
   über dem Turm? Füllt sich der Ring um die Stufe?
2. Am Turm stehen: Erscheint „Verbessern“ links neben „geben“, und ist es mit dem Daumen gut zu treffen? An der Burg
   darf er nicht erscheinen.
3. Schreibmaske: Steht das Spiel still (keine Skelette, die Zeit läuft nicht)? Sind die Tasten mit beiden Daumen
   treffbar (etwa 128 px)? Verdeckt nichts die Bedeutung oder das Geschriebene?
4. Französisch (Friedrich): Gibt ´ und dann e ein é? Sind ç und œ erreichbar?
5. Hilfe: Kästchen und Buchstaben verständlich? Ein Leerzeichen in den Kästchen darf nichts verschieben.
6. Zurück-Taste in der Maske: Verlässt sie die Runde, ohne dass das Pausemenü aufgeht?
7. Bestanden: Fanfare, „Turm steigt auf Stufe 2!“, das Zeichen verschwindet. Nach dem zweiten Upgrade mit zwei
   Wörtern: Steinturm mit Banner.
8. Gleichgewicht: Halten die Türme ab Welle 3, obwohl Abschüsse keine Stufe mehr bringen? Wie oft schreibt das Kind in
   einem Lauf, und wird es ihm zu viel?

## Verlauf

- **2026-11-30** — angelegt als `idee` aus dem Gespräch mit dem Vater.
- **2026-11-30** — `idee` → `ausformuliert`: Ist-Stand am Code belegt (Turm hält nur einen Zähler, keine Wortliste;
  keine Texteingabe im Spiel; Prüfung von Tippantworten gibt es nur in den Übungen); zehn offene Punkte für die Grill-Runde.
- **2026-11-30** — `ausformuliert` → `gegrillt`: acht Entscheidungen mit dem Nutzer im Dialog (Schreiben ersetzt das
  Wachstum, Wörter verbraucht, Pause beim Schreiben, Fehler = 0 Punkte, Buchstaben 1 Punkt, Lernstand ja, eigene Tastatur,
  B-1042 getrennt); Entscheidungen 6 und 7 hat der Agent daraus abgeleitet und zum Gegenlesen markiert. Stufenfolge nach
  dem ersten Upgrade auf `geschaetzt` zurückgestellt.
- **2026-11-30** — Entscheidung 9 im Dialog umgeschrieben: geteilte Querformat-Tastatur mit allen Buchstaben statt einer reduzierten,
  Akzente als Vorwahl-Taste; Stufe bleibt `gegrillt`.
- **2026-11-30** — `gegrillt` → `geschaetzt`: Größe L (drei Etappen: Server, Spiel-Tastatur, Wachstumsumbau), Migration ja,
  Vertragsbruch ja; sechs Risiken (Wachstumsumbau trifft das Gleichgewicht jeder Stufe, erster Zustand auf dem Server,
  Tastengröße ungemessen), drei Annahmen zum Gegenlesen (Platz kommt vom Client, Burg wächst wie heute, Zeitlimit).
- **2026-11-30** — `geschaetzt` → `in-arbeit`: Der Nutzer hat mit „Ja, so anfangen“ die abgeleiteten Entscheidungen 6 und 7
  und die drei Annahmen bestätigt; Punkt 11 (Stufenfolge) bleibt bis Etappe 3 offen, bis dahin gilt für jedes Upgrade
  dasselbe (5 Wörter, 25 Punkte). Vorher main in `turmspiel-gdscript` gemergt (B-1158 und die Migrationskette bis
  `TagesaufgabeGestrichen`).
- **2026-11-30** — **Etappe 1 (Server) gebaut.** Abweichungen vom Angriffsplan, beide schlanker:
  - **Keine neue Wort-Tabelle:** Das Wort eines Laufs gibt es schon als `TowerGameRunItem` (einmal je Lauf). Es bekommt
    `Slot` (Turm-Platz des ersten richtigen Zuordnens; ein späterer Platz überschreibt nicht) und `ConsumedAt`
    (von einem bestandenen Upgrade verbraucht). Damit kann ein Client ein Wort nur einem Turm gutschreiben.
  - **Kein Vertragsbruch:** `AssignTowerTokenDto.Slot` ist optional (`null` = Burg oder alte App). Der Heimnetz-Server
    und die heutige APK vertragen sich also weiter.
  - Neu: `TowerUpgradeRound`/`TowerUpgradeWord` (eine offene Runde je Lauf über einen gefilterten Unique-Index,
    `ConcurrencyStamp` gegen Doppeltipp), Migration `TowerUpgrade` (rein additiv, keine Bestandszeilen zu füllen).
    Endpunkte unter `…/tower-game/runs/{runId}`: `GET towers`, `POST towers/{slot}/upgrade`, `POST upgrade/ease`,
    `POST upgrade/answer`, `POST upgrade/cancel`; das Zuordnen liefert den Turm (`Tower`) mit zurück.
  - Lernstand: Eine geschriebene Antwort wird mit ihrer Tipp-Stufe gebucht (`FreeText`/`LetterBoxes`/`LetterScramble`,
    Quelle `Game`), die Box höchstens einmal je Wort und Tag. Der Deckel von B-1158 (Spiel = Auswahl, 40 %) gilt nur noch
    fürs Zuordnen (`KnowledgeCalculator.WeightOf`). Truhe, Serie und die Missionsmetrik `TowerWordsCorrect` zählen
    weiter nur Zuordnungen, sonst ließen sich wiederholbare Runden dafür ausnutzen.
  - Schreibzeit: Der Start zählt das Spiel bis dahin, jeder Schreib-Aufruf setzt die Uhr auf jetzt, ohne etwas zu
    addieren; ist die Zeit um, gibt es keinen Schreib-Aufruf mehr (`tower_game_run_closed`).
  - Die Lösung des Worts steht erst im Ergebnis (`Expected`); Kästchen und gemischte Buchstaben gibt es erst nach der Wahl
    der Hilfe. „Artikel Pflicht“ aus der Übung wird im Spiel nicht gelesen (Üben, nicht Test).
- **2026-11-30** — `pugling-reviewer` zu Etappe 1: kein Blocker, drei Anti-Cheat-Lücken, alle behoben:
  (1) Hilfe ansehen, Runde verlassen, Wort in der nächsten Runde „frei“ schreiben → eine gezeigte Hilfe bindet jetzt:
  Verlassen, Neustart und Laufende buchen das Wort als Fehler. (2) Ein Doppeltipp beantwortete das *nächste* Wort →
  Antwort und Hilfe nennen das Wort (`Order`), sonst `409 concurrency_conflict`. (3) Das Schließen einer Runde wechselte
  den Stempel nicht, so dass eine parallele Antwort sie noch bestehen konnte, während die neue Runde dieselben Wörter
  hielt → Stempel wechselt. Dazu: Buchstaben-Hilfe für ein nicht mischbares Wort wird abgelehnt (statt Kästchen für
  1 Punkt), Speicherfehler außer Kollisionen werden geworfen. Den Filter „nur Zuordnungen dämpfen Zuordnungen“ habe ich
  wieder entfernt: ein Wort steht nur an einem Turm, wenn es heute schon richtig zugeordnet wurde, der Filter änderte also
  nie etwas, und ein Test dazu hätte nie rot werden können.
- **2026-11-30** — Belege Etappe 1: volle Suite 2962/2962 grün (Release), davon `TowerUpgradeTests` 27 Fälle. Defektinjektion: 21 Eingriffe (Schwelle 24/26,
  Punktetabelle vertauscht, Abbruchregel, Verbrauch, Mindestwörter, Hilfe zurück, jede Antwort zählt, Schreibzeit zählt,
  Wissensgrad-Deckel, Truhe/Mission zählen Schreiben, Platz überschreibbar, Laufende, Wortprüfung bei Antwort und Hilfe,
  Verlassen bucht nichts, Schließen ohne Stempel, Buchstaben für jedes Wort): jeder macht mindestens einen Test rot.
  Migrationsprobe gegen eine Kopie von `pugling.db.bak-auto-20261130-073527` (Stand `FeedbackPracticeAnswer`):
  `SchulZugang`, `TagesaufgabeGestrichen`, `TowerUpgrade` laufen durch, 31 Läufe und 708 Lauf-Wörter bleiben, die neuen
  Spalten leer. HTTP-Durchstich gegen die Kopie (Testjunge, Access Unit 1, echte Buchwörter wie „betteln (um)“): fünf
  Wörter an Turm 0, Kästchen-Hilfe beendet die Runde wie entschieden (3 + 4 × 5 < 25), Wissensgrad 40 → 60; zweite Runde
  frei geschrieben: 25 Punkte, Turm Stufe 2, Wortzähler 0.
  **Offen für die Abnahme der Story:** Etappe 2 (Tastatur und Schreibmaske im Spiel), Etappe 3 (Wachstum umbauen,
  Stufenfolge Punkt 11) und die Handy-Runde. Die Stufe bleibt `in-arbeit`.
- **2026-11-30** — **Etappe 2 (Spiel: Tastatur und Schreibmaske) gebaut**, gegen `FakeApi`:
  - Reine Klassen ohne Szene: `KeyLayout` (QWERTZ in zwei Daumenhälften, alle Buchstaben der Sprache; Französisch dazu
    ç, œ und die Akzent-Tasten ´ ` ^ ¨ als tote Tasten; Englisch/Latein Apostroph, Bindestrich, Leertaste), `WordInput`
    (Akzent + Buchstabe, Kästchen nehmen nur Buchstaben und nicht mehr als Kästchen), `LetterTiles` (Buchstaben-Hilfe,
    jede Kachel einmal). Die Belegung kommt aus der Vorlesesprache der Wörter des Laufs.
  - `WritingMask` (ui/writing_mask.gd): ganzer Bildschirm, oben Bedeutung, Punkte, Geschriebenes und Urteil, darunter die
    geteilte Tastatur; „Hilfe“ schaltet frei → Kästchen → Buchstaben (die Buchstaben nur, wenn der Server das Wort
    mischbar nennt). Das Lösungswort sieht die Maske erst im Ergebnis. „Fertig“ sperrt vor dem ersten `await`
    (Doppeltipp sendet einmal).
  - API: `assign` trägt optional `slot`, dazu `towers`, `start_upgrade`, `ease_upgrade`, `answer_upgrade`,
    `cancel_upgrade` in `Api`, `TowerServer` und `FakeApi` (die die Server-Regeln nachspielt), deutsche Texte für
    `tower_upgrade_not_ready`/`tower_upgrade_none`.
  - Level: `Level.open_upgrade(tower)` hält das Level an wie die Pause (kein Heartbeat, keine Spielzeit, Skelette stehen),
    ohne Pausemenü; die Zurück-Taste verlässt die Runde; die Burg lässt sich nicht verbessern
    (`Towers.slot_of`). Den Knopf „Verbessern“ und das Senden des Platzes beim Zuordnen verdrahtet Etappe 3.
  - Belege: Regeltests (`test_key_layout.gd`, 9 Fälle), neuer Smoke `smoke_writing.tscn` (jede Hilfe, Akzent, Kästchen
    ohne Leerzeichen, ice-cream ohne Buchstaben-Hilfe, Doppeltipp, bestanden, zu wenig Wörter, Abbrechen, Tastatur je
    Sprache und geteilt), Level-Szenario `_writing_holds_the_level`. Rote Probe: 10 Eingriffe, jeder rot. Unterwegs
    gefunden: der erste Smoke-Lauf meldete trotz Skriptfehler „0 Abweichungen“ (jetzt zählt er Engine-Fehler wie der
    Testläufer), und `UiDriver.press` drückt auch gesperrte Knöpfe, so dass ausgegraute „Hilfe“/„Fertig“ grün
    durchgingen (Fehler behoben, der Smoke drückt nur noch freie Knöpfe). Tastengröße bei 1600 × 720 (Seitenverhältnis
    des Xiaomi) etwa 85 px logisch, rund 128 px am Gerät – die Handy-Runde muss zeigen, ob das trifft.
- **2026-11-30** — Punkt 11 im Gespräch entschieden: **jedes Upgrade gleich** (5 Wörter, 25 Punkte), Variante A von
  drei (B: +1 Wort je Stufe, C: B mit Deckel bei 8). Grund: 35 Wörter bis zum Meisterturm liegen nah an den heutigen
  etwa 40, eine Schreibrunde bleibt etwa eine Minute; nachjustiert wird nach der Handy-Runde (Werte in einer Tabelle).
  Die Ränge zählen weiter alle erhaltenen Wörter, nicht nur die unverbrauchten.
- **2026-11-30** — **Etappe 3 (Spiel: Wachstum umbauen) gebaut:**
  - `TowerLevel.by_writing`: Wörter und Abschüsse zählen weiter (die Ränge brauchen Wörter), heben aber keine Stufe; die
    Stufe kommt aus dem Server-Ergebnis (`upgraded`), nur aufwärts. Der Ring um die Stufe füllt sich mit den Wörtern
    bis zur nächsten Runde. Die Burg wächst wie bisher (Annahme bestätigt).
  - Rückfall: Kennt der Server keine Upgrades (`GET …/towers` schlägt fehl, so der heutige Heimnetz-Stand), wachsen die
    Türme wie bisher. Der Level-Smoke spielt die zweite Karte gegen einen solchen Server.
  - Zuordnen sendet den Platz (`Towers.slot_of`), die Antwort liefert die Wortzahl des Turms. Über einem bereiten Turm
    wippt „▲ Verbessern“, am Turm steht der Knopf „Verbessern“ links neben „geben“ (nicht an der Burg). Ein bestandenes
    Upgrade hebt die Stufe, zählt als Turmstufe, spielt die Fanfare und meldet „Turm steigt auf Stufe N!“ bzw. den neuen
    Rang groß. Die Rückmeldung zu einem richtigen Wort zeigt „Wörter 3/5“ bzw. „Turm kann verbessert werden!“.
  - Belege: Regeltests 119 (davon 5 neu zum Schreib-Wachstum), Level-Smoke voll grün, rote Probe 8/8 (drei Eingriffe überlebten zuerst – kein Rückfall, Zählung nicht übernommen, Burg bereit – und bekamen eigene Prüfungen), Level-Szenario `_upgrade_at_tower` (Zeichen, Knopf nur am
    bereiten Turm, zwei Runden bis Stufe 3 = Steinturm mit Banner), angepasst: `_play_to_goal` (ein Wort hebt keinen
    Turm, der Platz geht mit), `_tower_ranks`, `_waves`. Fallstricke: ein `const Array[PackedStringArray]` aus
    Array-Literalen liefert in einer typisierten Schleife `pair[0] == ""`; ein Regeltest, der `LevelFeedback` nennt, lädt
    die Level-Szenen in den Testläufer, der dann beim Beenden in etwa jedem zweiten Lauf abstürzte (Exit 139, gemessen
    6/6 gegen 0/6).
  - **Nicht geprüft:** das wippende Zeichen über dem Turm (nur gezeichnet, kein Test sieht es), das Spielgleichgewicht
    ohne Wachstum durch Abschüsse, die Tastengröße am Gerät. Das gehört in die Handy-Runde.
- 2026-11-30 · Entscheidungen 2, 3 (Schwelle), 5 (Teil „verwirft") und 6 sind durch
  [B-1245](B-1245-turmspiel-upgrade-ab-vier-woertern-ohne-abbruch.md) ersetzt: ab 4 Wörtern, 20 Punkte über alle Wörter,
  kein vorzeitiges Ende, nur frei Geschriebenes wird verbraucht, neuer Versuch erst nach neuem Wort. Die Handy-Prüfliste
  oben nennt noch „5 Wörter"/„25": bei der Handy-Runde mit den neuen Werten lesen.
- 2026-11-30 · **Abgenommen.** Handy-Runde (Rollengang) am Xiaomi gegen den Heimnetz-Server (neu gestartet 21:42, mit
  den Upgrade-Endpunkten), APK frisch gebaut 21:51 aus `e2fbe48e`. Vorher hat `tests/smoke_export.sh` das exportierte
  Paket gespielt: `smoke_screens`, `smoke_writing`, `smoke_level` mit je 0 Abweichungen. Die Prüfliste wurde mit den
  Werten aus B-1245 gelesen (ab 4 Wörtern, 20 Punkte), und der Vater meldete: „Alles gut“, ohne Befund. Review lief
  vorher (`78d7667c`, `7f15f72a`). Commits: `05c252e0`, `8408d677`, `6e6e234a`, `15f2acdd`, dazu die Folge-Commits
  `7ff1c457`, `21912442`, `4431ae17`.
