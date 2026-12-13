# PM-Sitzung: Nachtlauf i – Beute-Bildschirm (B-1154)

**Datum:** 2026-12-13  ·  **Moderation:** PM (autonom, Nachtlauf i)
**Teilnehmer:** Sohn (~11, Student) · Entwickler; Vater und Creator als Regressionszeugen
**Ziel:** B-1154 nach Freigaben 1–13 (`docs/nachtlauf.md`) bauen; Story auf `geschaetzt`, `Wunsch`, Entscheidungen 1–7
im Auftrag des Nutzers getroffen (Freigabe 8 → baubar).

Basis: Worktree stand auf `1c6f01fe`, per `git merge --ff-only main` auf `901b3c7a` vorgespult (Hinweis von Spur c im
Notizordner). Revier: Ledger-Referenz, `end`/Submit, Rundenbildschirme Üben/Test/Probe/Mischrunde/Bonus. Nicht angefasst:
`ChildrenGlanceService`, `VaterDashboard`/`HeuteKind` (g), Positions-Vertrag/`ClassTestPrepService`/`PlanPositions.tsx` (h),
XP-Rechnung/`SohnApp`-Kopfzeile/Kind-Hub (j), `game/`.

## Sprint 290 — Ziel & Umfang

**Sprint-Ziel:** Der Sohn sieht am Ende jeder Übungsrunde und jedes Tests auf einen Blick, was die Runde ihm gebracht hat –
die Zahlen kommen vom Server und enthalten den Zielbonus und „Truhe verdient!“; eine reine Kennenlern-Runde ist nie leer.

**Umfang:** B-1154 (L), geschnitten in sechs Teile:

1. Migration `BeuteSitzungsReferenz` + Stempel an der Senke (SaveChanges-Interceptor) für jede positive Buchung der Runde.
2. `LootService` + Beute in `POST …/practice-sessions/{id}/end` (idempotent) und `POST …/tests/{id}/submit`.
3. Client (`contract.ts`, `api.ts`) + Vertrag (`docs/openapi/v1.json`).
4. Beute-Bauteil `BeuteBild` + Übungsrunde ruft `end` aktiv (Ref-Gate), Aufräumen bleibt Rückfall.
5. Positionstest zeigt das Bild aus der Submit-Antwort.
6. Mischrunde/Bonus (Bild aus `coinsAwarded`) und Probe (ohne Münzen) – im selben Bauteil.

**Entwickler-Brief:**

- **Quelle der Wahrheit:** der Ledger. Jede `ChildPointsEntry` mit `Amount > 0`, die in einer Anfrage entsteht, die eine
  Übungssitzung bzw. einen Testversuch treibt (`review`, `end`, `submit`), trägt `PracticeSessionId` bzw. `TestAttemptId`.
  Gesetzt wird **an der Senke**: ein scoped `LedgerRunScope` (der Controller meldet die Runde nach dem Laden mit Kind-Id an)
  und ein `SaveChangesInterceptor` `LedgerRunStamp`, der jede hinzugefügte Buchung desselben Kindes ohne Referenz stempelt.
  Damit trifft es auch Buchungen aus `PositionProgressService`, `GamificationService`, `DailyBoxService` (Leiter),
  `ObjectiveRewardService` ohne je eine Quelle anzufassen. Abzüge (`Amount <= 0`, Malus) bleiben ohne Referenz
  (Entscheidung 6).
- **Beute** = Summe der zugeordneten Buchungen je `PointKind`, Münzen/Gems über `PointKindCurrency`; dazu `ChestEarned`
  (Truhe in genau dieser Anfrage verdient, eingefroren an der Runde), `StreakBefore` (Serie bis gestern) und `StreakAfter`
  (Serie mit heute), beide beim ersten `end`/Submit eingefroren; `NewWords` (Karten der Position, die in dieser Runde
  eingeführt wurden – Übung) und `RewardGoalsNeeded` (live aus `ComputeChildDayAsync`).
- **Idempotenz:** zweites `end` überschreibt `EndedAt` nicht (`??=`), friert nichts neu ein; die Auswertungen bleiben
  idempotent (bestehende Unique-Indizes) → bucht nichts, liefert dieselbe Beute.
- **Drei Nachbarn der neuen Senke:** (a) weitere **Schreiber** von `ChildPointsEntry` außerhalb der Runde (Shop, Turm, Truhe
  öffnen, Hausaufgabe, Feedback-Korrektur, Mischrunde, Bonus) – ohne Anmeldung kein Stempel; (b) wer an derselben Ausgabe
  schon **zurückhält**: `ImpersonationWall` verwirft Buchungen der Kind-Ansicht – Stempel und Wand vertragen sich, verworfene
  Zeilen zählen nicht; (c) **verzögerte Vorbedingung**: die Truhe entsteht erst bei `end`/Submit, Missionen schon beim Review
  – beide Reihenfolgen landen unter derselben Runde (Test: Mission beim Review, Ziel+Truhe beim `end`).
- **Leser derselben Zahl unter anderem Namen:** Spur j liest denselben Ledger für XP – Spalten werden nur ergänzt, keine
  Bedeutung ändert sich. `SohnPractice.earned` (Frontend-Summe) wird im Endbild durch die Server-Beute ersetzt; die
  Toasts je Antwort bleiben.
- **Migration** `BeuteSitzungsReferenz` (nach `20261212152156_VaterTagesaufgabe`): `ChildPointsEntries.PracticeSessionId`,
  `ChildPointsEntries.TestAttemptId` (int?, FK SetNull, Index); `PracticeSessions`/`TestAttempts`: `LootStreakBefore` int?,
  `LootStreakAfter` int?, `LootChestEarned` bool (Default false über AddColumn, kein Modell-Default). Altzeilen `NULL`/false.
  Migrationstest liest per Roh-SQL.
- **Pflichtzeilen (Freigabe 12, vorhergesagt):** `SchemaGuardTests.cs` → `Jeder_Fremdschluessel_Hat_Ein_Abgenommenes_Loeschverhalten`
  zwei neue Zeilen `ChildPointsEntry.PracticeSessionId`/`ChildPointsEntry.TestAttemptId` = SetNull (nach Zeile 219).
  `EndpointCoverageGuard.FullRunTouchedActions` bleibt 371 (keine neue Route). `unknown_field`: keine neue Eingabe-DTO,
  kein Guard betroffen. Neue Fehlercodes: keine. Kein Datum in Meldungen.
- **Bestandstests, die die gewollte Änderung kippt (Freigabe 13, vorhergesagt):**
  `frontend/src/sohn/SohnPractice.test.tsx:978` (erwartet die leere „+0“-Kachel nach der Kennenlern-Runde – jetzt nie leer,
  Bild aus Server-Beute), `:992` und `:1028` (erwarten „+10“ aus der Frontend-Summe – jetzt aus der `end`-Antwort, der Mock
  `endSession` liefert `undefined`), `:894` (zählt `endSession`-Aufrufe – Endbild ruft `end` aktiv; Kennenlern-Runde
  ebenfalls betroffen). Backend: Tests, die `SessionResponse`/`SubmitResponse` positionell konstruieren oder vergleichen
  (per grep vor dem Bau geprüft: keine Konstruktion in Tests, Dokumentbeispiele `docs/api-examples` per `DocsCaptureTests`).
- **Testweg:** neue Klasse `BeuteTests` (Summe = Buchungen, jede Rundenbuchung gestempelt, zweites `end`, Test-Submit mit
  Ziel/Truhe, Kennenlern-Runde nie leer, Abzug ohne Referenz), `BeuteSitzungsReferenzMigrationTests` (Roh-SQL), Vitest
  `BeuteBild.test.tsx` + je Bildschirm, E2E `beute.spec.ts` (Handy-Viewport, Zielbonus + „Truhe verdient!“).

## Verlauf


### Bau

Backend (Senke `LedgerRunStamp`, `LootService`, `end`/Submit melden `loot`, Migration `BeuteSitzungsReferenz`), danach
Client-Typen (`contract.ts` neu erzeugt, Barrel `LootSummary`/`LootLine`), danach Sohn-Frontend (`BeuteBild` als eine
Darstellung für alle fünf Rundenenden; Mischrunde/Bonus/Probe ohne Server-Beute lesen Truhe und Serie aus `today`).
Die vorhergesagten Bestandstests `SohnPractice.test.tsx:894/:978/:992/:1028` sind wie vorhergesagt angepasst (zählen nicht).

### Review Backend (`pugling-reviewer`) – Zähler 3

- 🟡1 Serie nur beim ersten Schließen eingefroren: eine später erneut geschlossene Runde zeigte den alten Stand. → Serie
  wird bei jedem Schließen neu gelesen; Test `Spaeteres_Schliessen_Liest_Die_Serie_Neu`. (Zähler 1)
- 🟡2 Truhe per Vorher/Nachher-Abfrage erkannt (Rennen), und ein `ChangeTracker.Clear()` in einem verlorenen Rennen
  hätte die Runde abgehängt. → `DailyBoxService.EvaluateAndAwardAsync` liefert `bool` (diese Ausführung hat die Truhe
  eingefügt); Beute-Felder per `ExecuteUpdate` auf `PracticeSessions`/`TestAttempts` (die Wand lässt beide durch). (Zähler 2)
- 🟡3 Kein Test für „Truhe gehört der Runde, die sie verdient hat“. → `Zweite_Runde_Des_Tages_Meldet_Keine_Truhe`. (Zähler 3)
- 🟢4 Serie in der Beute bei 45 gekappt, auf der Startseite nicht. → ungekappt (`ChildStreakAsync(…, int.MaxValue)`), damit
  beide dieselbe Zahl zeigen (ohne Zähler).
- 🟢5 `goalsToChest` wird beim Abruf gelesen, nicht eingefroren – bewusst: ein zweites `end` zeigt den aktuellen Weg zur Truhe.
- 🟢6 Planweite Zielboni können unter der nächsten schließenden Runde landen – in der Story vermerkt.

### Review Frontend (`frontend-reviewer`) – Zähler 8 → Halt

Fünf 🟡, deren Behebung Code oder Tests ändern würde. Mit den drei 🟡 aus dem Backend-Review steht der Zähler bei **8 > 5**;
nach Freigabe 3 endet der **gesamte Lauf sofort**. Die Funde sind **nicht behoben**, sie stehen hier für den nächsten Lauf:

- 🟡4 `SohnPractice.tsx:222` – eine späte `end`-Antwort der alten Runde landet nach „Jetzt abfragen“ in der neuen Runde
  (`beendet` wird nie zurückgesetzt). Wächter am lebenden `session.current` statt an `beendet`.
- 🟡5 `SohnPractice.tsx:216/:194` – scheitert `end`, schließt niemand mehr die Sitzung: das Aufräumen beim Verlassen sieht
  `beendet === id` und überspringt seinen Rückfall. Im `.catch` `beendet` zurücksetzen (optional „Noch einmal“-Knopf).
- 🟡6 `SohnPractice.tsx:576-582` – die Beute wird dem Screenreader nie angesagt: der `role="status"`-Absatz wird durch die
  Gruppe ersetzt. Ein stets gemounteter Live-Container um die Dreifach-Weiche.
- 🟡7 `SohnBonus.tsx:319/:321`, `SohnMischrunde.tsx:262/:264` – dieselbe Münzzahl zweimal (Satz „+12 🪙 verdient“ und Kachel).
  `coins={null}` an `TagesBeute`.
- 🟡8 `BeuteBild.tsx:60,69,80` – Klassen `beute`, `beute-zeilen`, `beute-truhe` ohne CSS; die `<ul>` steht mit Aufzählungs-
  punkten und 40 px Einzug schief in `.victory`.
- 🟢 (ohne Zählung): Kommentar des StrictMode-Tests nennt die falsche Ursache (`SohnPractice.test.tsx:1061`); Probe zeigt
  kurz den Rückfallsatz, bis `today` da ist; `onChest` in Mischrunde/Bonus/Probe ist toter Code; Münz- und
  Treffer-Kachel stehen in zwei Reihen statt einer; `useEffect` statt `useAsync` in `TagesBeute` vertretbar.

### Roter Wächter der vollen Suite (gelaufen vor den Review-Fixes)

`dotnet test Pugling.sln -c Release -m:1`: **3611 grün, 2 rot** von 3613 (20 min 28 s, exit=1):
`SchreibwegMessungTests.Nach_Vergebener_Truhe_Rechnet_Die_Abgabe_Keine_Tagessicht(positions: 5|15)` – erwartet 1 Abfrage,
gemessen 2 (`SchreibwegMessungTests.cs:245`). Ursache vermutlich `LootService` (Serie/`goalsToChest` lesen die Tagessicht
auch nach vergebener Truhe) – ein weiterer Selbst-Fund (Zähler 9), **nicht behoben**. Dazu `dotnet format --verify-no-changes`
exit=2: Zeilenumbruch in `BeuteTests.cs:57` (behoben, nur Whitespace).

### Stand nach den Backend-Review-Fixes

Gezielter Lauf (Debug) `BeuteTests|BeuteSitzungsReferenz|SchreibwegMessungTests|DailyBox`: **21 grün, 2 rot** von 23 –
alle sieben `BeuteTests` (darunter die neuen `Zweite_Runde_Des_Tages_Meldet_Keine_Truhe` und
`Spaeteres_Schliessen_Liest_Die_Serie_Neu`) und der Migrationstest grün. Rot ist weiter derselbe Wächter
`SchreibwegMessungTests.Nach_Vergebener_Truhe…(5|15)`. Die volle Suite lief nur vor den Review-Fixes (oben).
Vitest gezielt 213/213 grün (vor dem Frontend-Review), tsc sauber.

## Abschlussbericht

**Ergebnis: angehalten** – Fünfer-Zähler des Sprints 290 bei 8 (> 5), Freigabe 3; der gesamte Lauf endet hier. B-1154 bleibt
`in-arbeit`.

- **Branch:** `claude/nachtlauf-2026-12-13-i-f373eb` (Basis main 901b3c7a), ungemergt, ungepusht; letzter Commit siehe
  `git log` (der Commit, der dieses Protokoll enthält).
- **Testzahlen:** volle Suite (vor den Review-Fixes) 3611/3613 grün, 2 rot (`SchreibwegMessungTests`); gezielt nach den
  Fixes 21/23 grün, dieselben 2 rot. Vitest gezielt 213/213. E2E `beute.spec.ts` **nicht gelaufen**.
- **Migration:** `20261213114632_BeuteSitzungsReferenz` – Migrationstest per Roh-SQL grün; **Kopie-Probe nicht gelaufen**.
- **Ungemessen:** Mutantenprobe, Rollengang Sohn, Kopie-Probe, E2E.
- **Fragen an den Vater:** keine neue Entscheidung nötig. Offen ist nur Handwerk: die fünf Frontend-Funde, der rote Wächter
  und die Messungen – Fortsetzung in einem neuen Lauf.
- **Retro-Vorschlag (nur Vorschlag):** eine L-Story mit fünf Rundenbildschirmen in einem Sprint sammelt Review-Funde
  quer über zwei Reviewer – für den Zähler wäre die in der Schätzung erlaubte Teilung (Server-Beute / Beute-Bild) als zwei
  Sprints der passende Schnitt gewesen. Vorschlag: bei `wo: beides` und Größe L im Nachtlauf standardmäßig teilen.

## Nachtrag – Entscheidungen im Auftrag des Nutzers

Der Nutzer hat mich angewiesen, die offenen Fragen „nach deinen eigenen Empfehlungen“ selbst zu beantworten:

1. **Planweite Zielboni unter der nächsten schließenden Runde** (Review-Hinweis 🟢6): bleibt so – sie gehören der Runde, die
   sie auslöst. Eingetragen als Entscheidung 8 in B-1154.
2. **Wie geht B-1154 weiter?** In zwei Sprints: zuerst die fünf Frontend-Funde und der rote Wächter, dann die Messungen
   (Mutanten, Kopie-Probe, E2E, Rollengang). Eingetragen als Entscheidung 9. Der Halt dieses Laufs bleibt bestehen; gebaut
   wird erst in einem neuen Lauf.
3. **Retro-Vorschlag** „L × beides im Nachtlauf teilen“: übernommen, als Satz in `docs/nachtlauf.md` (bei der XL-Regel).
