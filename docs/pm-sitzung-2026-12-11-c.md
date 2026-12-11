# PM-Sitzung: Nachtlauf c – was Vater und Sohn angezeigt bekommen, stimmt

**Datum:** 2026-12-11  ·  **Moderation:** PM (autonomer Backlog-Lauf, Spur c von vier parallelen Spuren)
**Teilnehmer:** Creator · Vater (Supervisor) · Sohn (~11, Student) · Entwickler
**Ziel:** Drei Anzeige-Funde (B-1693, B-1673, B-1672) am Code prüfen, schneiden und bauen – Zählungen, Formeln, Truhe.

Branch `claude/nachtlauf-2026-12-11-c-640c2f`, Basis `main` `1c6f01fe` (Worktree stand beim Start dort, sauber). Auftrag:
`docs/nachtlauf.md` → „Der Auftragstext“, Freigaben 1–13. Neue Story-Ids dieser Spur: B-1720 bis B-1729. Server auf Port
5203, Vite/E2E auf eigenen Ports. Der Notizordner der Lauf-Familie war beim Start leer.

## Runde 1 — Prüfung am Code

Kein Rollengang vorab: der Auftrag nennt die Arbeit, alle drei sind Review-Funde mit Fundstelle. Geprüft am Stand `1c6f01fe`.

- **B-1693** trifft zu: `VaterDashboard.tsx:156-159` wählt die Pille aus `c.goalsTotal`/`c.dutyDone`/`c.practiced`; `dutyDone`
  ist „jedes Ziel aller Pläne erfüllt“ (`PositionProgressService.cs:686`, `goalsTotal > 0 && goalsMet == goalsTotal`), also
  samt Wochenzielen. Drei Tagesziele erfüllt, ein Wochenziel offen → Zeile „Ziele heute 3/3 · Woche 0/1“, Pille „dran“.
  Der zweite Spiegelstrich der Story („nur Wochenziele: die Pille sagt nie ‚kein Tagesziel‘“) ist **kein Defekt**: genau das
  hat der Vater in B-1636 Entscheidung 1 so gewollt („ein Kind nur mit Wochenzielen zeigt seine Woche statt der Pille ‚kein
  Tagesziel‘ … Die Pille ‚✓ Tagesziel geschafft‘ behält ihren Namen“), gehalten von `VaterDashboard.test.tsx:76`.
  Weitere Leser derselben Zahl unter anderem Namen (Brief-Regel B-1640/B-1693): `erfolg` (`:150`, Hervorhebung, B-377
  Entscheidung 8), `ChildrenTimeline.tsx:39` („Pflicht geschafft“ – heißt Pflicht, nicht Tagesziel, stimmt),
  `VaterPlanDetail.tsx:113` („komplett“, stimmt), `SohnHome.tsx:137` („Heute geschafft“ beim Sohn, eigene Fläche – siehe
  Entscheidung 3 in der Story).
- **B-1673** trifft zu: `VaterAuswertung.tsx:444-445` (`w.front`/`w.back`) und dazu `:448` – die letzte falsche Antwort des
  Kindes, dieselbe Satzart wie B-1603. Grep nach `{x.front}`/`{x.back}`/`{x.word}`/`…Answer}` im Vater-Web: übrig sind nur
  Editoren und der Vokabel-Store (Quelltext, der bearbeitet wird – dort gehört er roh hin).
- **B-1672** trifft zu: `NochEinmal.tsx:25-28` (`zaehltZurSperre`) bildet `RewardObligations` (`PositionProgressService.cs:513`)
  nach. Der Server hält die Regel schon an einer Stelle: `ExtraTrainingService.GateOf` (`:295`) sammelt die Übungen der offenen
  Belohnungsziele (`OpenGoalExercises`) über den **ganzen Tag des Kindes** (B-611), und `PoolAsync` (`:386`) hält sie bei
  offener Sperre aus dem Pool. Ein Flag in `PositionStatus` der Plan-Übersicht (Vorschlag der Story) läse dagegen nur den
  einen Plan – zwei Pläne, einer nur mit Wochenzielen, gäben eine andere Antwort als die Sperre.

## PM-Synthese & Priorisierung

| Sprint | Stories | Rolle | wo |
| --- | --- | --- | --- |
| 1 | B-1693, B-1673, B-1672 | Vater, Sohn | frontend, beides |

Roter Faden: was eine Rolle angezeigt bekommt, sagt dasselbe wie die Regel dahinter – „Tagesziel geschafft“ heißt die
Tagesziele, eine Formel steht als Formel, und den Satz „erst dein eigenes Ziel“ sagt nur, wer die Übung wirklich zurückhält.

## Refinement Sprint 1

Alle drei allein gegrillt (B-1693/B-1673 `Defekt`, B-1672 `Aufräumen`, Freigabe 1) und geschätzt; Entscheidungen in den
Story-Dateien. B-1693 ist an B-1636 Entscheidung 1 gebunden (Pille behält Namen, Wochen-Kind nie „kein Tagesziel“).

## Sprint 1 — Ziel & Umfang

**Sprint-Ziel:** Der Vater sieht auf seiner Startseite „✓ Tagesziel geschafft“ genau dann, wenn die Tagesziele geschafft
sind (auch bei offenem Wochenziel), und in den Problemwörtern jede Formel gesetzt; der Sohn hört „erst dein eigenes Ziel“
genau dann, wenn der Server die Übung deswegen zurückhält.
**Umfang:** B-1693, B-1673, B-1672.
**Entwickler-Brief:**

- *Quelle der Wahrheit:* B-1693 – die Tages-/Wochen-Aufteilung von `ChildDayRollup` (B-1636), schon im Vertrag
  (`dailyGoalsTotal`/`dailyGoalsMet`); keine Vertragsänderung. B-1673 – keine (Darstellung über `MathText`). B-1672 –
  `ExtraTrainingService.GateOf` → `OpenGoalExercises`; neues additives Feld `ExtraExercise.OwnGoalOpen` (letzter
  Positionsparameter; gebaut ohne Vorgabewert, damit jeder künftige Aufrufer entscheidet – Review-🟢), keine neue Route, kein Fehlercode, keine Migration.
- *Senke:* B-1693 eine Funktion `tageszielStand(c)` in `VaterDashboard.tsx`, aus der Pille **und** `erfolg` lesen. B-1673 die
  drei Zellen `:444/:445/:448`. B-1672 der Konstruktor in `PoolAsync` (`ExtraTrainingService.cs:400`); Frontend
  `NochEinmal.tsx` liest `e.ownGoalOpen`, `zaehltZurSperre` entfällt.
- *Nachbarn:* B-1693 – Schreiber von `dailyGoals*`: nur `ComputeChildDayAsync` (`:681`); Leser derselben Zahl unter anderem
  Namen siehe Runde 1. B-1672 – weiterer Leser von `OpenGoalExercises`: `SubmitAsync` (`:184`, Lauf auf offene Pflicht) –
  bleibt unverändert; was an derselben Ausgabe schon zurückhält: der Pool-Filter `:386` (bei offener Sperre fällt die Übung
  ganz heraus, das Flag ist dann nie sichtbar – gewollt).
- *Reihenfolge:* B-1672 Backend → `docs/openapi/v1.json` (Testlauf) → `gen:contract` → Frontend; dann B-1693, B-1673.
- *Guard-Checkliste:* neuer Fehlercode – keiner; neue Route – keine (keine Ratsche); neuer Routenparameter – keiner;
  Datum in Meldung – keines. `DocsCaptureTests` schreibt `docs/api-examples` neu, falls ein Beispiel `extra-training` zeigt.
- *Vorhergesagte Bestandstests* (Freigabe 13, gewollte Verhaltensänderung):
  `NochEinmal.test.tsx:178-195` (das `it.each` über Takt/Sperre/erfüllt – die Regel wandert in den Server, die Fälle lesen
  danach `ownGoalOpen`); `VaterDashboard.test.tsx` – keine Zeile vorhergesagt (bestehende Fälle setzen `dutyDone` und
  `dailyGoals*` stimmig).
- *Testweg:* Integrationstest `EigenesZielOffenTests.cs` (vier Fälle: Tagesziel offen/erfüllt, Wochenziel neben
  Tageszielen, nur Wochenziele); Vitest `VaterDashboard.test.tsx` (neuer Fall), `NochEinmal.test.tsx`,
  `VaterAuswertung.problemwoerter.test.tsx`; Mutanten je AK; E2E als Rollengang: neue Spec
  `vater-tagesziel-woche.spec.ts`, dazu `belohnung-trotz-wochenziel`, `lob`, `heute-dran-nach-antworten`,
  `auswertung-verlauf` als Regressionszeugen.

**Fund-Zähler Sprint 1:** 0 (Stand beim Brief; Endstand unten)

## Iteration Sprint 1 — umgesetzt

- **B-1672 Backend:** `ExtraExercise.OwnGoalOpen` (Vertrag, Pflichtfeld, `docs/openapi/v1.json` vom Testlauf), gesetzt in
  `PoolAsync` aus `gate.OpenGoalExercises`. **Frontend:** `NochEinmal.tsx` liest `e.ownGoalOpen`, `zaehltZurSperre` entfällt.
- **B-1693:** `tageszielGeschafft(c)` in `VaterDashboard.tsx`; Pille und `erfolg` lesen sie.
- **B-1673:** `MathText` an Wort, Übersetzung und letzter falscher Antwort der Problemwörter; `Problemwoerter` exportiert.
- **Rote Proben** (vor dem Fix): `EigenesZielOffenTests` erwartet 3 rot, gemessen 3 rot (`KeyNotFoundException` auf
  `ownGoalOpen`); `NochEinmal.test.tsx` erwartet 2 rot (Fall 1 Wochenziel neben Tageszielen, Fall 2 offenes Tagesziel ohne
  Flag) und 2 grün, gemessen 2 rot / 19 grün im Datei-Lauf; `VaterDashboard.test.tsx` erwartet 1 rot (AK 1) und 2 grün
  (Gegenfälle AK 2/3), gemessen 1 rot / 20 grün; `VaterAuswertung.problemwoerter.test.tsx` erwartet 3 gesetzte Formeln,
  gemessen 0 (rot; ein erster Lauf fiel am fehlenden Export bzw. `AuthProvider` – falscher Ort, nicht als Probe gewertet).
- **Vorhergesagte Bestandstests** (Freigabe 13, ohne Zählung): `NochEinmal.test.tsx:178-195` umgeschrieben – nichts darüber
  hinaus in den vorhergesagten Dateien.
- **Fund 1 (eigener Fund, Freigabe 11, zählt):** `tsc -b` rot an `SohnBonus.test.tsx:37` – die Fixture `uebung` kannte das
  neue Pflichtfeld nicht (der Brief hatte die Datei nicht vorhergesagt). Behoben: `ownGoalOpen: false` in der Fixture.
- **Review `pugling-reviewer`** (B-1672): 🟡 „der Zwei-Pläne-Fall, auf dem Entscheidung 1 beruht, hat keinen Test – eine je
  Plan gerechnete Flagge bliebe grün“ → **Fund 2 (zählt)**, behoben mit `Wochenplan_Neben_Tagesplan_Haelt_Nicht` (Mutante B5).
  🟢 Brief versprach eine Vorgabe `false` → Brief korrigiert (ohne Zählung); 🟢 Mutanten-Kürzel „(A)/(B)“ im Test-Doc
  ausgeschrieben (ohne Zählung).
- **Review `frontend-reviewer`** (+ `web-design-guidelines`-Blick, Freigabe 7): keine 🔴/🟡. 🟢 verwaiste JSDoc über
  `tageszielGeschafft` → verschoben (ohne Zählung); 🟢 `as ProblemWord` → `satisfies` (ohne Zählung); 🟢 Satz von B-1672 nur
  per API-Probe in der E2E, nicht in der Oberfläche → nicht verfolgt (Vitest deckt ihn); 🟢 lange Formeln könnten die
  Tabelle am Handy verbreitern → nicht verfolgt, ungemessen, wie die übrigen Tabellen der Seite.

**Fund-Zähler Sprint 1:** 2

## Iteration Sprint 1 — Abschluss

- **Mutanten-Probe** (`.claude/scripts/mutant-probe.py`, nach dem letzten Code-Edit, Backend in Debug): Frontend F1–F8 8/8 rot,
  Backend B1–B5 5/5 rot, Grundlinie nach dem Zurückspielen je grün. Ein erster Backend-Lauf meldete B1 „unklar“ (kein
  Testergebnis gelesen, parallel liefen zwei Reviewer) – nicht gewertet, im zweiten Lauf rot. Tabellen je Story im Verlauf.
- **Vitest** voll: zuletzt 2017/2018 – der eine rote Fall wechselt zwischen den Läufen (`Wissensgrad.test.tsx` „setzt die
  Formel der Vorgabe und der Lösung“, dann `Formeln.test.tsx` „setzt die Formel im Aufgabentext“), beide außerhalb des Diffs,
  einzeln und zu viert 26/26 grün; ein voller Lauf vor der Last derselben Stunde 2018/2018. → **B-1721** (`idee`, ohne Zählung:
  außerhalb des Diffs). `tsc -b` sauber, `dotnet format Pugling.sln --verify-no-changes` sauber, `dotnet build Pugling.sln` sauber.
- **Backend-Suite** voll (`dotnet test Pugling.sln -c Release`, 16 min unter Last der Nachbarspuren): **3513/3513 bestanden**,
  aber `exit=1` – `Test Assembly Cleanup Failure`: `EndpointCoverageGuard` misst 364 berührte Actions, die Ratsche steht auf 362
  (`TestResults/endpoint-coverage.txt`: „364/364 … 0 offen“). Der Diff bringt keine Route; die neuen Tests rufen nur schon
  abgedeckte Endpunkte. Die Basis `1c6f01fe` allein ist **nicht gemessen**. Ratsche bewusst nicht nachgezogen: vier Spuren
  an derselben Zeile kollidieren – die Merge-Sitzung setzt den Wert nach dem Gesamtlauf. Ohne Zählung (außerhalb des Diffs).
- **Integrationstests** gezielt (Debug): `EigenesZielOffenTests` 4/4, mit `TagesboxSchwelleTests` und `ExtraTraining*` 50/50,
  `ContractDocumentTests`/`DocsCaptureTests` 4/4 (schreibt `docs/openapi/v1.json`; `docs/api-examples` ohne Inhaltsänderung).

## Runde 2 — Re-Review / Abnahme (Rollengang maschinell)

Server von Playwright nach der letzten Code-Änderung gestartet, Ports **5203/5193**. Gelaufen und gezählt: **10 passed** (10 Tests).

- **Vater** (B-1693, B-1673) — *abgenommen.* Neue Spec `vater-tagesziel-woche` (echtes Kind, Tagesziel per Test erfüllt,
  Wochenziel offen): Zeile „Ziele heute 1/1 · Woche 0/1“, Pille „✓ Tagesziel geschafft“, `data-erfolg="true"`, „Loben“ lime.
  `heute-dran-nach-antworten` („dran“ bei Antworten ohne Ziel), `lob` (Hervorhebung + Loben), `muenzen-heute` grün;
  `auswertung-verlauf` liest die Tabelle „Problemwörter“ mit getippter Antwort (B-1673-Zeuge; eine Formel-Karte fährt keine
  E2E – Beleg dafür ist der Vitest mit drei Mutanten).
- **Sohn** (B-1672) — *abgenommen.* Live-Probe in derselben Spec gegen die laufende API: Sperre zu, `ownGoalOpen` true für die
  Übung des offenen Tagesziels, false für die des Wochenziels. Der Satz unter „Noch einmal“ ist per Vitest belegt (F1), nicht
  per Klick – argumentierte Lücke. Zeugen `bonus`, `truhe`, `belohnung-trotz-wochenziel`, `belohnung-ueber-faecher` grün.
- **Creator** — Regressionszeuge: kein Pfad des Creators im Diff; Suite siehe oben.

## Retrospektive

**Nachschau:** die sieben am 2026-12-10 in Spur c abgenommenen Stories (B-1670, B-1603, B-1480, B-1611, B-1600, B-1570,
B-1420), lesend gegen den heutigen Code mit benanntem Prüfpunkt je Story (Zeile im Verlauf der Story). Sechs ohne Befund;
**B-1600**: „Mach's mir leichter“/„Nächster Schritt“ (`SohnPractice.tsx:729-736`) verlieren nach einem Fehlschlag denselben
Fokus, den B-1600 nur am Tipp-Knopf zurückholt → **B-1720** (`Defekt`, `entgangen_bei: [B-1600]`, `idee`). `nachgeschaut:
2026-12-11` an allen sieben. Index: **Nachgeschaut 665 von 771**.

**Was die eigenen Tore durchgelassen haben:**

1. *Fund 1:* der Brief sagte die Bestandstests der **Verhaltensänderung** voraus, nicht die **Typ-Fixtures** des geänderten
   DTO – `SohnBonus.test.tsx:37` baut ein vollständiges `ExtraExercise` und fiel am neuen Pflichtfeld (`tsc -b`, nicht Vitest).
2. *Fund 2:* die AKs von B-1672 deckten Takt × erfüllt, aber nicht den Fall, mit dem Entscheidung 1 **begründet** war (zwei
   Pläne). Erst der Reviewer fragte nach dem Beispiel der Story.

**Vorschläge (Freigabe 3: nur vorgeschlagen, nicht gelandet; Kürzel vergibt die Merge-Sitzung):**

- **(c-5)** Brief-Checkliste: „neues Pflichtfeld in einem Response-DTO → `grep -rn ': <Typ> =\|Partial<<Typ>>' frontend/src`
  und jede Fixture als vorhergesagte Zeile nennen“. Prämisse geprüft: weder `pm-loop` Step 4 noch die Guard-Checkliste nennen
  Fixtures (`grep -i fixture` in `SKILL.md`, `README.md`, `nachtlauf.md`: kein Treffer).
- **(c-6)** Grill-Regel: „nennt die Begründung einer Entscheidung einen Fall (‚zwei Pläne‘), ist er ein eigenes AK“. Prämisse
  geprüft: `README.md:29` verlangt für `gegrillt` Begründung und Kosten, aber keinen Bezug zwischen Begründung und AK.

**Bewusst ungedeckt:** das Wackeln der Formel-Tests unter fremder Last (B-1721) – kein Tor dieses Laufs hätte es verhindert,
es entsteht außerhalb des Diffs.

## Offene Roadmap · Änderungsstand

Offen aus dieser Spur: B-1720, B-1721 (beide `idee`). Änderungsstand siehe Commits auf dem Branch; keine Migration; ein
additives Vertragsfeld (`ExtraExercise.ownGoalOpen`, Pflicht) → nach dem Merge `npm run gen:contract`.
