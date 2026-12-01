---
tags: [typ/story, status/abgenommen, bereich/gamification, rolle/supervisor]
aliases: [Münzen einziehen, Vater-Abzug]
status: abgenommen
prio: P2
art: Wunsch
groesse: M
wo: beides
migration: nein
vertragsbruch: nein
quelle: "Vater, 2026-12-01 (pm-loop-Aufruf): Kinder spielten das Wochenende über am Handy/Computer ohne Freigabe; er will Münzen direkt einziehen statt Schulden hinterherzulaufen"
unverifiziert: false
wartet_auf: "Vater: einmal auf der echten Instanz einziehen (nach dem Heimnetz-Neustart) und prüfen, ob es sich richtig anfühlt"
nachgeschaut: "2026-12-01"
grund: ""
ersetzt_durch: []
---

# B-1302 · Der Vater zieht Münzen direkt ein (Gerätezeit ohne Freigabe)

Der Stick der App trifft nur verpasste Lernpflichten. Spielen die Kinder ohne Freigabe am Handy oder Computer,
hat der Vater keinen Weg im Vater-Web, dafür Münzen abzuziehen; er müsste Schulden hinterherlaufen. Gewünscht
ist ein direkter Einzug mit Grund, der im Verlauf des Kindes steht.

## User Story

Als **Vater** möchte ich einem Kind im Konto Münzen mit einem Grund („Handy ohne Freigabe") sofort abziehen,
damit ich Verstöße gegen die Gerätezeit nicht per Absprache und Schuldenliste nachhalten muss.

Als **Sohn** möchte ich im Verlauf sehen, wofür mir Münzen abgezogen wurden, damit der Abzug nachvollziehbar
und nicht willkürlich wirkt.

## Ist-Stand am Code

(Gelesen am 2026-12-01 gegen den Quellcode der Branch `turmspiel-gdscript`; nicht gegen die laufende App gewalkt.)

- **Der Abzug geht per API schon.** `POST supervisor/children/{childId}/points` bucht den Betrag unverändert
  als `PointKind.Manual` (Münzen) bzw. `ManualGems`: `Controllers/Supervisor/ChildrenController.cs:375-388`.
  Der Vertrag ist `PointsEntryDto(int Amount, string Reason, Currency Currency)`
  (`Pugling.Contracts/Supervisor/ChildDtos.cs:82`) ohne Prüfung; das Vorzeichen entscheidet. Die Klasse ist auf
  `Roles.Supervisor` gegated und trägt den `ChildOwnershipFilter` (`ChildrenController.cs:20-21`), der Einzug
  trifft also nur eigene Kinder.
- **Keine Zusicherung deckt den Abzug.** Alle Tests, die `/points` aufrufen, buchen positive Beträge
  (`PflichtMalusTests.cs:85`, `:441-445`, `PuglingClientTests.cs:165`, `HausaufgabenTests.cs:304`); ein Test mit
  negativem `amount` ist nicht gefunden (Suche nach `amount = -`, `Amount: -`, `PointsEntryDto(-`).
- **Das Vater-Web bietet nur Verschenken.** `GrantForm` weist Beträge ≤ 0 ab
  (`frontend/src/vater/VaterKonto.tsx:101`), Überschrift „Verschenken" (`:113`), Hilfetexte „gutschreibt" /
  „verschenken" (`frontend/src/lib/fieldHelp.ts:550-560`). Der Client heißt `grantPoints`
  (`frontend/src/lib/api.ts:951-954`) und trägt den Kommentar „negativ = abziehen", den kein UI nutzt.
- **Das Konto-Verlaufslabel passt nicht zum Abzug.** `Manual` heißt in Vater- und Sohn-Chrome
  „Papa-Buchung" (`frontend/src/lib/labels.ts:9`, `frontend/src/i18n/de.ts:198`); „From dad" in
  `i18n/en.ts:183`. Ein Abzug und ein Geschenk tragen dieselbe Art, nur das Vorzeichen trennt sie.
- **Ein Abzug zählt nicht als „verdient".** `EarnedCoins` summiert nur positive Einträge und nimmt `Manual`
  aus (`Services/Shared/WalletService.cs:49-50`, `:97-99`): Wochenvergleich, Tageszahl des Vaters und
  Sparziel-Rechnung (`SavingsGoalService.cs:101`) bleiben vom Einzug unberührt.
- **Schuld ist erlaubt.** `BalancesAsync` summiert alle Münzarten ohne Untergrenze
  (`WalletService.cs:23-34`); der Malus lässt ausdrücklich Schuld zu (`backend/Pugling.Api/CLAUDE.md`,
  „Services → PositionProgressService"). Ein Einzug über den Saldo hinaus ergäbe also heute ein Minus ohne Fehler.
- **Die Wallet-Invariante gilt für `AddPoints` nicht.** Jede andere Stelle, die den Saldo bewegt, hebt
  `child.ConcurrencyStamp` an, auch reine Gutschriften (`HomeworkService.cs:110-112`, `MixedReviewService.cs:290-292`);
  `AddPoints` lädt das Kind gar nicht und bumpt nichts (`ChildrenController.cs:378-388`). Ein Einzug neben
  einem parallelen Kauf würde die Prüfung „genug Münzen" des Kaufs (`ShopService.cs:273-276`) nicht
  serialisieren. Nicht reproduziert; als Fehlerbild nur hergeleitet.
- **Vater-Kauf und -Einlösung.** Der Shop-Kauf ist kindseitig. Der Vater kann nur Inventar des Kindes
  einlösen (`ShopController.cs:458-470`, UI `VaterShop.tsx:572-650`); einen Kauf im Namen des Kindes gibt es nicht
  (nicht gefunden in `ShopController.cs` und `VaterShop.tsx`).

## Die echte Lücke

Nicht „es fehlt ein Abzug": der Abzug existiert in der API. Es fehlen
(1) ein Weg im Vater-Web, der ihn als **Einzug** benennt und nicht als Geschenk,
(2) die Wallet-Invariante und eine Betragsprüfung am Endpunkt, sobald er abbucht, und
(3) ein Test, der den negativen Fall überhaupt trägt (heute kann ihn keine Änderung rot machen).
Der vom Vater zusätzlich genannte „Kauf für die Kinder" ist ein anderer Weg und hängt an Offene Punkte 1.

## Offene Punkte

Alle am 2026-12-01 im Dialog entschieden (Entscheidungen 1-8).

1. ~~Kaufen für das Kind oder einfach einziehen?~~ → Entscheidung 1.
2. ~~Minus erlaubt?~~ → Entscheidung 2.
3. ~~Eigene Buchungsart?~~ → Entscheidung 3.
4. ~~Betragsgrenzen.~~ → Entscheidung 4.
5. ~~Grund Pflicht beim Einzug?~~ → Entscheidung 5.
6. ~~Schnellwahl „1 h Handy = X Münzen"?~~ → Entscheidung 6.
7. ~~Wer sieht den Einzug?~~ → Entscheidung 7.
8. ~~Mehrere Supervisor.~~ → Entscheidung 8.

## Entscheidungen

1. **Nur der Abzug, kein Vater-Kauf.** Die Gerätezeit wird dem Kind nicht „verkauft", sondern abgezogen; das
   Einlösen aus dem Inventar (`ShopController.cs:458-470`) bleibt unverändert. Kosten: der Vater kann Gerätezeit
   nicht als bezahlte Einheit im Inventar des Kindes führen; wer das will, braucht eine eigene Story mit Bestand,
   Aktivierung und ausstellergebundenen Käufen.
2. **Minus erlaubt**, wie beim Malus („Schuld erlaubt"). Folge: der Einzug trifft auch ein leeres Konto, das ist der
   Anlass der Story. Kosten: ein Tippfehler wird eine Schuld, die der Vater per Verschenken zurückgibt; dagegen
   stehen Entscheidung 4 und die Rückfrage vor dem Buchen.
3. **Bei `PointKind.Manual` bleiben.** Geschenk und Einzug unterscheidet das Vorzeichen, der Grund trägt die
   Erklärung. Folge: keine Migration, kein neuer `CoinKinds`-Eintrag, `EarnedCoinKinds` unberührt (ein negativer
   Eintrag zählt dort ohnehin nicht, `WalletService.cs:97-99`). Kosten: keine Auswertung „eingezogen diese Woche"
   ohne Vorzeichen-Filter; spätere eigene Art lässt die alten negativen Zeilen bestehen.
4. **Betrag −1000…1000, 0 abgewiesen,** `ApiErrors.ValidationError` (englische Meldung), für **beide** Richtungen
   und beide Währungen, gleiche Größe wie `MaxPenaltyPerTask` (`ChildrenController.cs:46`). Folge: auch das
   Verschenken ist jetzt begrenzt. Kosten: ein Geschenk über 1000 braucht mehrere Buchungen; ein Vertragsbruch im
   strengen Sinn (Verhalten ändert sich), aber nur für Beträge, die kein Client bucht.
5. **Grund ist Pflicht bei negativem Betrag,** am Server (`validation_error`, leer oder nur Leerraum) **und** im
   Formular (Knopf `disabled`, Label mit `<Pflicht />`). Beim Geschenk bleibt er optional. Folge: in der
   Sohn-Historie steht beim Abzug nie „Geschenk vom Papa". Kosten: ein weiterer Fall im Endpunkt und im Test;
   bestehende Aufrufer mit negativem Betrag ohne Grund (keiner in den Tests gefunden) bekommen `400`.
6. **Keine Schnellwahl, kein Tarif.** Freies Betragsfeld. Folge: keine Einstellung, keine Migration. Kosten: der
   Vater tippt Betrag und Grund jedes Mal; ein Tarif „1 h Handy" wird eine eigene Story, wenn die echten Beträge bekannt sind.
7. **Sichtbar nur im Verlauf** (`student/me/points/entries`), keine Arcade-Meldung. Folge: keine „gelesen"-Markierung,
   keine i18n-Texte für eine Meldung. Kosten: ein Kind, das sein Konto nicht öffnet, merkt den Abzug erst am Kontostand.
8. **Gemeinsames Wallet hinnehmen, der Buchende wird nicht gespeichert** (`ChildPointsEntry` ohne `SupervisorId`).
   Kosten: bei mehreren Supervisor sieht das Kind nicht, wer abgezogen hat; das Label bleibt „Papa-Buchung".
   Entsteht der Bedarf, wird die Zuordnung eine Story, die auch das Geschenk umfasst.

Zwei Folgen, die keine Wahl waren und in der Runde bestätigt wurden:

- **Der Endpunkt hebt `child.ConcurrencyStamp` an** (Wallet-Invariante, `backend/Pugling.Api/CLAUDE.md`).
  Dafür lädt `AddPoints` das Kind; ein parallel laufender Kauf scheitert dann mit `concurrency_conflict`.
- **Das Konto-Formular ist ein Formular mit Umschalter „Verschenken / Einziehen"**, kein zweites Formular daneben
  (Regel „je sichtbarer Fläche höchstens ein Speichern", `frontend/CLAUDE.md`). Der Umschalter setzt Knopfbeschriftung,
  Pflichtfeld und die Rückfrage (`confirmAction` mit Betrag, Währung und Kind, **vor** `run`).

## Akzeptanzkriterien (Entwurf)

1. Im Konto des Kindes wählt der Vater im Formular zwischen „Verschenken" und „Einziehen"; beim Einziehen sind
   Betrag (positiv eingegeben), Währung und Grund (Pflicht) zu füllen, eine Rückfrage nennt Betrag und Kind, das
   Absenden bucht einen **negativen** `Manual`-Eintrag und der Saldo sinkt um genau den Betrag, auch unter 0.
2. Der Eintrag steht mit Betrag und Grund im Verlauf des Vaters und des Sohns; ein Geschenk bleibt am Vorzeichen unterscheidbar.
3. `AddPoints` hebt `child.ConcurrencyStamp` an; ein parallel gestarteter Kauf scheitert mit `concurrency_conflict`.
4. Betrag 0 und Beträge außerhalb −1000…1000 liefern `400` mit `code: validation_error` (Münzen **und** Gems, Geschenk
   **und** Einzug); ein negativer Betrag mit leerem oder nur aus Leerraum bestehendem Grund ebenso; ein fremdes Kind `404`.
5. Ein Einzug verändert weder die Wochenzahl des Kindes (`WeekCoinsAsync`) noch die Tageszahl des Vaters.
6. Je Fall ein Test, der nur durch die benannte Änderung rot wird: negative Buchung senkt den Saldo, Stamp-Bump,
   Grenzen (beide Ränder, beide Währungen), Pflicht-Grund (Einzug ja, Geschenk nein), „nicht verdient"; dazu
   Komponententest des Umschalters und ein Playwright-Weg Vater zieht ein → Sohn sieht den Abzug im Verlauf.

## Schätzung

**Größe M** (Anker: vokabel-basierter Batch-Pfad im `MediaSelector`, B-03; kleiner als der, größer als „`childId` aus
dem Test-Pfad ziehen", B-01). Der Endpunkt ist klein; die Größe kommt vom Formular mit Umschalter und von der Zahl der
Fälle, die je eine eigene Mutante tragen müssen (AK 1-6), dazu drei bestehende Tests, die die neue Grenze bricht.

- **`wo: beides`**, Backend zuerst. Skill `csharp-senior-dev`, danach `frontend/CLAUDE.md`; vor der Abnahme beide Reviewer.
- **`migration: nein`.** Kein neues Feld, keine neue Art (Entscheidung 3); `ChildPointsEntry` und `PointKind` bleiben.
  Nachgesehen: `AddPoints` schreibt nur Zeilen der vorhandenen Tabelle und das Kind (`ConcurrencyStamp` ist eine
  vorhandene Spalte).
- **`vertragsbruch: nein`.** `PointsEntryDto(int Amount, string Reason, Currency Currency)` behält Form und Feldnamen
  (`Pugling.Contracts/Supervisor/ChildDtos.cs:82`), `Client`-Methode `GrantPointsAsync` und `api.grantPoints` ebenso. Es ändert sich
  das **Verhalten** (Grenze, Pflicht-Grund); das `/// <summary>` am Record ist eine Behauptung und wird mitgezogen
  (`backend/Pugling.Contracts/CLAUDE.md`), das OpenAPI-Dokument schreibt der Testlauf neu.

### Risiken

1. **Drei bestehende Tests buchen mehr als 1000 auf einmal** und werden rot: `ShopFlowTests.cs:924` (2000),
   `ShopStockPerChildTests.cs:34` (5000), `SkinPurchaseTests.cs:100` (5000). Nicht aufweichen: sie buchen in
   mehreren Schritten, oder über einen Testweg, der die Grenze nicht berührt. Suche nach `amount = \d{4,}` in
   `Pugling.Api.Tests`, `frontend/e2e`, `scripts`, `docs/REST` fand nur diese drei; andere Schreibweisen (Variable statt Literal)
   kann sie verfehlen, die volle Suite fängt den Rest.
2. **Der Stamp-Bump braucht das Kind.** `AddPoints` lädt es heute nicht (`ChildrenController.cs:378-388`); `ChildOwnershipFilter`
   hat es nach Prüfung des Eigentums schon gelesen, gibt es aber nicht weiter. Das Laden verlangt eine Abfrage mehr; ein
   Kollisionsfall (zweites Schreiben am selben Stamp) fällt auf `concurrency_conflict`, nicht auf 500 (Vorbild
   `ShopService.cs:273-276`). Der Test muss den Stamp lesen **und** eine echte Kollision auslösen.
3. **Der Grund ist heute eine Zeichenkette ohne Prüfung** (`dto.Reason ?? ""`). „Leer" heißt leer **und** Leerraum
   (`IsNullOrWhiteSpace`), sonst läuft ein Leerzeichen als Grund durch.
4. **Ein Umschalter auf der Konto-Fläche gibt dem Formular zwei Bedeutungen.** Beim Wechsel müssen Pflichtfeld, Knopftext,
   Rückfrage und die Betragsprüfung („positiv eingeben, negativ buchen") mitwechseln; ein vergessener Zweig bucht ein Geschenk als
   Abzug oder umgekehrt. Das Vorzeichen entsteht an **einer** Stelle (Handler), nicht im Eingabefeld.
5. **Hilfetexte sagen „Was du gutschreibst" / „verschenken"** (`fieldHelp.ts:550-560`); sie müssen den Modus nennen, sonst
   erklärt das ⓘ beim Einziehen das falsche.
6. **Datenstand der Söhne:** keine Schemaänderung, also kein Eingriff in die echte `pugling.db`; ein Einzug auf der echten
   Instanz ist erst nach dem Heimnetz-Neustart live und bucht dann echte Münzen.

### Angriffsplan

1. **Backend, `AddPoints`:** Kind laden, Betrag prüfen (0 und außerhalb −1000…1000 → `ValidationError`, Währung unabhängig),
   Pflicht-Grund bei negativem Betrag, `ConcurrencyStamp` anheben, in **einer** `SaveChanges` mit dem Eintrag. Meldungen englisch.
2. **Vertrag:** `PointsEntryDto`-Summary an das neue Verhalten anpassen; `Client` unverändert.
3. **Drei Altbestands-Tests** auf Teilbuchungen umstellen (Risiko 1).
4. **Frontend:** `GrantForm` zum Formular mit Umschalter „Verschenken / Einziehen"; Einziehen: Grund `<Pflicht />`, Knopf
   `disabled={busy || !reason.trim()}`, `confirmAction` **vor** `run`, Betrag positiv eingegeben, `api.grantPoints(childId, -amount, …)`;
   Hilfetexte je Modus in `fieldHelp.ts`. Überschrift und Texte in `VaterKonto.tsx`; Label „Papa-Buchung" bleibt.
5. **Reviewer, Mutanten, Rollengang** wie in `pm-loop` Step 5-6.

### Testweg

- **Integration** (neue Klasse in `Pugling.Api.Tests`, ein Fall je AK): Abzug senkt den Saldo auch unter 0; Stamp-Bump mit echter
  Kollision gegen einen parallelen Kauf (`concurrency_conflict`); beide Ränder (−1001, −1000, 1000, 1001, 0) für Münzen **und** Gems;
  Pflicht-Grund (Einzug ja, Geschenk nein, nur Leerraum); fremdes Kind `404`; „nicht verdient" (`WeekCoinsAsync` und Tageszahl
  unverändert nach einem Einzug).
- **Komponente** (Vitest, `VaterKonto`-Formular): Umschalter wechselt Knopf, Pflichtfeld und Hilfetext; Absenden ruft `grantPoints`
  mit negativem Betrag; Rückfrage abgelehnt → kein Aufruf (Regel „Rückfrage vor `run`").
- **E2E** (eine eigene Spec, **Eine Fläche je Spec**): Vater zieht im Konto ein, Sohn sieht den Abzug mit Grund im Verlauf (`tippen()`
  nur dort, wo Arcade-Felder gebraucht werden).
- **Runtime:** `/smoke-test` gegen die Wegwerf-DB; für den Rollengang `bash .claude/scripts/kopie-server.sh` (`:5201`).
- **Mutanten** (`.claude/scripts/mutant-probe.py`, `Debug`): je AK-Fall eine, die nur ihn rot macht (Stamp-Bump weg, Grenze `<=` statt
  `<`, Pflicht-Grund auch beim Geschenk, Vorzeichen im Handler vertauscht).

## Verlauf

- 2026-12-01 · angelegt als `idee` (unverifiziert) aus einer Frage des Vaters im pm-loop; Ist-Stand nur gelesen.
- 2026-12-01 · `ausformuliert`: Ist-Stand gegen den Code belegt (`Datei:Zeile`); Befund: der Abzug existiert in der API,
  ungetestet und ohne Wallet-Invariante; Lücke = UI, Härtung, Test. Acht offene Punkte mit Empfehlung für die Grill-Runde.
- 2026-12-01 · `gegrillt`: acht Entscheidungen im Dialog mit dem Vater (Nur Abzug, Minus erlaubt, `Manual`, −1000…1000, Grund Pflicht am Server, keine Schnellwahl, nur Verlauf, gemeinsames Wallet); Stamp-Bump und Umschalter-Formular als bestätigte Folgen.
- 2026-12-01 · `geschaetzt`: M, `wo: beides`, `migration: nein`, `vertragsbruch: nein` (Record unverändert, nur Verhalten); größtes Risiko drei Altbestands-Tests mit Beträgen über 1000; Testweg benannt.
- 2026-12-01 · `in-arbeit`: gebaut (Backend `AddPoints`, Formular mit Umschalter, drei Altbestands-Tests auf `TestApi.GiftCoinsAsync`). Volle Suite `dotnet test Pugling.sln -c Release`: 3025 grün; Vitest 1624 grün; `tsc -b` sauber; Playwright `konto-einziehen` + `konto-waehrung-und-datum` + `feldhilfe` grün (Ausweichports 5290/5291, weil `:5200` die echte Instanz trägt).
- AK 1, Abzug senkt Saldo unter 0 → `ManuelleBuchungTests.Einzug_Senkt_Den_Saldo_Auch_Unter_Null…` (`ManuelleBuchungTests.cs`), Mutant B3 (Betrag ohne Vorzeichen geprüft) → red; Formular → `VaterKontoBuchen.test.tsx` „sperrt Einziehen ohne Grund…", Mutanten F1 (Vorzeichen), F5 (Knopfsperre), F6 (Rückfrage), F7 (Währung) → red.
- AK 2, Verlauf mit Grund beim Sohn → `Einzug_Senkt_Den_Saldo…` liest `student/me/points/entries`; Weg Vater → Sohn → `konto-einziehen.spec.ts`. Kein E2E-Mutant gemessen.
- AK 3, Stamp-Bump → `Eine_Buchung_Hebt_Den_ConcurrencyStamp_Des_Kindes`, Mutant B6 → red. **Ungemessen:** der Konfliktzweig (`DbUpdateConcurrencyException` → `concurrency_conflict`) hat keinen Test; eine Kollision am selben Stamp lässt sich im Prozess nicht deterministisch auslösen.
- AK 4, Grenzen → `Betrag_Haelt_Die_Grenze…` (Ränder 0, ±1000, ±1001, Münzen und Gems), Mutanten B1 (`>=`), B2 (Null), B3 (Abs) → red; Pflicht-Grund → `Einzug_Ohne_Grund_Wird_Abgewiesen…` (leer, nur Leerraum), Mutant B5 (`IsNullOrEmpty`) → red; Geschenk ohne Grund bleibt erlaubt → `Geschenk_Mit_Leerem_Grund_Bleibt_Erlaubt`, Mutant B4 (`true &&`) → red; Frontend → `buchungAus`-Fälle, Mutanten F2 (Pflicht), F3 (Obergrenze), F4 (Geschenktext) → red. Fremdes Kind 404 → `Fremdes_Kind_Liefert_404…`, getragen vom `ChildOwnershipFilter`, kein eigener Mutant an dieser Zeile (der `child is null`-Zweig im Endpunkt ist durch den Filter nicht erreichbar).
- AK 5, nicht verdient → `Geschenk_Und_Einzug_Zaehlen_Nicht_Als_Verdient`, Mutant B7 (`Manual` zählt als verdient) → red; der Einzug-Teil allein (negativ, `Amount > 0`) fällt durch keinen Mutanten, nur die Gesamtaussage.
- Abweichung vom Entwurf: `reason` ist am Vertrag **nie** optional (fehlt das Feld, 400 aus dem Model-Binding); „beim Geschenk optional" gilt nur für einen leeren String. Das Frontend setzt beim Geschenk weiter den Ersatztext.
- Review: `pugling-reviewer` und `frontend-reviewer` ohne Korrektheitsfund. Übernommen: „Höchstens 1000" im Hilfetext fürs Verschenken, Kommentar am `child is null`-Zweig. Nicht übernommen: gleiche Namen von Radio-Label und Knopf („Verschenken"/„Einziehen") – alle Tests greifen per Rolle; `CancellationToken ct = default` an `AddPoints` ist Altbestand.
- Rollengang per Maschine (Playwright gegen echtes UI und Server, Kopie-Server `:5201` nicht gestartet): Vater zieht ein, Konto steht bei −30, Sohn liest den Grund. Regressionszeugen: Creator – kein Pfad im Diff; Sohn – nur lesend, `konto-waehrung-und-datum` grün; Vater-Shop – `shop-verlauf`/Suite grün. **Ein Mensch muss noch klicken:** auf der echten Instanz nach dem Heimnetz-Neustart einmal einziehen (bucht echte Münzen) und prüfen, dass es sich richtig anfühlt.
- 2026-12-01 · `abgenommen`: committet auf `main`; offen bleibt nur die Prüfung durch den Vater an der echten Instanz (`wartet_auf`), die Nachschau steht aus.
- 2026-12-01 · Nachschau: Commit `5fa76262` gegen Endpunkt, Formular, Leser des Saldos (`WalletService`, `SavingsGoalService`, Sohn-Konto `SohnKonto.tsx`) und Doku gelesen. Befund: der Saldo-Pfad stimmt (ein negativer `Manual`-Eintrag zählt nirgends als verdient, das Sohn-Konto zeigt Art, Betrag und Grund). Entgangen ist nur die Doku: [B-1303](B-1303-doku-kennt-den-einzug-nicht.md). Der Konfliktzweig ohne Test ist kein neuer Fund, er steht seit der Abnahme im Verlauf.
