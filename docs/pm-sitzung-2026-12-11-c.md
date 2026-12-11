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
  Positionsparameter, Vorgabe `false`), keine neue Route, kein Fehlercode, keine Migration.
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

**Fund-Zähler Sprint 1:** 0
