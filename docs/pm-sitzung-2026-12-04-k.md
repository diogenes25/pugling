---
tags: [typ/protokoll, bereich/pm]
---

# PM-Sitzung: Nachtlauf k – der Tipp kostet (B-223)

**Datum:** 2026-12-04 (Lauf gestartet am Abend des 2026-12-03) · **Moderation:** PM (autonomer Nachtlauf, Spur k)
**Teilnehmer:** Creator · Vater (Supervisor) · Sohn (~11, Student) · Entwickler
**Ziel:** Der Tipp beim Üben kommt nur noch vom Server, wird dort je Karte und Tag gezählt und halbiert die Münzen
der Karte nachvollziehbar (B-223, Stufe 1).

Auftrag: Orchestrierungs-Sitzung, Spur k von vier parallelen Läufen (i, j, k, l). Freigaben 1–13 aus
[nachtlauf.md](nachtlauf.md) gelten. Branch `claude/nachtlauf-2026-12-04-k-180e61`, Basis `f3c4c208`. Neue Story-Ids
nur B-1520 bis B-1529. Nicht anfassen: WebUntis/B-1444 (i), Formeln im Vater-Web/B-1461 (j), B-860/B-1470 (l),
Stundenplan, B-1260, B-761/B-763, B-1205, B-580, B-586, B-618–B-622, B-703, B-1220, Turmspiel, B-1490–B-1493.

## Sprint 1 — Ziel & Umfang

**Sprint-Ziel:** Der Sohn holt sich beim Üben einen Tipp per Knopf, sieht ihn samt „Kostet die Hälfte der Münzen", und
der Vater findet die getippte richtige Antwort im Konto als halbe Buchung „(mit Tipp, ½)"; ohne Tipp zahlt die Karte
voll, und die Karte selbst verrät den Tipp-Text nicht mehr.

**Umfang:** B-223 (`geschaetzt`, M, `wo: beides`, Migration ja, Vertragsbruch ja). Baubar nach Freigabe 8/9
(`geschaetzt` + `Wunsch`, Entscheidungen 1–4 in der Story, Freigabe-Zeile des Nutzers vom 2026-10-23 im Verlauf).

**Ist-Stand neu gegen den Code geprüft (Abgleich-Zeile vom 2026-11-14 gelesen):**

- Kern gilt weiter: `PracticeCard.Hint` (`backend/Pugling.Contracts/Student/PracticeDtos.cs:135`) trägt den Text,
  gefüllt aus `PositionPlayService.CardFacets` (`PositionPlayService.cs:868`, Bedingung: getippte Stufe, kein
  Wortkasten B-524, kein Tipp = Material B-633) in `PositionPracticeController.BuildCard` (`:328-329`). Kein
  `hint`-Endpunkt, keine `HintedOn`-Spalte. Die Arcade deckt clientseitig auf (`frontend/src/sohn/SohnPractice.tsx:586-589`).
- Seit dem Abgleich gelandet und relevant: B-624/B-625/B-1460 (Halb-Wertung `half` = Akzent-Ausrutscher oder
  Teilwertung zahlt **nichts**, Kasten hält – die Tipp-Minderung betrifft also nur den vollen Treffer); B-1158
  (Wissensgrad, `ItemProgressService.RecordAsync` – unberührt, die Wertungsschicht ist die Buchung); B-544 (Test ohne
  Tipp – bleibt); B-1442 (Ansicht als Kind: Schreib-Endpunkte brauchen `[AdmitsImpersonation]`, gepinnt in
  `ConventionGuardTests`; die `ImpersonationWall` verwirft jede Änderung an Kind-Daten, also auch den Stempel).
- `ExtraCard.Hint` (Bonus, Mischrunde) und `PreviewItem.Hint` (Vorschau) bleiben unverändert („Nicht in dieser Story").

**Entwickler-Brief:**

- *Quelle der Wahrheit:* `PositionItemProgress.HintedOn` (neu, `DateOnly?`), gesetzt nur vom neuen Endpunkt
  `POST …/practice-sessions/{sessionId}/cards/{itemIndex}/hint` → `HintResponse { hint }`, und nur für einen
  Student-Token (`User.IsStudent()`, dieselbe Wand wie `IntroducedAt`, B-433). Tag = `session.Day`, wie
  `alreadyScoredToday`. Gestempelt an jeder Kind-Anfrage, unabhängig vom Modus (Entscheidung 2 wörtlich: „beim ersten
  Abruf des Kindes an diesem Tag").
- *Senke der Kartenform:* `BuildCard` – der Endpunkt baut die Karte **über denselben Weg** (Position in der Runde wie
  `Review`: Cursor, sonst erste Stelle in `session.Order`) und gibt deren `CardFacets.Hint` heraus; `HasHint` =
  `f.Hint is not null`. So können Knopf und Endpunkt nicht auseinanderlaufen (Risiko „Knopf ohne Inhalt").
- *Senke der Wertung:* `ScoringService.ScoreReview(…, hinted)` – Parameter **ohne Default** (Regel „Lockerung nur
  manche Aufrufer wollen = Parameter ohne Default"): Basis = ⌊Basis/2⌋ (nach Zeitfenster-Faktor), kein Tempo-Bonus,
  Combo wie sonst, Buchungstext „… richtig (mit Tipp, ½) → Box n" bzw. „Richtig beantwortet (mit Tipp, ½)". Aufrufer:
  nur `PositionPracticeController.Review` (`:823`) und die Tests.
- *Drei Nachbarn:* (1) weitere **Schreiber** von `HintedOn`: keiner außer dem Endpunkt (grep nach dem Bau);
  `ApplyReview`/`ApplyAccentSlip` setzen ihn nicht zurück – er gilt nur am Tag. (2) **Zurückhaltende Regeln** an
  derselben Ausgabe: Wortkasten (B-524) und Tipp-gleich-Material (B-633) – stecken in `CardFacets` und gelten für
  `HasHint` und Endpunkt gleich; B-544 (Test ohne Tipp) unberührt; die Ansicht als Kind (B-1442) verwirft den Stempel.
  (3) **Faule Vorbedingung:** die Fortschrittszeile entsteht faul (`ProgressForAsync`); Reihenfolge Tipp vor erster
  Antwort (Zeile entsteht im Tipp) und Antwort vor Tipp (Zeile existiert) – je ein Test.
- *Wächter-Checkliste:* neue Route → `EndpointCoverageGuard.FullRunTouchedActions` **357 → 358** (vorhergesagt, ohne
  Zählung); neue Schreib-Action im Ansicht-Pfad → Zeile `PositionPracticeController.Hint` in
  `ConventionGuardTests` (Liste `AdmitsImpersonation`, vorhergesagt, ohne Zählung); kein neuer Fehlercode (404 über
  `NotFound()` bzw. `ApiErrors.NotFound`); kein neuer Routenparameter-Typ (`itemIndex` gibt es schon an
  `ReshuffleImage`); kein Datum in einer Meldung. Lösungsfeld-Regel: `HintResponse.Hint` ist kein Lösungsfeld.
  Neue Spalte: nullable, keine JSON-Spalte, kein Comparer.
- *Migration:* `TippAbruf` – hängt `HintedOn` (nullable `TEXT`) an `PositionItemProgress`; Bestandszeilen bleiben
  unverändert (`null`). Probe am Kopie-Server.
- *Vorhergesagte Bestandstests (Freigabe 13, Vertragsbruch `PracticeCard.Hint` → `HasHint`):*
  `ClozePlayTests.cs:554`, `:576` (`JsonAssert.Null(card, "hint")`), `ClozePlayTests.cs:597` (Tipp-Text an der Karte),
  `LueckentextEingabeartenTests.cs:358-359`, `PositionTestFlowTests.cs:566`; Frontend `SohnPractice.test.tsx:470-477`,
  `:483-485`, `:512-514` (mocken `hint` an der Karte und klicken den Knopf). Dazu die Aufrufe von `ScoreReview`, die
  der neue Parameter `hinted` ohne Default zum Mitgeben zwingt (`hinted: false`, sonst unverändert):
  `ScoringServiceBoundaryTests.cs:28`, `:40`, `:52`, `:69`, `:81`, `ScoringTimeSlotTests.cs:36`. Was hier nicht steht,
  zählt.
- *Testweg:* `TippKostetTests.cs` (AK 1–7 integriert), `ScoringServiceBoundaryTests.cs` (Halbierung, Abrundung, kein
  Tempo), `SchemaGuardTests` (AK 7), `SohnPractice.test.tsx` (AK 8), E2E-Spec als Rollengang.

## Verlauf

- Lauf gestartet; Memory-Einträge gelesen, Ist-Stand am Code geprüft, Brief geschrieben (oben).
- Rote Tests zuerst: `TippKostetTests.cs` (12 Methoden, 13 Fälle, AK 1–7 + Reihenfolgen) und drei Fälle in
  `ScoringServiceBoundaryTests.cs`. Gegen den Ist-Code kompilieren sie nicht (`PositionItemProgress.HintedOn`,
  `ScoreReview(…, hinted)` fehlen) – rot gemessen als Build-Fehler, nicht als Testzahl; die Fall-genaue rote Probe
  liefern die Mutanten nach dem letzten Edit.
- Backend gebaut: Spalte `HintedOn` + Migration `20261203205843_TippAbruf` (nur `AddColumn`, nullable), `ScoreReview`
  mit `hinted` ohne Default, Endpunkt `PositionPracticeController.Hint` über `BuildCardWithHint` (dieselbe Karte wie
  `BuildCard`), Vertrag `PracticeCard.HasHint` + `HintResponse`.
- Vorhergesagt, ohne Zählung (Freigabe 12/13): Ratsche `FullRunTouchedActions` 357 → 358, Zeile
  `PositionPracticeController.Hint` in `ConventionGuardTests`, Bestandstests `ClozePlayTests` (3 Stellen),
  `LueckentextEingabeartenTests:358-359`, `PositionTestFlowTests:566` auf `hasHint` umgestellt, sechs
  `ScoreReview`-Aufrufe mit `hinted: false`.
- Gezielter Lauf (Release, 6 Klassen): 100/102 – zwei rot in `TippKostetTests`: der eigene Übungstitel „Mit Tipp"
  enthielt das Wort, das die Zusicherung „keine Buchung nennt den Tipp" suchte. Eigener Fund, Test-Fix (Titel
  „Hinweisprobe", Suche nach „mit Tipp") → **Zähler 1** (Freigabe 11). Danach `TippKostetTests` 13/13.
- Volle Suite 1 (Release): **3342/3343, exit=1**. Rot: `AufbauStufePlayMigrationTests.Bestand_Bekommt_Die_Uebung_Seiner_Position`
  – liest nach `MigrateAsync(Target)` (ältere Migration) die ganze Entity, und die neue Spalte fehlt dort
  (`no such column: p.HintedOn`). Nicht vorhergesagt → **Zähler 2**; Fix: Projektion auf die Spalten, die der Test prüft.
  Dazu Assembly-Cleanup rot: `EndpointCoverageGuard` maß **361/361** statt der gepinnten 357 – also stand die Basis
  `f3c4c208` schon bei 360 (> 357, auf der Basis bereits rot) plus meine eine Route. Die Ratschen-Zeile war im Brief
  benannt (vorhergesagt 358) → Wert auf 361, **ohne Zählung** (Freigabe 12), Abweichung hier festgehalten.
- Frontend: `node_modules`-Junction auf den Haupt-Checkout gelöst (dort fehlt `katex`, B-638), eigenes `npm ci` im
  Worktree. Vertrag neu erzeugt; `tsc -b` exit 0; `vite build` exit 0; Vitest **164 Dateien / 1807 Tests grün**. Die
  vorhergesagten Fälle in `SohnPractice.test.tsx` (`:470`, `:483`, `:512`) mocken jetzt `hasHint` + `api.hint`, ohne
  Zählung; neu drei Fälle zu AK 8 (Abruf + Kostenzeile, Fehlschlag mit Meldung, kein Knopf ohne `hasHint`).
- Neue E2E-Spec `frontend/e2e/tipp-kostet.spec.ts` (Rollengang Sohn + Vater).
- `pugling-reviewer` (gelesen, nicht gebaut): **kein 🔴**. 🟡 1 *Mischrunde/Bonus liefern `ExtraCard.Hint` weiter
  kostenlos* – liegt **außerhalb des Diffs** (B-223 schließt `ExtraCard.Hint` ausdrücklich aus) → nicht gezählt, als
  [B-1520](backlog/B-1520-mischrunde-liefert-den-tipp-kostenlos.md) (`idee`, `art: Frage`) mit der Frage an den Vater
  abgelegt. 🟢 2 Info-Modus stempelt → Absicht in den `<remarks>` des Endpunkts begründet (Doku, ohne Zählung).
  🟢 3 Wettlauf Tipp/Antwort auf der faulen Zeile → im Client durch die geteilte `useAction`-Sperre ausgeschlossen
  (vom `frontend-reviewer` bestätigt: ein Enter während des Tipp-POST wird verworfen); serverseitig unverändert, ohne
  Zählung. 🟢 4 eine auf 0 halbierte Basis nennt den Tipp nicht → Combo-Zeile trägt die Markierung auch, Zusicherung in
  `Tipp_Halbiert_Die_Basis_Abgerundet` ergänzt (🟢, ohne Zählung).
- `frontend-reviewer` (gelesen, nicht gebaut): **kein 🔴**. 🟡 1 *kein Test hält das Räumen des Tipps beim
  Kartenwechsel* → neuer Fall „räumt den Tipp beim Wechsel zur nächsten Karte" → **Zähler 3**. Rote Probe: `setHintText(null)`
  in `next()` gestrichen → **1 rot / 63 grün** (erwartet 1 rot), zurückgespielt → 64/64. 🟢 behoben ohne Zählung:
  `easier()` räumt den Tipp der alten Form; Fokus nach dem Tipp zurück in die Antwortform (`fokusNachTipp`); ein 404
  sagt `practice.hintFailed` statt des englischen Serversatzes (Fall angepasst); Doc-Kommentar `types.ts`;
  E2E-Kopfkommentar Schritt 3 ehrlich (die Halbierung tragen die Backend-Tests). Offen bleibt 🟢 3b: der Tipp-Text wird
  nicht angesagt (keine `aria-live`-Region) – bewusst nicht gebaut, gilt schon für den alten Knopf.
- Volle Suite 2 (Release, nach dem Migrationstest-Fix, vor den 🟢-Fixes): **3343/3343, exit=0**, Endpunkt-Abdeckung 361/361.
- **Migrationsprobe am Kopie-Server** (`kopie-server.sh … 5203`, Kopie der echten `pugling.db`, Quelle nur lesend):
  Kette von `20261202133000_AnsichtAlsKind` bis `20261203205843_TippAbruf` eingespielt; `PositionItemProgress`
  **823 von 823 Zeilen in allen Bestandsspalten unverändert**, neu nur `HintedOn`, alle `null`.
- **Live-Probe auf der Kopie** (echte Karten): Kind 2, Plan 1, Position 3 – 3 Karten, eine mit `hasHint`, keine trägt
  ein Feld `hint`; `POST …/cards/{i}/hint` → 200 mit Text, Stempel `HintedOn = 2026-12-03` an der Kopie.
- **E2E `tipp-kostet.spec.ts`** (Ports 5243/5184): **1 passed**; Serverlog „+5 Punkte (Basis 5 …)" für das neue Wort
  (10 → 5), der Vater findet die Zeile „(mit Tipp, ½)" mit `+5 🪙` im Konto.
- **Volle E2E-Suite** (Ports 5243/5184, eigene Binaries): **224 passed (18.8m)**, keine `failed`/`flaky`-Zeile –
  gezählt an der Summenzeile, nicht am Exit-Code.
- **Mutantenprobe** (`.claude/scripts/mutant-probe.py`, Debug, 17 Mutanten, Datei `scratchpad/nachtlauf-k/mutanten.jsonl`,
  Zeilen per Inhalt gesucht): erster Lauf 15 rot, **2 abweichend**:
  - **M6** (`position < 0 ||` gestrichen) grün: der Fall mit Index 99 fällt schon an `itemIndex >= items.Count`; eine
    Karte der Übung, die heute **nicht** in der Runde steht, prüfte niemand. Testlücke zu AK 6, nicht vorhergesagt →
    **Zähler 4**. Neuer Fall `Karte_Ausserhalb_Der_Runde_Gibt_Keinen_Tipp` (Wort 0 nicht fällig → nicht in der Runde →
    404, kein Stempel), `TippKostetTests` 14/14.
  - **F5** grün: Fehler des Generators, nicht des Codes – er griff das erste `setHintText(null)` (in `easier()`) statt
    das in `next()`. Korrigiert, ohne Zählung.
  Nachmessung M6 + F5:
  | Mutante | Stelle | erwartet | gemessen | Anmerkung |
  |---|---|---|---|---|
  | M6 AK6 Index ausserhalb der Runde | backend/Pugling.Api/Controllers/Student/PositionPracticeController.cs:566 | red | red |  |
  | F5 Review: Tipp beim Kartenwechsel | frontend/src/sohn/SohnPractice.tsx:423 | red | red |  |
  
  Grundlinie nach dem Zurückspielen: green.
  Erster Lauf (15 rot, Grundlinie danach grün):
  | Mutante | Stelle | erwartet | gemessen | Anmerkung |
  |---|---|---|---|---|
  | M1 AK1 hasHint ohne Tipp | backend/Pugling.Api/Controllers/Student/PositionPracticeController.cs:337 | red | red |  |
  | M2 AK2 Stempel fehlt | backend/Pugling.Api/Controllers/Student/PositionPracticeController.cs:578 | red | red |  |
  | M3 AK3 volle Basis trotz Tipp | backend/Pugling.Api/Controllers/Student/PositionPracticeController.cs:887 | red | red |  |
  | M4 AK4 Stempel von gestern zaehlt | backend/Pugling.Api/Controllers/Student/PositionPracticeController.cs:887 | red | red |  |
  | M5 AK5 Vorschau stempelt | backend/Pugling.Api/Controllers/Student/PositionPracticeController.cs:573 | red | red |  |
  | M7 AK6 Tipp aus dem Item statt der Karte | backend/Pugling.Api/Controllers/Student/PositionPracticeController.cs:570 | red | red |  |
  | M8 faule Zeile nur bestehend | backend/Pugling.Api/Controllers/Student/PositionPracticeController.cs:575 | red | red |  |
  | M9 Ansicht nicht zugelassen | backend/Pugling.Api/Controllers/Student/PositionPracticeController.cs:546 | red | red |  |
  | M10 Aufrunden statt Abrunden | backend/Pugling.Api/Services/Shared/ScoringService.cs:76 | red | red |  |
  | M11 Tempo-Bonus trotz Tipp | backend/Pugling.Api/Services/Shared/ScoringService.cs:91 | red | red |  |
  | M12 Buchungstext ohne Tipp | backend/Pugling.Api/Services/Shared/ScoringService.cs:77 | red | red |  |
  | F1 AK8 Knopf liest aus der Karte | frontend/src/sohn/SohnPractice.tsx:542 | red | red |  |
  | F2 AK8 Kostenzeile fehlt | frontend/src/sohn/SohnPractice.tsx:625 | red | red |  |
  | F3 AK8 Fehlschlag zeigt leeren Tipp | frontend/src/sohn/SohnPractice.tsx:546 | red | red |  |
  | F4 AK1 Knopf ohne hasHint | frontend/src/sohn/SohnPractice.tsx:620 | red | red |  |
  
  Grundlinie nach dem Zurückspielen: green.
- **Volle Suite 3** (Release, nach den 🟢-Fixes und dem M6-Fall): **3344/3344, exit=0**, Endpunkt-Abdeckung 361/361.
  Frontend: `tsc -b` exit 0, Vitest **164 Dateien / 1808 Tests grün**, `vite build` exit 0.
- Fund-Zähler am Ende: **4 von 5** (eigener Testtitel, Migrationstest, Kartenwechsel-Test, M6-Lücke) – kein Halt.
- `docs/api-examples/*` nur mit Zeilenende-Änderung zurückgesetzt; inhaltlich bleiben `study-plans.md`,
  `docs/openapi/v1.json`, `openapi-examples.generated.json`.

## Runde / Rollengang

- **Sohn** ✅ — sieht „💡 Tipp" statt des Texts, holt ihn mit einem Klick, liest „Kostet die Hälfte der Münzen",
  bekommt für das getippte Wort 5 statt 10 Münzen (`tipp-kostet.spec.ts`, Live-Probe an der Kopie mit echten Karten).
- **Vater** ✅ — findet im Konto die Buchung „… (mit Tipp, ½)" mit `+5 🪙` und kann die Minderung nachvollziehen;
  die Vorschau stempelt nicht, die Ansicht als Kind auch nicht.
- **Creator** ✅ (Regressionszeuge) — Autorenseite unverändert, `hint` am Item bleibt; volle E2E 224 passed.

## Retrospektive

- **Nachschau:** Nachgeschaut 629 von 721 abgenommenen (Index vom 2026-12-04, B-223 schon mitgezählt). Der vorige Sprint auf der Basis
  `f3c4c208` ist B-1497 – trägt `nachgeschaut: 2026-12-03`, also schon unter den X; nichts nachzuholen.
- Vorschlag (k1): Der Mutanten-Generator sucht eine Zeile **in ihrer Methode**, nicht als n-tes Vorkommen in der
  Datei – F5 traf `easier()` statt `next()` und stand als „abweichend" da, obwohl der Code stimmte.
- Vorschlag (k2): Ein Wächter mit zwei Bedingungen (`position < 0 || itemIndex >= items.Count`) braucht im Brief
  **je Bedingung einen Fall**; „Index 99" deckte beide nur scheinbar (M6). Als Prüfpunkt in die Brief-Checkliste.
- Vorschlag (k3): `EndpointCoverageGuard` stand auf der Basis bei 360 gegen gepinnte 357 – die Ratsche war auf `main`
  schon rot bzw. nicht nachgezogen. Beim Merge der Läufe i–l einmal auf `main` messen und neu pinnen.
- Vorschlag (k4): Die `node_modules`-Junction auf den Haupt-Checkout trägt fremde Stände (dort fehlte `katex`);
  Worktree-Läufe mit Frontend-Arbeit starten mit eigenem `npm ci`.
- Nichts davon ist umgesetzt (die Retro schlägt nur vor).

## Schlussbericht

- **Abgenommen:** B-223 (Stufe 1: Tipp per Anfrage, `HintedOn`, halbe Basis ohne Tempo-Bonus). **Angehalten:** keine.
- **Neu abgelegt:** B-1520 (`idee`, Frage an den Vater).
- **Branch:** `claude/nachtlauf-2026-12-04-k-180e61`, Basis `f3c4c208`, ein Commit für B-223 (der Commit, der dieses
  Protokoll trägt); nicht gepusht, nicht nach `main` gemergt.
- **Gemessen:** Backend 3344/3344 (Release); Vitest 164/1808; `tsc -b` und `vite build` exit 0; E2E 224 passed (eigene
  Ports 5243/5184); Mutanten 17/17 rot (Debug).
- **Migration:** `20261203205843_TippAbruf` (nullable `HintedOn` an `PositionItemProgress`), an einer Kopie der echten
  DB geprobt: 823/823 Zeilen unverändert. Läuft beim nächsten Heimnetz-Start.
- **Offene Fragen an den Vater:**
  1. B-1520: Soll Mischrunde/Bonus den Tipp ebenfalls nur auf Anfrage (mit Stempel) liefern oder gar nicht mehr, und
     gilt die Halbierung auch für Gems?
  2. Zur Kenntnis: gezählt wird als `HintedOn` (Tag des Abrufs) am Üben, nicht über `HintsUsed` (die hängt am
     Abschlusstest) – Auslegung der Entscheidung G-5 vom 2026-10-23.
