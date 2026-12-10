# PM-Sitzung: Nachtlauf Spur b – das Kind fragt, der Vater antwortet (B-586)

**Datum:** 2026-12-09  ·  **Moderation:** PM (autonomer Nachtlauf, Spur b)
**Teilnehmer:** Creator · Vater (Supervisor) · Sohn (~11, Student) · Entwickler
**Ziel:** B-586 bauen und abnehmen – Antwort des Vaters auf eine Frage/Meldung des Kindes, ohne Lösungskanal im Test.

Rahmen: autonomer Backlog-Lauf im Worktree `claude/nachtlauf-2026-12-09-b-398da4`, beauftragt von der Orchestrierung
(vier parallele Spuren a–d). Nur B-586 (`geschaetzt`, `Wunsch`, alle Entscheidungen samt Z1–Z3 vom Nutzer bestätigt) und
Review-Funde dazu (Ids B-1580…B-1589). Nicht pushen, nicht nach `main` mergen. Reviere der anderen Spuren: a = Sohn-
Übungsseite/Tagesliste/Truhe, c = Hausaufgaben-Fotos, d = Tipp/Formel/Lückentext.

## Runde 1 — Vorstellung & Feedback

Kein eigener Rollengang vorab: der Lauf ist auf eine fertig gegrillte Story beauftragt. Die Rollensicht steht in der
User Story von B-586 (Sohn: „einen Satz an meinen Vater schreiben und seine Antwort wiederfinden"; Vater: „Frage samt
Karte, Lösung und letzter Antwort sehen und kurz antworten").

## Sprint 1 — Ziel & Umfang

**Sprint-Ziel:** Der Sohn liest auf seiner Startseite die Antwort, die der Vater im Vater-Web auf seine Frage zu einer
Karte geschrieben hat – aber nie, solange er einen Test zu dieser Übung offen hat.

**Umfang:** B-586.

**Entwickler-Brief:**

- **Ist-Stand neu gelesen (2026-12-09).** `TestRunningAsync`/`feedback_during_test` gibt es nicht mehr (B-685). Der
  Verlaufseintrag der Story verbietet, die Prüfung „offener Versuch von heute" **beim Melden** zurückzubringen – das war
  der Defekt von B-685 (eine Absage an eine harmlose Meldung). Entscheidung 4 von B-586 (vom Nutzer bestätigt) verlangt
  dagegen, den **Antworttext** zurückzuhalten, solange ein Test des Kindes auf derselben Übung läuft. Beides passt
  zusammen: `Create` bleibt ohne Sperre, die neue Sperre verweigert nichts, sie hält nur einen Text im Abruf zurück.
  Ein mit „Später" verlassener Test von heute **ist** ein laufender Test im Sinn der Sperre – der Server setzt ihn am
  selben Tag fort (`PositionTestsController.Start`, Resume). Gerade dort wäre der Text ein Lösungskanal.
- **Quelle der Wahrheit:** `ExerciseFeedback` bekommt `ReplyText`, `RepliedAt`, `RepliedByAdultId` (nullable, FK
  `SetNull` → `Adult`). Migration `FeedbackReply` hängt hinter `20261203205843_TippAbruf`; Bestandszeilen bleiben ohne
  Antwort. (Spur c legt evtl. parallel eine Migration an – der Merge ordnet die Kette.)
- **Senken:**
  1. Lesen: `ExerciseFeedbackService.NoticesAsync` – liefert `ReplyText`, bei laufendem Test `null` plus
     `ReplyWaiting = true`. Die Sperre ist **eine** Funktion (welche Übungen hat das Kind gerade im Test), die auch die
     zweite Senke benutzt.
  2. Schreiben: `…/feedback-notices/{id}/seen` – darf eine zurückgehaltene Antwort **nicht** verschlucken (sonst
     tippt das Kind „OK" auf „erledigt" und sieht die Antwort nie). Neu: `409 feedback_reply_pending`.
  3. Betreuer-Sicht `ListAsync`: zeigt `ReplyText`, `RepliedAt`, `RepliedByName`, `ReplySeenAt`.
- **Nachbarn (Retro 2026-12-03):**
  - *Andere Schreiber der Felder:* nur `PATCH supervisor/feedback/{id}` (über `SetStatus`/`JudgeAsync`). „Wieder
    öffnen" verwirft die Antwort (wie das Urteil); `SeenByChildAt` setzen `SetStatus` (zurück) und `Seen` (setzen) –
    eine neue/ersetzte Antwort setzt `SeenByChildAt` zurück, damit das Kind sie sieht, auch wenn es „erledigt" schon
    quittiert hatte.
  - *Andere Zurückhalter an derselben Ausgabe:* keiner in `NoticesAsync`; das Lösungsfeld-Tor sieht `ReplyText` nicht
    (eigener Test, AK 5).
  - *Lazy aufgebaute Vorbedingung:* keine (kein Schnappschuss je Tag beteiligt).
- **Regeln im PATCH:** `ReplyText` nur mit `Status = Done` (sonst `validation_error`), getrimmt, nicht leer, ≤ 500
  Zeichen; erste Antwort gilt für alle Betreuer; ein anderer Betreuer → `409 feedback_replied`; der Antwortende ersetzt
  nur vor `seen`, danach `409 feedback_replied`. Gleichzeitige Antworten: der bedingte Claim in
  `FeedbackCorrectionService.ClaimAsync` prüft zusätzlich Antwortenden und `SeenByChildAt` des Lesezeitpunkts.
- **Bau-Sperren:** Z1 keine Pflicht-Aussetzung, Z2 keine Münzen, Z3 nur `Roles.Supervisor` antwortet (kein Lehrer-Konto).
- **Tor-Checkliste:** zwei neue Fehlercodes → `GERMAN_PROBLEM_TEXT` (`frontend/src/lib/api.ts`); keine neue Route
  (nur Felder) → keine `EndpointCoverageGuard`-Ratsche; kein neuer Routenparameter-Typ; kein Datum in einer Meldung;
  G2-Zeile `ExerciseFeedback.RepliedByAdultId = SetNull` in `SchemaGuardTests`; `docs/openapi/v1.json` und
  `docs/api-examples` neu erzeugen (`RepliedAt` maskieren).
- **Testweg:** `ExerciseFeedbackTests` (AK 1–8, AK 5 mit offenem Versuch auf einer **zweiten** Position derselben
  Übung), `FeedbackReplyMigrationTests`, Vitest für `VaterRueckmeldungen` und `KartenMeldung`, E2E
  `rueckmeldung.spec.ts` erweitern; danach Rollengang Vater → Sohn am Kopie-Server.

## Iteration 1 — umgesetzt

**Backend (API-First):**

- Migration `20261209233420_FeedbackReply` (hinter `20261203205843_TippAbruf`): `ExerciseFeedbacks.ReplyText`
  (Freitext-Konvention 2000, API-Grenze 500), `RepliedAt`, `RepliedByAdultId` (FK `SetNull` → `Adults`, Index),
  `ReplySeenAt`. Rein additiv, nichts wird nachgefüllt; an der Kopie der echten DB geprobt (unten).
- Vertrag additiv: `UpdateFeedbackDto.ReplyText`; `FeedbackNotice.ReplyText`/`RepliedAt`/`ReplyWaiting`;
  `FeedbackResponse.ReplyText`/`RepliedAt`/`RepliedByName`/`ReplySeenAt`/`RepliedByMe`; `…/seen?repliedAt=`.
  Drei neue 409-Codes: `feedback_replied`, `feedback_reply_pending`, `feedback_reply_changed`.
- `ExerciseFeedbackService`: `CheckChange` prüft die Antwort (nur mit Done, nicht leer, ≤ 500, erste gilt, nur der Autor
  ersetzt, und nur bis `ReplySeenAt`), `SetStatus` schreibt sie (setzt den Hinweis zurück; „wieder öffnen" verwirft sie
  samt `ReplySeenAt`). `ExercisesUnderTestAsync` + `ReplyHeldBack` sind die **eine** Sperre für beide Senken:
  `NoticesAsync` (Text `null`, `ReplyWaiting`) und `…/seen` (`409 feedback_reply_pending`).
  `FeedbackCorrectionService.ClaimAsync` hält beim Antworten zusätzlich `RepliedAt` und `ReplySeenAt` des Lesestands.
- `…/seen` quittiert nur die gezeigte Antwort: `repliedAt` muss dem Stand entsprechen (fehlt er, darf es keine Antwort
  geben), sonst `409 feedback_reply_changed`; das Schreiben ist an `RepliedAt` bedingt.
- `Create` (Melden) bleibt ohne Test-Sperre (B-685).

**Frontend:** Vater-Web `VaterRueckmeldungen`: Spalte „Antwort an das Kind" (Feld je Meldung mit eindeutigem Label,
gesperrt während der Anfrage); die Antwort geht mit „Erledigt"/„Berechtigt"/„Abgewiesen" mit; an einer erledigten Meldung
„Antwort senden" nur für die eigene, ungelesene Antwort (`repliedByMe`); eine abgewiesene Antwort lädt die Liste neu und
behält den Entwurf. Sohn-App `MeldungsHinweis`: Antworttext im Hinweis, Quittung mit `repliedAt`, nach einer abgelehnten
Quittung neu laden; ein zurückgehaltener Hinweis steht hinter den übrigen, sagt „sobald du den Test … abgegeben hast" und
hat kein „Alles klar". Texte: `GERMAN_PROBLEM_TEXT` für alle drei Codes, die beiden Kind-Codes zusätzlich in
`PROBLEM_KEYS` + i18n (de/en).

## Review — pugling-reviewer

Fünf Funde, alle eingearbeitet:

1. 🟡 Ein neues Urteil nach dem Lesen setzte `SeenByChildAt` zurück – die gelesene Antwort wurde dadurch wieder ersetzbar
   (zweistufiger Umweg). Fix: eigene Spalte `ReplySeenAt`, „gelesen" hängt nicht mehr am Hinweis. Test
   `Neues_Urteil_macht_eine_gelesene_Antwort_nicht_ersetzbar`.
2. 🟡 Eine zwischen Zeigen und „Alles klar" ersetzte Antwort galt als gelesen. Fix: `…/seen?repliedAt=` + bedingtes
   Schreiben. Test `Ersetzte_Antwort_wird_nicht_ungesehen_quittiert`.
3. 🟡 Der Claim prüfte `SeenByChildAt` statt des Lese-Stands der Antwort. Fix mit 1. Tests `Gleichzeitige_zweite_Antwort…`,
   `Gleichzeitig_gelesene_Antwort…` (je eine Hälfte des Claims).
4. 🟢 Formatierung (zusammengeklebte Kommentarzeile), 🟢 Kurzschluss im `seen` (Sperre nur mit Antwort abfragen).

## Review — frontend-reviewer

1. 🔴 `seen` ohne `repliedAt` übersprang den Vergleich: Hinweis ohne Antwort gezeigt, Vater antwortet, „Alles klar" →
   die neue Antwort galt als gelesen. Fix: fehlender Wert heißt „keine Antwort gezeigt". Test
   `Antwort_nach_dem_Zeigen_wird_nicht_ohne_Zeigen_quittiert`.
2. 🟢 `de.ts`/`en.ts` kamen mit umgeschriebenen Zeilenenden (≈ 1 500 Zeilen Rauschen). Aus `HEAD` neu aufgebaut, Diff +4 je
   Datei.
3. 🟡 Die beiden Kind-Codes fehlten in `PROBLEM_KEYS` – das Kind las den englischen Server-Satz. Fix + `it.each` in
   `arcadeSpielweg.test.tsx`.
4. 🟡 Das Vater-Web bot an der ungelesenen Antwort eines **anderen** Betreuers ein Ersetzen-Feld an, das der Server abweist.
   Fix: `FeedbackResponse.RepliedByMe` (je Leser), Feld nur für die eigene; nach einer Abweisung neu laden.
5. 🟢 Gleichlautende `aria`-Labels je Zeile → „Antwort an {Kind} zu „{Karte}"". Eingearbeitet.
6. 🟢 ohne Zählung, nicht eingearbeitet: „Wieder öffnen" verwirft eine Antwort ohne Rückfrage (Verhalten wie
   Entscheidung 3, Rückfrage wäre Produktfrage → [B-1580](backlog/B-1580-wieder-oeffnen-verwirft-antwort-ohne-rueckfrage.md));
   E2E wählt die Zeile per Filter statt Index (bereits so), `SohnHome.test` unverändert (der Hinweis ist dort eingebettet,
   geprüft in `KartenMeldung.test`).

**Zähler Freigabe 3 (`docs/nachtlauf.md`):** 🟡/🔴 mit Code-Änderung: Backend 1, 2, 3 + Frontend 1, 3, 4 = **6 > 5**. Die
Nacht endet nach diesem Sprint: die bekannten Funde sind behoben und nachgemessen, eine neue Review-Runde startet nicht,
und es wird keine weitere Story begonnen.

## Verifikation

- **Suite** `dotnet test Pugling.sln -c Release` aus dem Worktree: 3 455 grün, 5 rot (`VorbereitungObenTests`,
  `duplicate column name: RepliedAt`). Ursache war nicht B-586: die Klasse nutzt eine nackte
  `WebApplicationFactory<Program>` und damit die liegen gebliebene `bin/Release/net10.0/pugling.db`, die noch meine
  verworfene Migration `20261209223601_FeedbackReply` trug. Datei gelöscht, die fünf Tests auf demselben Build grün →
  **3 460 / 3 460**. Revier Spur a (B-1563), darum nicht angefasst, sondern als [B-1581](backlog/B-1581-vorbereitung-oben-tests-schreiben-in-die-standard-db.md) abgelegt.
- **Vitest** 166 Dateien, **1 892 grün**; `tsc -b` sauber (nach `gen-contract`).
- **E2E** volle Suite auf 5232/5182: **226 passed, 1 skipped** (`tagesplan-schatten`, überspringt vor 6 Uhr deutscher Zeit
  bewusst), 19,6 min. `rueckmeldung.spec.ts` trägt den Durchstich Vater antwortet → Sohn liest, und die Sperre während
  eines offenen Tests.
- **Mutanten-Probe** (`.claude/scripts/mutant-probe.py`, Debug, Datei in `lauf-b/`): 41 Zeilen, alle rot; zwei erst nach
  Nachbesserung (M27 brauchte den Fall „gelesen, wieder geöffnet, neu beantwortet", M20 eine kompilierende Form). Tabelle
  und Fall-Zuordnung im Verlauf von B-586.
- **Migration** `20261209233420_FeedbackReply` zweimal an einer frischen Kopie der echten DB geprobt
  (`kopie-server.sh`, :5222): eingespielt, 15 Rückmeldungen unverändert (3 erledigt), alle neuen Spalten leer. Der FK
  lässt EF die Tabelle `ExerciseFeedbacks` neu aufbauen (Warnung „cannot be executed in a transaction") – Daten blieben
  vollständig.

## Runde 2 — Re-Review / Abnahme (Rollengang an der Kopie, :5222 + Vite :5192)

Server nach der letzten Code-Änderung neu gestartet (frische Kopie).

- **Vater — abgenommen.** Im Vater-Web unter Rückmeldungen (Friedrich) die echte Frage „Wo ist der Fehler?" zu
  „python → Python" beantwortet („Nur der erste Buchstabe: im Buch steht Python mit großem P.") und mit „Erledigt"
  abgeschickt; Meldung „…das Kind bekommt einen Hinweis mit deiner Antwort." Nach dem Lesen des Kindes zeigt die Liste
  „Papa · vom Kind gelesen", ein Ersetzen wird mit `feedback_replied` abgewiesen.
- **Sohn — abgenommen.** Startseite oben: „Deine Meldung zu „python" wurde erledigt ✓ – Die Antwort: …" mit „Alles
  klar". Test derselben Übung gestartet → der Hinweis sagt nur „Es gibt eine Antwort für dich – du liest sie, sobald du
  den Test zu dieser Übung abgegeben hast", ohne Text und ohne Knopf (API: `replyText: null`, `seen` → 409
  `feedback_reply_pending`). Test abgegeben → Antwort wieder da, „Alles klar" quittiert sie einmal.
- **Creator — Regressionszeuge:** kein Creator-Pfad im Diff; Suite und E2E grün, `rueckmeldung.spec.ts` Schritt 3
  (Zählung der Meldungen an der eigenen Übung) grün.

## Retrospektive

**Nachschau:** B-767 (letzte abgenommene Story aus dem Revier Rückmeldung vor diesem Lauf) nachgesehen – kein neuer
Defekt; B-971 war ein Review-Fund desselben Sprints, B-1029 ist abgelegt. `nachgeschaut: 2026-12-10` gesetzt.
Index: Nachgeschaut: 636 von 731 abgenommenen (nach Abnahme B-586; 104 offen, 79 verworfen).

**Was die eigenen Tore durchgelassen haben:**

- Der **zweistufige Umweg** (neues Urteil setzt „gesehen" zurück → gelesene Antwort wieder ersetzbar) und die **ersetzte
  Antwort, die ungesehen als gelesen galt**: beide fand erst der `pugling-reviewer`. Der Entwickler-Brief hatte die
  Nachbarn benannt (`SetStatus`, `Seen`), aber „gelesen" an den Hinweis gehängt statt an die Antwort.
- Das **fehlende Echo** (`seen` ohne `repliedAt`) – ein optionaler Parameter als „nicht prüfen" gelesen – fand erst der
  `frontend-reviewer`, über die Sicht des Clients.
- Zeilenenden: `de.ts`/`en.ts` wurden vollständig auf CRLF umgeschrieben; aufgefallen erst im Review am Diff-Umfang.
- Von außen: die liegen gebliebene Test-DB (B-1581) – ein Tor in fremdem Revier.

**Der eine Mechanismus:** eine Regel in `backend/CLAUDE.md` (C#-Handwerk, lädt bei jeder Backend-Arbeit): ein Echo des
Clients heißt ohne Wert „nichts gezeigt", nie „nicht prüfen". Kein Tor: die Form „optionaler Vergleichswert" ist
reflexiv nicht erkennbar, ohne jeden optionalen Query-Parameter zu treffen. `context-budget.sh` danach: `backend/CLAUDE.md` bleibt im Budget; über Budget stehen wie vor dem Sprint `Pugling.Api/CLAUDE.md`, `frontend/CLAUDE.md`, `MEMORY.md`, `pm-loop/SKILL.md` und der README-Regeltext – nicht von dieser Änderung, darum nichts verschoben.

**Bewusst ungedeckt:** das bedingte Schreiben in `seen` (`RepliedAt == answered`) schützt nur das Rennen innerhalb eines
Requests – in-process nicht erzeugbar, ungemessen. Die Sperre hängt an der Übung, nicht an der Vokabel (eine Antwort zu
„python" kommt während eines Tests einer *anderen* Übung mit demselben Wort an) – innerhalb von Entscheidung 4, als
Frage an den Vater unten.

**Halt der Nacht:** Zähler Freigabe 3 = 6 > 5 (siehe Review). Nach diesem Sprint endet der Lauf; keine weitere Story.

## Abschlussbericht

- **Abgenommen:** B-586. **Angehalten:** keine. **Neu abgelegt:** B-1580 (`Frage`, Rückfrage beim Wiederöffnen),
  B-1581 (`Defekt`, Revier Spur a).
- **Branch:** `claude/nachtlauf-2026-12-09-b-398da4`, letzter Commit siehe `git log` (Commit „B-586: …"), ungepusht,
  nicht nach `main` gemergt.
- **Tests:** Suite 3 460 grün (5 davon nach Löschen der Alt-DB nachgelaufen), Vitest 1 892 grün, E2E 226 passed /
  1 skipped, Mutanten 41/41 rot.
- **Migration:** `20261209233420_FeedbackReply` (hinter `20261203205843_TippAbruf`), an der Kopie geprobt; baut
  `ExerciseFeedbacks` neu auf. Beim Merge mit anderen Spuren, die eine Migration anlegen: Kette linear verlängern,
  `PuglingDbContextModelSnapshot.cs` beachten.
- **Fragen an den Vater:**
  1. Soll die Antwort auch dann zurückgehalten werden, wenn das Kind einen Test einer *anderen* Übung mit derselben
     Vokabel schreibt? (Heute: Sperre je Übung samt Stufenpfad.)
  2. B-1580: Soll „Wieder öffnen" an einer beantworteten Meldung nachfragen – oder die Antwort behalten?
