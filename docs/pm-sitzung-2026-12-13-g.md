# PM-Sitzung: Nachtlauf g – Vater-Startseite (B-748 + B-592)

**Datum:** 2026-12-13  ·  **Moderation:** PM (Nachtlauf g, unbeaufsichtigt)
**Teilnehmer:** Creator · Vater (Supervisor) · Sohn (~11, Student) · Entwickler
**Ziel:** Die Startkarte je Kind beantwortet dem Vater am Morgen drei Fragen – letzter Pflichttag geschafft?, Lernstand?,
Chance auf die nächste Arbeit? – und sagt ihm, solange es noch hilft, was heute an Malus droht.

Auftrag: Spur g der Läufe g–j (Revier `ChildrenGlanceService`, Glance-DTOs, `VaterDashboard`/`HeuteKind`, Startseiten-Tests).
Freigaben 1–13 aus `docs/nachtlauf.md`. Beide Stories stehen auf `geschaetzt` mit `## Entscheidungen` (im Auftrag des Nutzers,
2026-12-12) und sind nach Freigabe 8 baubar. Branch `claude/nachtlauf-2026-12-13-g-84b64f`; der Worktree stand beim Start auf
1c6f01fe und wurde per `git merge --ff-only main` auf 901b3c7a vorgespult.

## Sprint 270 — Ziel & Umfang

**Sprint-Ziel (Vater):** „Ich öffne am Morgen die Startseite und sehe je Kind ohne Klick, ob es am letzten Pflichttag die
Tagesmission geschafft hat, auf welcher Notenstufe es steht, was ich von der nächsten Arbeit erwarten kann – und, solange
noch Zeit ist, wie viele Münzen heute drohen.“ Widerlegbar im Rollengang: zwei Kinder, eines erfüllt, eines verpasst; die
Karten widersprechen der Kurs-Ampel nicht, die Drohzahl gleicht der Buchung danach.

**Umfang:** B-748 (M), B-592 (S) – beide `wo: beides`, keine Migration, kein Vertragsbruch.

### Entwickler-Brief

**Quelle der Wahrheit (Senken):**

- *Letzter Pflichttag* (B-748 E1/E2): dieselben Tage wie die Kurs-Ampel – `ChildrenDashboardService.ChildDaysAsync` im Fenster
  today−7…today−1, das der Glance-Service schon lädt. Gewählt wird der jüngste Tag, der ein Wochen-Lerntag ist
  (`ChildDutyDays.IsWeekday`, wird dafür öffentlich), Ausgang aus `DutyDone`: `true` → Done, `false` → Missed, `null` → Pause.
  Keine eigene Tagesrechnung, Tagesgrenze nur über `LearningDay` (der Controller reicht `learningDay.Today`).
- *Notenstufe / erwartete Note* (B-748 E3/E6): `SubjectLevelService.ReadAsync` – dieselbe Lesart wie `supervisor/children/{id}/subject-levels`
  im Kind-Hub (lazy bewertend, wie B-742 E3 es für den Vater-Lesezugriff vorsieht). Maßgebliches Fach: das der nächsten Arbeit;
  hat sie keins oder gibt es keine, das Fach mit den meisten Pflicht-Positionen in den heute aktiven Plänen (Gleichstand: Fachname).
  Erwartete Note = Stufe des Fachs der nächsten Arbeit, Ampel 1–3 gut / 4 wackelig / 5–6 gefährdet, Quelle `SubjectLevel`.
  Ohne Fach oder Stufe `null` → „noch keine Einschätzung“.
- *Drohender Malus* (B-592 E3/E4): der Preis, den das Kind sieht (`PositionStatus.PenaltyCoins` bei `OwesDuty`, B-1022) – heute als
  Ausdruck in `ComputeDayAsync` inline. **Eine Senke:** Helfer `PositionProgressService.PriceOn(pos, cadence, day, dutyDays)`
  ersetzt den Inline-Ausdruck und rechnet in der schlanken Tagesrechnung `DayGoalsAsync` die offenen, geschuldeten Preise je
  Tages-/Wochenpflicht mit. Sonntag/Pause (`!IsDutyDay(today)`) → 0/`null`; Wochenbetrag erst ab Freitag, sonst `null`.

**Drei Nachbarn je neuem Feld:**

- *Schreiber* des Preises: `SettleClosedPeriodsAsync` (Positions-Malus) und die Tagesaufgaben-Buchung (`TaskPenaltyCoinsOn`,
  B-1037/B-1041) – die Anzeige liest dieselbe Quelle; der Regressionstest vergleicht Anzeige vor Mitternacht mit Buchung danach
  (B-592 AK 3) und Abzug mit/ohne Abruf (AK 5).
- *Zurückhaltende Regel an derselben Ausgabe:* der Erstspiel-Riegel B-535 (die Buchung beginnt erst mit dem ersten Spiel, die
  Kinder-Anzeige zeigt den Preis trotzdem, B-1024). Die Vater-Zeile folgt der Kinder-Anzeige (E3 „dieselbe Regel wie die
  Kinder-Anzeige“); der AK-3-Test setzt darum ein gespieltes Fach auf. `PositionStatus.OwesDuty` ist der zweite Riegel.
- *Andere Leser derselben Zahl:* Sohn-Startseite/Warteschlange (`ChildQueueService` `s.OwesDuty ? s.PenaltyCoins : 0`), Positions-Vertrag
  `PositionStatus.PenaltyCoins` – beide lesen weiter `ComputeDayAsync`, also den neuen Helfer. Notenstufe: Kind-Hub
  `NotenstufenSection` (gleicher Service). „Pflicht geschafft“: Kurs-Ampel (gleiche Tage), Tagesauswertung (B-1840, bewusst nicht).
- *Lazy Vorbedingung:* die Notenstufe entsteht am ersten Zugriff des Tages. Fall „Abruf vor jeder Bewertung“ ist der Normalfall des
  Tests (Glance zuerst); kein Ereignis hängt daran.

**Wächter-Checkliste:** kein neuer Fehlercode, **keine neue Route** (nur additive Felder an `GET supervisor/children/at-a-glance`) →
`EndpointCoverageGuard.FullRunTouchedActions` bleibt unverändert (Ratsche ±0), kein neuer Routen-Parametertyp, kein Datum in einer
Meldung. Lösungsfeld-Regel: keine Felder `Answer`/`Solution`/…; die Glance ist Supervisor-gegated.

**Vorhergesagte Pflichtzeilen und Bestandstests (Freigaben 12/13):**

- `frontend/src/vater/VaterDashboard.test.tsx:29-38` – die Blick-Fixtur kennt die neuen Felder nicht; sie bekommt `lastDutyDay`,
  `level`, `duty.penaltyCoinsToday/penaltyCoinsWeek` und an der Arbeit `expectedGrade/outlook/expectedGradeSource`.
- `backend/Pugling.Api/Services/Shared/PositionProgressService.cs:780` `PlanDayGoals` – interner Record bekommt zwei Felder
  (kein Test, nur Konstruktor :804).
- `docs/api-examples/` – kein Capture der Glance gefunden (grep `at-a-glance` leer), also kein Byte-Nachzug.
- `VaterKindUebersicht.test.tsx:13-18` (Kind-Hub, Spur j) bleibt **unangetastet**: der Kind-Hub liest die neuen Felder nicht.

**Reihenfolge:** Vertrag (additiv, nachgestellt) → `PriceOn` + `DayGoalsAsync` → `ChildrenGlanceService` (letzter Tag, Stufe,
erwartete Note, Malus) → Integrationstests (neue Datei `VaterMorgenblickTests.cs`, eigene `LerntageWebAppFactory`-Uhr) → Client
(`Pugling.Client` gibt den Record unverändert durch, keine neue Methode) → `contract.ts`/`types.ts` → `blick.ts` +
`HeuteKind` → Vitest → E2E-Spec Startseite.

**Migration:** keine. **Testweg:** `dotnet test Pugling.sln -c Release` im Worktree, Vitest, tsc, E2E mit eigenen Ports
(5311/5181), Mutanten in Debug.

## Iteration 1 — umgesetzt

**Backend (API-First, additiv):**

- `ChildrenGlanceDtos.cs`: `ChildGlance` + `LastDutyDay` (`GlanceLastDay`: Datum, `Done`/`Missed`/`Pause`) und `Level`
  (`GlanceLevel`: Fach, Notenstufe); `GlanceClassTest` + `ExpectedGrade`, `Outlook` (`Good`/`Shaky`/`AtRisk`),
  `ExpectedGradeSource` (`SubjectLevel`); `GlanceDuty` + `PenaltyCoinsToday`, `PenaltyCoinsThisWeek` (nur Fr–So).
- `PositionProgressService`: der Preis einer offenen Pflicht steht in **einem** Helfer `PriceOn` (Tagesaufgabe des scharfen
  Planers oder Positions-Malus) – die Kinder-Tagessicht (`ComputeDayAsync`) und die schlanke `DayGoalsAsync` lesen ihn beide.
- `ChildrenDashboardService.GlanceDay` summiert die offenen Preise je Taktung; `ChildrenGlanceService` nimmt den letzten Werktag
  aus `ChildDaysAsync` (dieselben Tage wie die Kurs-Ampel), die Stufe aus `SubjectLevelService.ReadAsync` (Fach der nächsten
  Arbeit, sonst das Fach mit den meisten Pflicht-Positionen) und die Ampel aus der Stufe (1–3/4/5–6).
- `DutyCalendar.IsWeekday` ist öffentlich (die Glance braucht „Werktag“ ohne Pause-Abzug).
- Dev-Seed `MorningGlanceSeed` (Schalter `Seed:MorningGlance`, nur E2E): ein vergangener Tag ist über die API nicht spielbar.

**Frontend:** `blick.ts` (`letzterTagText`, `lernstandText`, `chanceText`, `drohtText`, `TAGESAUSGANG`, `AUSSICHT`) und eine
Komponente `BlickZeilen` in `VaterDashboard.tsx`: letzter Pflichttag → Notenstufe mit Wort der Ampel → Klassenarbeit → „offen ·
heute droht“ → Kurs → Hausaufgaben. Jede Ampel trägt Wort **und** Form (✓/✗/–, ●/▲/■), die Farbe nur zusätzlich.

**Review:** `pugling-reviewer` kein 🔴, zwei 🟡: (1) Anzeige und Buchung weichen in Randfällen ab (ungespielter Plan,
Einführungstag, Woche unter dem Planer) – als bewusster Ist-Stand per Test festgehalten, Lücke an B-1840 notiert; (2) es gibt keine
Stufen-Historie, der Vorwochen-Pfeil aus Entscheidung 6 („wenn vorhanden“) entfällt darum. `frontend-reviewer` kein 🔴, zwei 🟡:
die erwartete Note stand doppelt (Notenstufe 5 und „Note 5 erwartet“) und machte die Karte hoch → die Chance steht jetzt als Wort
auf der Notenstufen-Zeile, die Stufe ist zugleich ihre sichtbare Quelle; der Ausfalltext nannte die neuen Zeilen nicht → nachgezogen.

**Freigabe-Zähler Sprint 270:** 5 (Regex-Anker in `VaterDashboard.test.tsx`, `duty()`-Vorgaben in `blick.test.ts`, Pin-Test der
Preis-/Buchungslücke, doppelte Note, Ausfalltext). Ohne Zählung: Backend-🟡2 (nur Doku), alle 🟢.

**Verifikation (nach dem letzten Edit):** `dotnet test Pugling.sln -c Release` 3624/3624 grün (exit 0); Vitest 848/848, `tsc -b` 0;
volle E2E-Suite (Ports 5311/5181) 235 grün, 1 übersprungen, 1 rot: `rueckmeldung.spec.ts:35` hing unter Volllast auf „Runde wird
geladen…“, allein mit `vater-morgenblick.spec.ts` zusammen 2/2 grün → [B-1850](backlog/B-1850-rueckmeldung-e2e-runde-laedt-unter-volllast.md)
(Sohn-Runde, nicht im Revier). Neue Spec `vater-morgenblick.spec.ts` grün in der vollen Suite.

**Mutantenprobe** (`.claude/scripts/mutant-probe.py`, Debug, Backend gegen `VaterMorgenblickTests|ChildrenGlanceTests`, Frontend
gegen Vitest `VaterDashboard`/`blick`):

Gemessen an `901b3c7a + Arbeitsbaum geändert`, 2026-12-13 13:50.

| Mutante | Stelle | erwartet | gemessen | Anmerkung |
| --- | --- | --- | --- | --- |
| B1 Woche erst ab Freitag | backend/Pugling.Api/Services/Supervisor/ChildrenGlanceService.cs:41 | red | red | – |
| B2 Woche ab Freitag genannt | backend/Pugling.Api/Services/Supervisor/ChildrenGlanceService.cs:41 | red | red | – |
| B3 Sonntag/Pause: Woche nicht genannt | backend/Pugling.Api/Services/Supervisor/ChildrenGlanceService.cs:61 | red | red | – |
| B4 offenes Ziel zaehlt nur offen | backend/Pugling.Api/Services/Shared/PositionProgressService.cs:812 | red | red | – |
| B5 nur geschuldete Pflicht kostet | backend/Pugling.Api/Services/Shared/PositionProgressService.cs:812 | red | red | – |
| B6 Wochenpreis gezaehlt | backend/Pugling.Api/Services/Shared/PositionProgressService.cs:815 | red | red | – |
| B7 Wochenpreis nicht im Tag | backend/Pugling.Api/Services/Shared/PositionProgressService.cs:815 | red | red | – |
| B8 Tagespreis gezaehlt | backend/Pugling.Api/Services/Shared/PositionProgressService.cs:820 | red | red | – |
| B9 scharfe Aufgabe: Betrag des Kindes | backend/Pugling.Api/Services/Shared/PositionProgressService.cs:501 | red | red | – |
| A1 letzter Tag = Werktag | backend/Pugling.Api/Services/Supervisor/ChildrenGlanceService.cs:72 | red | red | – |
| A2 erfuellt -> Done | backend/Pugling.Api/Services/Supervisor/ChildrenGlanceService.cs:75 | red | red | – |
| A3 ohne Pflicht -> Pause | backend/Pugling.Api/Services/Supervisor/ChildrenGlanceService.cs:77 | red | red | – |
| A4 verpasst -> Missed | backend/Pugling.Api/Services/Supervisor/ChildrenGlanceService.cs:76 | red | red | – |
| A5 Stufe: Fach der Arbeit | backend/Pugling.Api/Services/Supervisor/ChildrenGlanceService.cs:91 | red | red | – |
| A6 nur Pflicht-Positionen zaehlen | backend/Pugling.Api/Services/Supervisor/ChildrenGlanceService.cs:106 | red | red | – |
| A7 meiste Pflicht gewinnt | backend/Pugling.Api/Services/Supervisor/ChildrenGlanceService.cs:112 | red | red | – |
| A8 Ampel gut bis 3 | backend/Pugling.Api/Services/Supervisor/ChildrenGlanceService.cs:121 | red | red | – |
| A9 Ampel 4 wackelig | backend/Pugling.Api/Services/Supervisor/ChildrenGlanceService.cs:122 | red | red | – |
| A10 erwartete Note aus dem Fach der Arbeit | backend/Pugling.Api/Services/Supervisor/ChildrenGlanceService.cs:156 | red | red | – |
| A11 Quelle genannt | backend/Pugling.Api/Services/Supervisor/ChildrenGlanceService.cs:159 | red | red | – |
| B10 Besitzfilter (B-592 AK 4) | backend/Pugling.Api/Services/Supervisor/ChildrenDashboardService.cs:45 | red | red | – |
| F1 nichts droht -> keine Zeile | frontend/src/vater/blick.ts:138 | red | red | – |
| F2 nur Vortag heisst Gestern | frontend/src/vater/blick.ts:101 | red | red | – |
| F3 Pause neutral | frontend/src/vater/blick.ts:90 | red | red | – |
| F4 ohne Schaetzung benannt | frontend/src/vater/blick.ts:129 | red | red | – |
| F5 Ton der Tageszeile | frontend/src/vater/VaterDashboard.tsx:205 | red | red | – |
| F6 Drohzeile gezeigt | frontend/src/vater/VaterDashboard.tsx:221 | red | red | – |
| F8 Chance auf der Notenstufe | frontend/src/vater/blick.ts:114 | red | red | – |
| F9 Ton der Notenstufe | frontend/src/vater/VaterDashboard.tsx:209 | red | red | – |
| F7 Wort der Ampel | frontend/src/vater/blick.ts:120 | red | red | – |

Grundlinie nach dem Zurückspielen: green.

## Runde 1 — Re-Review / Abnahme

- **Vater (Rollengang an der Kopie der echten DB, `kopie-server.sh` :5207, Vite :5182 gegen die Kopie, 375 px, Sonntag 13.12.):**
  „Oben steht bei allen dreien ‚✗ Gestern (Sa 12.12.): Tagesmission verpasst‘ – Sonntag ist frei, also gilt der Samstag. Theodor
  Notenstufe Englisch 5, der Testjunge Französisch 6, bei Friedrich steht die Mathe-Arbeit am Mittwoch ohne Einschätzung, weil
  es für Mathe keine Stufe gibt. Heute droht nichts, es ist Sonntag.“ Karte Friedrich 303 px (Blick 184 px), erste Karte bei
  y=158, zweite bei y=471. Fund: bei Friedrich steht „noch keine Einschätzung“ zweimal →
  [B-1851](backlog/B-1851-keine-einschaetzung-doppelt-auf-der-karte.md), bewusst draußen (Zähler bei 5, Ziel hält ohne).
  Die Werktagsfälle (gestern erfüllt/verpasst, „offen · heute droht −5 Münzen“, Chance „gefährdet“) trägt die E2E-Spec mit
  dem Seed `MorningGlanceSeed`. **Abgenommen.**
- **Sohn (Regressionszeuge):** kein Pfad des Sohns im Diff; der Preis-Helfer `PriceOn` ersetzt nur einen Ausdruck in
  `ComputeDayAsync` (Kinder-Tagessicht), Suite grün inklusive der Tagessicht-Tests; Sohn-E2E grün bis auf B-1850 (allein grün).
- **Creator (Regressionszeuge):** kein Creator-Pfad im Diff, Suite und Creator-Specs grün.

**Sprint-Ziel gehalten:** der Vater sieht morgens je Kind gestern/Notenstufe/Chance/Drohung oben auf der Karte, ohne Widerspruch zur
Kurs-Ampel. B-748 und B-592 **abgenommen**.

## Retrospektive

**Nachschau:** Index „Nachgeschaut: 697 von 805 abgenommenen“. Dieser Lauf hatte keinen eigenen Vor-Sprint; die Nachschau der
gemergten Läufe a–f liegt bei der Merge-Sitzung, hier nicht gesetzt.

- **Was die eigenen Tore durchgelassen haben:** die doppelte „noch keine Einschätzung“ (B-1851) sah weder Vitest noch E2E noch der
  Frontend-Review – sie entstand **durch** die Review-Korrektur (Chance auf die Notenstufen-Zeile gezogen), der Zusatz an der
  Arbeitszeile blieb stehen. Gefunden hat sie erst die echte Zeile an der Kopie (Mathe-Arbeit ohne Stufe), wie die
  pm-loop-Regel zu importierten Zeilen vorhersagt; die Seed-Kinder der E2E haben immer eine Stufe.
- **Der eine Mechanismus (Vorschlag, nicht gelandet):** eine Vitest-Zusicherung „jede Zeile einer Karte ist verschieden in ihrem
  Hinweistext“ wäre zu speziell. Tragfähiger: der Seed `MorningGlanceSeed` bekommt ein drittes Kind mit einer Arbeit in einem Fach
  **ohne** Stufe, und die E2E-Spec zählt „noch keine Einschätzung“ auf der Karte (`toHaveCount(1)`) – so prüft die Maschine die
  Import-Form, die bisher nur der Rollengang sah. Bewusst nicht gelandet: es wäre ein neues Tor bzw. ein Fund-Fix über dem Zähler.
- **Bewusst ungedeckt:** Anzeige vs. Buchung beim ungespielten Plan (B-535-Tor) – festgehalten per Test, Entscheidung beim Vater.

## Abschlussbericht

- **Abgenommen:** B-748 (Vater-Morgenübersicht), B-592 (Vater-Zeile „offen · heute droht −X“). **Angehalten:** keine.
- **Branch:** `claude/nachtlauf-2026-12-13-g-84b64f` (ungepusht, nicht gemergt), Basis 901b3c7a; letzter Commit siehe `git log`.
- **Tests:** Release 3624/3624, Vitest 848/848, tsc 0, E2E 235 grün / 1 übersprungen / 1 rot (B-1850, allein grün), Mutanten 30/30 rot.
- **Migration:** keine. **Vertrag:** additiv (`ChildGlance`, `GlanceDuty`, `GlanceClassTest`); `docs/openapi/v1.json` nachgezogen.
- **Neue Stories:** B-1850 (Rückmeldungs-E2E unter Volllast), B-1851 (doppelte „noch keine Einschätzung“).
- **Merge-Hinweise:** `PriceOn` in `PositionProgressService` kann mit Spur h kollidieren; `DutyCalendar.IsWeekday` jetzt öffentlich;
  Seed `MorningGlanceSeed` legt den Morgen-Vater als Adult #6 an (E2E-Login hängt an der Seed-Reihenfolge in `Program.cs`).
- **Fragen an den Vater:**
  1. Ein nie gespielter Plan zeigt dir „droht −5“, gebucht wird aber nichts (B-535: Abrechnung erst ab dem ersten Spiel). Soll die
     Zeile dann schweigen, oder soll die Buchung ab Plan-Start greifen? (gleiche Wurzel wie B-1840)
  2. Der Vorwochen-Pfeil an der Notenstufe entfällt, weil es keine Stufen-Historie gibt. Lohnt eine Historie (eigene Story)?
  3. Ohne nächste Arbeit zeigt die Karte das Fach mit den meisten Pflicht-Positionen – passt das, oder lieber das schwächste Fach?

## Runde 2 — Fragen an den Vater, entschieden im Auftrag des Nutzers

Auftrag des Nutzers am 2026-12-13 im Dialog dieser Sitzung (wörtlich): „bau B-1851 gleich mit und Beantworte die Fragen an den
Vater selber nach deinen eigenen Empfehlungen.“ Die drei Fragen aus dem Abschlussbericht, entschieden nach Empfehlung:

1. **Ungespielter Plan: der Ist-Stand bleibt.** Die Vater-Zeile folgt weiter der Kinder-Anzeige (B-592 Entscheidung 3, B-1022), die
   Buchung weiter dem Erst-Spiel-Tor (B-535). Begründung: Vater und Kind sehen dieselbe Zahl, und Kinder werden nie für einen Plan
   bestraft, den sie nie geöffnet haben. Die Übertreibung trifft nur einen nie gestarteten Plan, und dort treibt sie den Start an.
   Kosten: keine. Der Pin-Test `VaterMorgenblickTests.Ungespielter_Plan_Droht_Wie_Beim_Kind_Ohne_Buchung` hält das fest.
2. **Keine Stufen-Historie, der Vorwochen-Pfeil entfällt.** Begründung: eine Historie wäre eine neue Tabelle mit Migration für einen
   Pfeil, während die Probe-Note (B-1752) die Einschätzung ohnehin bald genauer macht. Ist B-1752 gebaut, wird das neu bewertet.
   Kosten: keine.
3. **Ohne nächste Arbeit bleibt das Fach mit der meisten Pflicht.** Begründung: das ist das Fach, an dem das Kind gerade arbeitet.
   Das schwächste Fach machte die Karte dauerhaft rot über ein Fach, das gerade nicht dran ist. Kosten: keine.

## Sprint 271 — B-1851

**Sprint-Ziel:** Der Vater liest auf jeder Karte „noch keine Einschätzung“ höchstens einmal und weiß trotzdem bei jeder Arbeit,
ob es eine Einschätzung gibt.
**Umfang:** B-1851 (Auftrag des Nutzers, Größe XS, `frontend` plus E2E-Seed).

### Entwickler-Brief

- **Senke:** `chanceText` in `frontend/src/vater/blick.ts`, gelesen nur von `BlickZeilen` (`VaterDashboard.tsx`). Der Zusatz an der
  Arbeitszeile erscheint künftig nur, wenn die Notenstufen-Zeile eine Stufe zeigt, die Arbeit aber keine Einschätzung hat. Das ist
  genau der Fall, in dem die Arbeit **kein** Fach hat (`subjectId` leer) und die Stufe aus dem Fach mit der meisten Pflicht kommt
  (`ChildrenGlanceService.LevelAsync`, Zweig ohne `testSubjectId`). Ohne Stufe sagt die Notenstufen-Zeile es schon.
- **Nachbarn:** `lernstandText` (dieselbe Antwort ohne Stufe), der Kind-Hub liest `chanceText` nicht (grep), kein Backend-Leser.
- **Seed:** `MorningGlanceSeed` bekommt ein drittes Kind mit einer Mathe-Arbeit und Englisch-Plan, damit die E2E die Import-Form
  (Arbeit in einem Fach ohne Stufe) zählt: `toHaveCount(1)` (Retro-Vorschlag aus Sprint 270).
- **Vorhergesagte Zeilen:** `blick.test.ts` (Fälle zu `chanceText`), `VaterDashboard.test.tsx` (Fixtur), die E2E-Spec.
  Keine Route, kein Vertrag, keine Migration.

### Iteration — umgesetzt

- `chanceText(test, level)`: der Zusatz steht nur, wenn eine Stufe gezeigt wird, die Arbeit aber keine Einschätzung hat.
  `BlickZeilen` reicht `blick.level` durch.
- Der Seed `MorningGlanceSeed` hat ein drittes Kind „Aa-Morgen ohne Stufe“: Englisch-Plan, Mathe-Arbeit in 3 Tagen. Die E2E-Spec hat
  einen zweiten Fall mit `toHaveCount(1)` (der Retro-Vorschlag aus Sprint 270, jetzt mit dem Auftrag gelandet).
- **Verifikation:**
  - Vitest `VaterDashboard`/`blick` 35/35 grün, `tsc -b` 0.
  - E2E `vater-morgenblick.spec.ts` 2/2 grün. Rote Probe: ohne `level != null` fällt der neue Fall an `toHaveCount(1)` (2 statt 1);
    in einem zweiten Probelauf fiel nur dieser Fall.
  - Release-Suite 3623/3624: rot war `SchreibsperreFensterTests.Etappe_Hinzufuegen_Neben_Ziel_Loeschen_Endet_Nie_Im_500` (404 statt
    201, 23 min Laufzeit unter Last). Allein ist die Klasse grün (11/11) → [B-1852](backlog/B-1852-schreibsperre-fenster-test-flackert-unter-last.md),
    nicht im Revier. Die Seed-Änderung läuft in der Suite nicht.
- **Mutanten** (Vitest, nach dem letzten Code-Edit; danach kamen nur Kommentare aus dem Review dazu):

Gemessen an `4304ab06 + Arbeitsbaum geändert`, 2026-12-13 14:28.

| Mutante | Stelle | erwartet | gemessen | Anmerkung |
| --- | --- | --- | --- | --- |
| F1 nichts droht -> keine Zeile | frontend/src/vater/blick.ts:140 | red | red | – |
| F2 nur Vortag heisst Gestern | frontend/src/vater/blick.ts:101 | red | red | – |
| F3 Pause neutral | frontend/src/vater/blick.ts:90 | red | red | – |
| F4 ohne Schaetzung benannt | frontend/src/vater/blick.ts:131 | red | red | – |
| F10 B-1851 nur bei fremder Stufe | frontend/src/vater/blick.ts:131 | red | red | – |
| F11 B-1851 Stufe an die Arbeit gereicht | frontend/src/vater/VaterDashboard.tsx:201 | red | red | – |
| F5 Ton der Tageszeile | frontend/src/vater/VaterDashboard.tsx:205 | red | red | – |
| F6 Drohzeile gezeigt | frontend/src/vater/VaterDashboard.tsx:221 | red | red | – |
| F8 Chance auf der Notenstufe | frontend/src/vater/blick.ts:114 | red | red | – |
| F9 Ton der Notenstufe | frontend/src/vater/VaterDashboard.tsx:209 | red | red | – |
| F7 Wort der Ampel | frontend/src/vater/blick.ts:120 | red | red | – |

Grundlinie nach dem Zurückspielen: green.

- **Review:** `frontend-reviewer` kein 🔴/🟡, vier 🟢 (Herkunft der Arbeit im Kommentar falsch als WebUntis benannt, dreimal
  veraltetes „zwei Kinder“, die Story-Formulierung „ganz streichen“), alle nachgezogen. Zähler Sprint 271: 0.

### Abnahme

- **Vater (Rollengang an der Kopie, :5207, 375 px):** „Bei Friedrich steht jetzt nur einmal ‚noch keine Einschätzung‘, auf der
  Notenstufe. Die Mathe-Arbeit steht darunter mit Datum, und die Karte ist kürzer.“ 283 px statt 303 px. **Abgenommen.**
- **Sohn und Creator (Regressionszeugen):** kein Pfad von ihnen im Diff; die Suite ist grün bis auf B-1852 (allein grün).

### Retrospektive Sprint 271

Der Mechanismus aus der Retro von Sprint 270 ist gelandet: das Seed-Kind mit einer Arbeit ohne Stufe macht die Import-Form zu einem
E2E-Fall. Neu durchgelassen hat nichts. Ungedeckt bleibt der Fall „Arbeit ohne Fach neben fremder Stufe“, den nur Vitest trägt. Der
Seed kann ihn nicht ohne Weiteres bauen, weil die Stufe aus der Pflicht entsteht.

### Nachtrag zum Abschlussbericht

- **Zusätzlich abgenommen:** B-1851 (Sprint 271). Die drei Vater-Fragen sind im Auftrag des Nutzers entschieden (Runde 2), offen
  ist keine mehr.
- **Neue Story:** B-1852 (Schreibsperre-Fenster-Test flackert unter Last).
