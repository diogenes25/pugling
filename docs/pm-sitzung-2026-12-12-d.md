# PM-Sitzung: Nachtlauf d – Level-Leiter und Teilung der Lehrer-Hausaufgaben

**Datum:** 2026-12-12  ·  **Moderation:** PM (autonom, Nachtlauf Spur d)
**Teilnehmer:** Creator · Vater (Supervisor) · Sohn (~11, Student) · Entwickler
**Ziel:** B-221 bauen (Freigabe 9), B-09 nach „Teilen und Zusammenlegen" in drei Stories zerlegen.
**Branch:** `claude/nachtlauf-2026-12-12-d-0d41f0` ab `b38015cb` · **Id-Block:** B-1760–B-1769 · **Ports:** API 5204, Vite 5304

Freigaben 1–13 aus `docs/nachtlauf.md` gelten wörtlich. Revier: Gamification (Auszeichnungen, `GamificationService`)
samt Sohn-UI und die Backlog-Dateien zu B-09.

## Refinement

- **B-221** (`Wunsch`, Freigabe-Zeile des Nutzers vom 2026-10-23, Rest-Entscheidung 2026-11-05): von `idee` nach
  `in-arbeit` ausformuliert und geschätzt. Entscheidungen 3–6 sind Ausführung von 1–2 (Leiter im Code, alle neun
  Kennzahlen, Stufe bleibt erreicht, keine Münzen). Eine Produktfrage bleibt offen, blockiert aber nicht: ob eine
  Stufe Münzen bringt (Frage an den Vater).

## Sprint 1 — Ziel & Umfang

**Sprint-Ziel:** Der Sohn sieht auf seiner Fortschrittsseite für jede Kennzahl die Leiter 5/10/25/50/100 mit
seiner Stufe und der nächsten Schwelle, auch ohne dass der Vater eine einzige Auszeichnung angelegt hat, und eine
neue Stufe wird genau einmal gefeiert.
**Umfang:** B-221.

**Entwickler-Brief:**

- **Quelle der Wahrheit:** `AchievementLadder` (Code-Konstante: alle `ProgressMetric`-Werte × 5/10/25/50/100) und die
  neue Tabelle `LadderAwards` (Kind, Kennzahl, Schwelle, Zeitpunkt; eindeutig je Kind+Kennzahl+Schwelle; Kaskade mit
  dem Kind). `Achievements`/`AchievementAwards` bleiben unberührt.
- **Senke:** `GamificationService.EvaluateAndAwardAsync` – die eine Schreibnaht, die alle vier Aufrufer
  (`PositionPracticeController.cs:1067`, `:1242`, `PositionTestsController.cs:572`, `TowerGameService.cs:484`) schon
  passieren. Keine Punkte-Zeile, also kein Wallet-Pfad (Concurrency-Stamp unberührt).
- **Drei Nachbarn der Senke:** weitere **Schreiber** von `LadderAwards` – keine (nur die Senke); die Lesesicht
  `achievement-ladder` schreibt nicht. **Zurückhaltende Regel an derselben Ausgabe:** die Vorschau/Impersonation des
  Vaters darf keine Gamification-Zeilen schreiben (`ImpersonationTests.cs:570` zählt `AchievementAwards`) → dort
  `LadderAwards` ergänzen. **Lazy-Vorbedingung:** keine (die Kennzahl wird bei jeder Auswertung frisch gerechnet).
- **Leser derselben Zahl unter anderem Namen:** `AchievementStatus.Current` rechnet denselben Wert über
  `MetricsService.ValueAsync(…, null, null, …)` – die Leiter nutzt denselben Aufruf, keine zweite Zählweise.
- **Migration:** `AuszeichnungsLeiter` (neue Tabelle, keine Datenumformung), an einer Kopie der echten DB proben.
- **Guards (vorhergesagt, ohne Zählung nach Freigabe 12):** neue FK `LadderAward.ChildId` → Zeile in
  `SchemaGuardTests` (Löschverhalten-Liste, `Cascade`); eine neue Route `GET student/me/achievement-ladder` →
  `EndpointCoverageGuard.FullRunTouchedActions` +1. Kein neuer Fehlercode, kein neuer Routenparameter-Typ.
- **Bestandstests, die die Story kippt (Freigabe 13):** keine vorhergesagt.
- **Testweg:** `AuszeichnungsLeiterTests` (Integration), Vitest für das Panel, Kopie-Server-Probe, Rollengang als Sohn.

## Iteration 1 — umgesetzt

- **Backend:** `LadderAward` (Tabelle `LadderAwards`, eindeutig je Kind+Kennzahl+Schwelle, Kaskade mit dem Kind),
  Migration `20261212085453_AuszeichnungsLeiter` (nur die neue Tabelle). `AchievementLadder` (Schwellen und Kennzahlen
  im Code), `GamificationService.AwardLadderAsync` an der Schreibnaht (sieben Zählkennzahlen) und
  `AwardDayLadderAsync` nach dem Commit der Tagestruhe (`DailyBoxService`; `DaysComplete`, `StreakDays`).
  `MetricsService.LifelongValuesAsync` rechnet den Tages-Scan einmal für beide Tageskennzahlen und liefert die längste
  je erreichte Serie (`LifelongMetrics.Peak`). Lesesicht `GET student/me/achievement-ladder` (bucht nichts).
- **Frontend:** `LadderPanel` auf „Fortschritt" unter der Badge-Galerie (Stufe je Kennzahl, „27/50 · noch 23"),
  Feier über `takeFreshAchieved` (Schlüssel je Kind). `useCelebration` stellt Meilenstein-Feiern hintereinander statt
  sie zu ersetzen (Review-Fund).
- **Rote Tore aus diesem Diff (Zähler, Freigabe 12):**
  1. `ConventionGuardTests.Unpaginierte_Array_GETs_Sind_Gepinnt`: erwartet 39, gemessen 40 → Pin-Zeile mit Grund.
  2. `SchreibwegMessungTests.Nach_Vergebener_Truhe…(5/15)`: erwartet 1, gemessen 3 → Marker geschärft (die
     `NewWords`-Zählung ist keine Tagessicht).
  3. Dahinter echte Kosten: Abgabe mit vergebener Truhe 44→75 (5 Pos.) bzw. 54→86 (15 Pos.) Kommandos, Leiter-GET an der
     DB-Kopie warm ~0,3 s, kalt bis 1,5 s → Tageskennzahlen an die Truhe, ein gemeinsamer Tages-Scan; danach 44→55 / 54→66.
- **Vorhergesagt (ohne Zählung):** `SchemaGuardTests` Kaskaden-Zeile `LadderAward.ChildId`,
  `EndpointCoverageGuard` 364→365, `ImpersonationTests` zählt `LadderAwards` mit.
- **Review `pugling-reviewer`:** 🟡1 eine Serien-Stufe konnte aus der Sicht verschwinden bzw. nie gebucht werden (die
  Truhen-Regel ist nicht „Tag vollständig", ein Kind ohne Belohnungsziele bekommt nie eine Truhe) → Zähler 4: die
  Serien-Stufe misst die längste je erreichte Serie (Tests `Gerissene_Serie_Behaelt_Ihre_Stufe`,
  `Unterbrochene_Tage_Sind_Keine_Serie`). 🟢2 `CancellationToken.None` nach dem Commit, 🟢4 403-Fall
  (`Leiter_Ist_Nur_Fuer_Das_Kind`) mitgenommen; 🟢3 und 🟢5 ohne Änderung.
- **Review `frontend-reviewer`:** 🟡 zwei Feiern auf derselben Seite – die zweite ersetzt die erste, die schon als
  gesehen gemerkt ist und nie wieder kommt → Zähler **5**: Warteschlange für `medium`/`big` in `useCelebration`
  (`Celebration.test.tsx`, zwei Fälle). 🟢 „noch 50 bis 50" → „0/50 · noch 50" mitgenommen; 🟢 Turm-Zeilen bei 0 und
  🟢 Id-Schema < 1000 ohne Änderung (Produktfrage bzw. heute fest).
- **Zähler Sprint 1: 5** (Grenze nicht überschritten).

## Runde 1 — Prüfung & Abnahme

- **Mutantenprobe** (21 Mutanten, Tabelle im `## Verlauf` von B-221): 19 rot wie erwartet, B7 grün wie erwartet
  (reiner Laufzeitschutz), **B14 erwartet rot, gemessen grün** – `LongestStreak` ohne den Sprung über pflichtfreie Tage
  sieht kein Test, weil kein Testkind einen pflichtfreien Tag in der Serie hat. Bekannte Lücke, nicht geschlossen (ein
  weiterer Test wäre der sechste Fund).
- **Rollengang** an der Kopie (API 5204, Vite 5304, eingebauter Browser) – Sohn, Vater, Creator; Einzelheiten im
  `## Verlauf` von B-221. Leiter-GET an der Kopie im Leerlauf 0,14–0,57 s (Theodors `me/achievements` daneben 0,18–0,24 s).
- **Volle Suite #2** (Release, parallel zu Vitest und Kopie-Server, 50 min): **3542/3543**, rot nur
  `SchreibwegMessungTests.Messung_Verlauf` mit `TaskCanceledException` (HttpClient-Timeout 100 s, Lauf 1 min 47 s); die
  Klasse allein danach 5/5 grün. Kein Defekt aus dem Diff (`Messung_Verlauf` ruft die Leiter nicht), Last. Suite #3 ohne
  parallele Last: siehe Abschlussbericht.
- **Vitest:** 176 Dateien, **2023/2023**; `tsc -b` exit 0.

## Retrospektive

**Nachschau:** Der Vorsprint dieser Spur (Nachtlauf 2026-12-11-d) hat nichts abgenommen (B-1416/B-1441 sind seit
2026-12-11 nachgeschaut, B-1312 ist `in-arbeit`) – für Spur d nichts nachzusehen. Die übrigen 13 Stories ohne
`nachgeschaut` aus dem Lauf vom 2026-12-11 (u. a. B-1650, B-1690, B-1710/B-1711) liegen im Revier der Spuren a–c;
sie hier zu bearbeiten, hieße deren Backlog-Dateien parallel zu ändern. Index: Nachgeschaut 673 von 777.

**Was die eigenen Tore durchgelassen haben:** Beide 🟡 kamen aus den Reviews, keines aus Tests oder Toren:
(1) Entscheidung 7 verlegte das Buchen der Tageskennzahlen an die Truhe – deren Bedingung (`RewardsUnlocked`) ist eine
andere als die Regel des Werts („Tag vollständig"). Der Brief nannte die Senke, aber nicht die Bedingung des neuen
Auslösers. (2) Die Feier einer zweiten Fläche auf derselben Seite verdrängte die erste; der Brief sah `celebrate` als
gegeben an, nicht als geteilte Ressource. Dazu die Mutantenlücke B14: die Test-Fixtures kennen keinen pflichtfreien Tag
innerhalb einer Serie.

**Vorschlag (nicht gelandet, Freigabe 3):** (d1) Im Entwickler-Brief, wenn eine Story eine Buchung an einen **anderen
Auslöser** hängt (Truhe statt Antwort): eine Zeile „Bedingung des Auslösers ≠ Regel des Werts? Welche Fälle feuern nie?".
Prosa in `pm-loop` Step 4; ein Tor ist nicht möglich. (d2) Ein `TestApi`-Helfer „Kind mit Pause/Sonntag in der Serie",
damit Serien-Logik pflichtfreie Tage messen kann (schlösse B14; Kandidat für B-1763, nicht angelegt).

**Bewusst ungedeckt:** B14 (s. o.); die Reihenfolge mehrerer Feiern in der Warteschlange folgt dem Eintreffen.

## Abschlussbericht

- **Abgenommen:** B-221 (Level-Leiter für Auszeichnungen). **Geteilt (nicht gebaut):** B-09 → B-1760 (Klasse/Beitritt/
  Auth-Wand), B-1761 (Auftrag/Frist/Erledigungssicht), B-1762 (Sichtbarkeit beim Kind), alle `ausformuliert`; B-09
  `verworfen` mit `ersetzt_durch`. **Angehalten:** keine.
- **Branch:** `claude/nachtlauf-2026-12-12-d-0d41f0` (ab `b38015cb`, ungepusht, nicht nach `main`). Commits: `15d307ab`
  (B-09-Teilung), danach der B-221-Commit (letzter Commit des Laufs).
- **Tests:** `dotnet test Pugling.sln -c Release` #3 **3541/3543** – die zwei roten (`OpenApiExampleTests.OpenApi_Schema_…`,
  `ContractDocumentTests.Vertragsdokument_…`) sind HttpClient-Timeouts unter Last, beide Klassen allein grün (5/5); #2
  3542/3543 mit demselben Muster an `Messung_Verlauf`. Vitest **2023/2023** (176 Dateien), `tsc -b` 0.
- **Migration:** `20261212085453_AuszeichnungsLeiter` (neue Tabelle `LadderAwards`, keine Datenumformung), an einer Kopie
  der echten DB geprobt; vor dem Heimnetz-Start wie üblich erneut an einer Kopie.
- **Berührte Dateien:** Backend `Models/GamificationEntities.cs`, `Data/PuglingDbContext.cs`, Migration + Snapshot,
  `Services/Shared/{AchievementLadder,LifelongMetrics}.cs` (neu), `GamificationService.cs`, `MetricsService.cs`,
  `DailyBoxService.cs`, `Controllers/Student/MeController.cs`, `Pugling.Contracts/Student/LearnProgressDtos.cs`; Tests
  `AuszeichnungsLeiterTests.cs` (neu), `SchemaGuardTests`, `ConventionGuardTests`, `EndpointCoverageGuard`,
  `ImpersonationTests`, `SchreibwegMessungTests`; `docs/openapi/v1.json`, `docs/api-examples/*` und
  `OpenApi/openapi-examples.generated.json` (von den Doku-Tests neu geschrieben); Frontend `components/Celebration.tsx`
  (+Test), `sohn/GamificationPanels.tsx` (+Test), `sohn/SohnProgress.tsx` (+Test), `lib/api.ts`, `lib/types.ts`,
  `i18n/de.ts`, `i18n/en.ts`; Backlog B-221, B-09, B-1760–B-1762, `INDEX.md`.
- **Zähler Sprint 1:** 5 (Grenze erreicht, nicht überschritten).
- **Offene Fragen an den Vater:** (1) Soll eine Leiter-Stufe Münzen bringen, und wie viele? Heute nur Abzeichen und Feier.
  (2) Sollen Kennzahlen bei 0 (z. B. die drei Turm-Zeilen für ein Kind, das nie gespielt hat) eingeklappt werden?
- **Nachfolge (nicht angelegt):** Retro-Vorschläge (d1) Auslöser-Bedingung im Brief, (d2) Test-Helfer mit pflichtfreiem
  Tag (schlösse Mutantenlücke B14).
