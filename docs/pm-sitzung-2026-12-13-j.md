# PM-Sitzung: Nachtlauf j – Lern-Level mit XP-Balken (B-1156)

**Datum:** 2026-12-13  ·  **Moderation:** PM
**Teilnehmer:** Creator · Vater (Supervisor) · Sohn (~11, Student) · Entwickler
**Ziel:** Genau eine Story, B-1156, nach `pm-loop` unter den Freigaben 1–13 aus `docs/nachtlauf.md` bauen.

Spur j von vier parallelen Spuren g–j. Branch `claude/nachtlauf-2026-12-13-j-dd90d8`; der Worktree stand beim Start auf
1c6f01fe statt auf main und wurde per `git merge --ff-only main` auf 901b3c7a vorgespult (Hinweis von Spur c).
Revier: XP-Rechnung mit Endpunkten, `SohnApp`-Kopfzeile, Kind-Hub (`VaterKindUebersicht`), die zugehörigen Tests.
Nicht angefasst: `ChildrenGlanceService`, `VaterDashboard`/`HeuteKind` (g), Positions-Vertrag/`ClassTestPrepService`/
`PlanPositions.tsx` (h), Ledger/`end`/Submit/Sohn-Rundenbildschirme (i), `game/`.

## Sprint 300 — Ziel & Umfang

**Sprint-Ziel (Sohn):** „Oben auf jeder Seite sehe ich mein Lern-Level mit Balken. Nach einer Runde mit richtigen Antworten
ist der Balken weiter, und wenn ich eine Stufe schaffe, gibt es einmal eine Feier – ohne dass mir Münzen versprochen werden.“
Widerlegbar im Rollengang: Balken bewegt sich nach einer gewerteten Runde nicht, Feier beim Laden, Feier zweimal, Münzbuchung.

**Umfang:** B-1156 (M, beides, keine Migration, kein Vertragsbruch).

**Entwickler-Brief:**

- **Quelle der Wahrheit:** eine Stelle `LearnLevel` (Kurve + Gewichte, rein, statisch) und ein `LearnLevelService`, der die
  drei Zähler liest. Die Wertung kommt **aus derselben Stelle wie Missionen/Leiter**: `MetricsService.ValueAsync`
  (`CorrectReviews` = `ReviewEvent.WasCorrect`, das der Übungs-Controller nur bei `scored` setzt, `PositionPracticeController.cs:931`;
  `TestsPassed` = `TestAttempt.CountsAsPassed`). Erfüllte Pflicht = Zeilen `PositionGoalReward` des Kindes. Keine zweite Fassung
  der Wertungsregel.
- **Kurve (Entscheidung 4):** Level n beginnt bei 50·n·(n−1) XP (2 → 100, 3 → 300, 4 → 600). Gewichte 1/10/25 (Entscheidung 2).
- **Endpunkte (AK 1):** `GET student/me/level` (Student) und `GET supervisor/children/{childId}/level` (Supervisor, Besitz über
  `ChildOwnershipFilter`). Antwort `LearnLevelResponse(childId, xp, level, xpIntoLevel, xpForNextLevel, correctAnswers,
  goalsMet, testsPassed)`. Rein lesend, keine Buchung (Entscheidung 5).
- **Drei Nachbarn je neuem Leser (Retro 2026-12-03):**
  - *Schreiber* von `ReviewEvent`: `PositionPracticeController.cs:929` (gewertet über `scored`) und `:1166` (Aufgeben, immer
    `WasCorrect=false`). `PositionGoalReward`: wird bei Ziel-Erfüllung einmal je Position und Zeitraum geschrieben (Unique-Index).
    `TestAttempt.PassedAfterCorrection`: die Korrektur (B-768).
  - *Zurückhalter* an derselben Ausgabe: die Ansicht als Kind (B-1442) liegt hinter einem globalen Abfragefilter – sie zählt
    nicht; Löschen gespielter Pläne/Positionen ist gesperrt (`plan_has_data`, `position_has_data`), die Summe sinkt darüber nicht.
  - *Lazy-Vorbedingung:* keine – reine Zählung beim Lesen.
- **Wächter-Checkliste (Pflichtzeilen, Freigabe 12):**
  - zwei neue Routen → `EndpointCoverageGuard.FullRunTouchedActions` **371 → 373** (`backend/Pugling.Api.Tests/EndpointCoverageGuard.cs:30`).
  - kein neuer Fehlercode → kein Eintrag in `GERMAN_PROBLEM_TEXT`/`ProblemTextGuardTests.Exceptions`.
  - kein neuer Routen-Parametertyp (`childId` ist bekannt) → keine Zeile in `OwnershipMatrixTests.RouteWerte`.
  - kein neuer Request-Rumpf → keine Zeile in den `unknown_field`-Wächtern (`UnknownFieldTests.cs` u. a.).
  - kein Lösungsfeld in der Antwort → `ConventionGuardTests.Actions_Mit_Loesungsfeld_…` unberührt.
- **Bestandstests, die die Story kippen darf (Freigabe 13):** keine vorhergesagt. Der Kopfzeilen-Abruf fängt Fehler wie
  `api.wallet()` („Beiwerk“), darum bleiben die Sohn-Tests mit Teil-Mocks grün; `VaterKindUebersicht.test.tsx` prüft nur
  innerhalb der Karte „Pflicht“. Kippt doch einer, zählt er nach Freigabe 11.
- **Frontend:** `LevelChip` nach dem Avatar in `.sohn-hud` mit `ready`-Muster; der Abruf hängt an `refreshWallet`, damit jede
  Stelle, die nach einer Runde den Kontostand auffrischt, auch das Level auffrischt (keine Rundenbildschirme anfassen).
  Level-Up-Feier einmal je Level und Gerät (`localStorage`, erste Ladung still geseedet, Muster `seenIds`). Kind-Hub: Karte
  „⭐ Lern-Level“.
- **Migration:** keine. **Testweg:** `LernLevelTests` (Integration + Kurven-Unit), Client-Methoden, Vitest für Chip/Feier und
  Kind-Hub, E2E Sohn.

## Iteration 1 — umgesetzt

**Backend (API-First).** `LearnLevel` (Gewichte 1/10/25, Kurve `Step·n·(n−1)/2` mit Step 100) und `LearnLevelService`
in `Services/Shared/LearnLevelService.cs`; die richtigen Antworten und bestandenen Tests kommen aus
`MetricsService.ValueAsync` (`CorrectReviews`, `TestsPassed`), die Pflichten als Zählung `PositionGoalRewards` je Kind.
`GET student/me/level` (`MeController.Level`) und `GET supervisor/children/{childId}/level` (`ChildrenController.GetLevel`,
Besitz über den Controller-weiten `ChildOwnershipFilter`). Vertrag `LearnLevelResponse` in
`Pugling.Contracts/Student/LearnProgressDtos.cs`, Client `StudentApi.GetMyLearnLevelAsync`/`SupervisorApi.GetLearnLevelAsync`.

**Frontend.** `src/sohn/LernLevel.tsx` (`LevelChip`, `levelUpDecision`, Marke `pugling.learnLevel.<childId>`); in
`SohnApp.tsx` hängt `refreshLevel` an `refreshWallet`, der Chip steht nach dem Avatar, die Feier läuft über `celebrate("big", …,
"applause")` ohne Münzversprechen. Kind-Hub: Karte „⭐ Lern-Level“ in `VaterKindUebersicht.tsx` (Level, XP, Rest bis zum
nächsten Level, Herkunft der XP, Balken als Schmuck).

**Vorhersage gegen Messung (Freigaben 12/13).** `FullRunTouchedActions` 371 → 373 wie vorhergesagt (ohne Zählung). Kein
Bestandstest kippte: Vitest 2129/2129 im ersten Gesamtlauf (vorher 2121 + 8 neue), keine `unknown_field`- oder
`OwnershipMatrix`-Zeile nötig.

**Fünfer-Zähler Sprint 300:**

1. Eigener Fund beim ersten Lauf von `LernLevelTests`: „fremder Vater“ war per `TestApi.AdultAsync(factory)` derselbe
   Adult 1 → Test registriert jetzt einen echten fremden Vater. Behebung ändert einen Test → zählt (Freigabe 11).
2. Eigener Fund vor der Mutanten-Probe: im Gewichte-Test ergaben „gespeichertes `Passed`“ und „nach Korrektur“ zufällig
   dieselbe Zahl (2+1 = 2+1); Mutante B8 wäre grün geblieben. Zahlen unterscheidbar gemacht (1/2/1/1) → zählt.

Die zwei Spec-Korrekturen der E2E beim ersten Schreiben (API-Abfrage vor dem Submit der UI; zweites Anmelden ohne
`abmelden`) betrafen die noch nie grün gelaufene neue Spec selbst, keinen Befund am Increment – ohne Zählung, hier offen
ausgewiesen. Strenger gelesen stünde der Zähler bei 4; auch dann greift die Halt-Grenze (> 5) nicht.

## Runde 2 — Re-Review / Abnahme

**Zähler nach den Proben (Nachtrag zu Iteration 1).** 3 und 4: die E2-Mutante blieb im ersten Probenlauf grün, weil die
Spec nur „Lern-Level 2!“ und mit dem wartenden `toHaveCount(0)` prüfte. Beide Spec-Korrekturen (jede Level-Feier, sofort
gezählt) ändern Tests am Befund einer Probe → zählen. Stand vor dem Frontend-Review: **4**.

**`pugling-reviewer`:** kein 🔴; 🟡1 Stichtag löscht die Quellzeilen → Frage [B-1880](backlog/B-1880-lern-level-ueber-den-stichtag.md),
🟡2 Nachtrags-/Selbsttests zählen → Frage [B-1881](backlog/B-1881-nachtrags-tests-im-lern-level.md); beide dokumentiert,
nicht entschieden (Freigabe 8). 🟢 Client-Test vergleicht jetzt mit dem Roh-JSON (ohne Zählung, Freigabe 10).

**`frontend-reviewer`:** 🔴1 die Kopfzeile lief mit dem Level-Chip auf 375 px seitlich über. Gemessen mit Playwright an
`index.css`: Dokumentbreite 436–454 px je nach Schrift und Münzstand, ohne Chip 375–386. Behoben (`.sohn-hud` umbricht,
unter 420 px dichtere Chips): 360/375/393 px ohne Überlauf, bei üblichem Münzstand eine Zeile. Beleg
`frontend/e2e/lern-level.spec.ts:110`. Rote Probe: ohne die CSS-Zeilen **402 > 375** an genau dieser Zeile; mit ihnen
1 passed (2.4m). **Zähler 5.**
🟡2–🟡5 bewusst nicht behoben, weil jede weitere Code-Behebung die Grenze von Freigabe 3 (> 5) risse und den ganzen Lauf
beendete. Angelegt als Defekte:

- [B-1882](backlog/B-1882-ansicht-als-kind-verbraucht-level-feier.md): Ansicht als Kind verbraucht die Feier.
- [B-1883](backlog/B-1883-level-aufstieg-ohne-ansage.md): Aufstieg ohne Ansage.
- [B-1884](backlog/B-1884-lern-level-karte-laden-oder-ausfall.md): Kind-Hub-Karte ohne `LadenOderAusfall`.
- [B-1885](backlog/B-1885-level-balken-waechst-beim-laden-von-null.md): Balken wächst beim Laden von 0 %, dazu die 🟢 6–8.

**Rollengang an der Kopie** (`kopie-server.sh … 5210`, nach dem letzten Edit gestartet, Migrationen eingespielt, per PID
beendet):

- **Sohn** (Friedrich, `auth/child`): `GET student/me/level` liefert Level 7, 2285 XP (185 von 700 im Level; 435 richtige
  Antworten, 45 Pflichten, 56 Tests), genau die Zahlen der Vater-Sicht. Die Supervisor-Route weist ihn mit 403 ab.
  Bildschirm-Durchgang mit Chip und Feier: die E2E `lern-level.spec.ts` gegen echtes UI und echten Server – 1 passed
  (2.4m) nach dem letzten Edit. Darin: Level 1 → Runde → Level 2 mit den Serverzahlen, die Feier genau einmal, nach
  erneutem Anmelden keine zweite, 375 px ohne Überlauf.
- **Vater** (Adult 1): `GET supervisor/children/{id}/level` – **Theodor Level 6** (1563 XP: 163 richtige, 40 Pflichten,
  40 Tests), **Friedrich Level 7** (2285 XP), Testjunge Level 6 (2032 XP). Ein fremdes Kind (2) ergibt 404. Die
  Kind-Hub-Karte belegt `VaterKindUebersicht.test.tsx` (Vitest).
- **Stichtag:** auf der Kopie steht `PlannerMode` bei allen Kindern auf `Off`, `PlannerSince` leer. Der Stichtag ist also
  noch nicht gelaufen; schaltet der Vater auf „verbindlich“, fielen Theodor von 6 und Friedrich von 7 auf Level 1. Das
  macht B-1880 dringlich, bevor der Planer scharf geht.
- **Creator:** Regressionszeuge – kein Pfad der Creator-Ebene im Diff, Suite grün.

**Ergebnis:** B-1156 bleibt **`in-arbeit`**, angehalten. Alle AK sind belegt (Mutantentabelle in der Story, E2E grün).
Offen sind vier 🟡 des Frontend-Reviews (B-1882–B-1885), davon zwei sichtbar für Kind bzw. Vater, dazu die Fragen
B-1880/B-1881. Eine Abnahme mit offenen Korrektheitsfunden wäre keine.

## Retrospektive

**Nachschau:** keine – Sprint 300 ist der erste Sprint dieses Laufs, es gab keine vorher abgenommene Arbeit des Laufs.
Index: `Nachgeschaut: 697 von 805 abgenommenen` (Skriptausgabe, INDEX.md nicht mitcommittet, um die anderen Spuren nicht
zu kreuzen).

**Was die eigenen Tore durchgelassen haben:** der Überlauf der Kopfzeile. Vitest rendert ohne Layout, die E2E lief im
393-px-Viewport, und dort maß niemand die Breite. Die pm-loop-Regel „Block auf einer Startseite bei 375 px messen“
(B-220) spricht von einem *Block*; einen Chip in der Kopfzeile habe ich nicht darunter gelesen. Dazu kam die E2-Mutante:
eine wartende Zusicherung (`toHaveCount(0)`) war blind für eine kurz sichtbare Feier. Die Mutantenprobe fand das vor dem
Review.

**Vorschlag j1 (nicht gelandet, Freigabe 3):** ein Tor statt Prosa – eine E2E-Spec, die jede Sohn-Seite
(Start, Pfad, Shop, Profil) bei 375 px öffnet und `document.documentElement.scrollWidth <= 375` zusichert, mit hohem
Münzstand im Seed. Sie hätte den Fund vor dem Review rot gemacht. Ohne neue Spec käme die Regel als ein Satz in
`frontend/CLAUDE.md` („Kopfzeile und Chips zählen als Block der Startseite“). Entscheidung beim Vater.

**Bewusst ungedeckt:** die Breite bei Schriftgrößen-Zoom (OS-Einstellung) – der Umbruch fängt es ab, gemessen ist es nicht.

## Abschlussbericht

- **Ergebnis:** B-1156 **angehalten auf `in-arbeit`** (`wartet_auf`: B-1882–B-1885 behoben oder vom Vater nachrangig
  gestellt). Kein Halt nach Freigabe 3: der Zähler endete bei **5** (Grenze > 5).
- **Branch:** `claude/nachtlauf-2026-12-13-j-dd90d8`, ungepusht, nicht gemergt; letzter Commit siehe `git log` (dieser
  Protokoll-Commit folgt auf `50875c1c`).
- **Tests (echte Zahlen):**
  - `dotnet test Pugling.sln -c Release` aus dem Worktree: 3621/3621, exit 0, Ratsche `FullRunTouchedActions` 373.
  - Vitest 2129/2129 (180 Dateien), `tsc -b` ok.
  - E2E `lern-level.spec.ts`: 1 passed (Ports 5314/5184). Die volle E2E-Suite lief nicht.
- **Migration:** keine.
- **Neue Stories:**
  - B-1880 (Frage), B-1881 (Frage)
  - B-1882, B-1883, B-1884, B-1885 (Defekt)
- **Fragen an den Vater:**
  1. B-1880 – soll das Lern-Level den Stichtag überleben? Dringend, solange der Planer überall noch `Off` steht.
  2. B-1881 – sollen Nachtrags- und Selbsttests im Level zählen? Das betrifft auch Missionen und Leiter.
  3. Dürfen B-1882–B-1885 vor der Abnahme von B-1156 gebaut werden (nächster Lauf), oder nimmst du B-1156 mit offenen
     🟡 ab?
  4. Vorschlag j1: Breiten-Tor für die Sohn-Seiten bei 375 px.
