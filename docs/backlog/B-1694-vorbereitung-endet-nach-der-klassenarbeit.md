---
tags: [typ/story, status/abgenommen, bereich/supervisor, rolle/supervisor, rolle/student]
aliases: [Vorbereitungs-Pflicht endet mit der Arbeit]
status: abgenommen
prio: P1
art: Wunsch
groesse: M
wo: beides
migration: nein
vertragsbruch: nein
quelle: docs/pm-sitzung-2026-12-11.md
grund: ""
ersetzt_durch: []
entgangen_bei: []
wartet_auf: ""
---

# B-1694 · Eine Vorbereitungs-Pflicht endet mit ihrer Klassenarbeit

**Vater-Entscheidung vom 2026-12-11** („Tageslast kleiner machen“, Empfehlung „Altlasten beenden + Regel“): Die
Vorbereitungen auf eine Klassenarbeit sollen nach der Arbeit von selbst enden, statt als Pflicht weiterzulaufen.

**Beobachtet** an der DB-Kopie vom 2026-12-11: Friedrichs sechs „Leicht“-Positionen für den Contrôle am 8.12. (Plan 15,
Pos. 264–269, Tagesziel) und Theodors zehn Englisch-Wochenziele für die Arbeit am 7.12. (Plan 13, Pos. 104–107,
256–261) liefen am 11.12. noch als Pflicht: bei Friedrich 6 von 11 Tageszielen, bei Theodor 10 von 11 Wochenzielen.
Angelegt haben sie die Skripte `scripts/friedrich-controle-leicht-2026-12-07.ps1` und
`scripts/theodor-englischarbeit-2026-12-06.ps1`, ohne Enddatum und ohne Bezug zur Klassenarbeit
(`PlanPosition.SourceKlassenarbeitId` ist bei allen leer). Beendet wurden sie am 2026-12-11 von Hand
(`scripts/tageslast-2026-12-11.ps1`).

Zu klären beim Ausformulieren: Gibt es schon einen Weg, auf dem eine Vorbereitung an ihre Arbeit gebunden ist
(`SourceKlassenarbeitId`, `ClassTestPrepService`), und endet die dort schon? Dann ist die Lücke, dass Skripte und
Hand-Anlage ihn nicht nehmen. Sonst eine Regel am Server: Eine Position mit Bezug zu einer Arbeit hat ab dem Tag nach
der Arbeit keine Pflicht mehr.

## User Story

Als *Vater* möchte ich, dass jede Vorbereitung auf eine Klassenarbeit nach der Arbeit von selbst aufhört, Pflicht zu sein – auch wenn
ich sie von Hand, per Skript oder über den KI-Creator angelegt habe –, damit die Tageslast meiner Kinder nicht mit jeder Arbeit wächst.

## Ist-Stand am Code

(Recherchiert am 2026-12-12, main `d9839bae`, Kernbelege nachgeprüft.)

- Die Regel existiert, aber nur für Positionen, die der Server selbst anlegt: `ClassTestPrepService.AddPositionsAsync` setzt
  `SourceKlassenarbeitId`, `Cadence = Daily` und `DutyUntil = ScheduledDate − 1` (`backend/Pugling.Api/Services/Shared/ClassTestPrepService.cs:414-430`,
  `:423`). Nach `DutyUntil` liefert `PositionProgressService.DutyCadenceOn` `None` (`Services/Shared/PositionProgressService.cs:108-111`),
  die Abrechnung überspringt solche Tage (`:1231`), der Tagesplaner liest dasselbe (`Services/Supervisor/DailyPlanner.cs:231-233`).
- Termin verschoben/abgesagt/gelöscht: `AlignSpansAsync` zieht das Ende nach oder schließt (`ClassTestPrepService.cs:444-489`),
  `HandOverAsync` übergibt an eine andere Arbeit (`:316-336`). Beide sehen nur `SourceKlassenarbeitId != null` **und** `Daily` (`:457`).
- Liegt die Übung schon im Plan, bekommt die vorhandene Position weder Bezug noch Ende (Test `VorbereitungsPflichtTests.cs:358-379`
  hält `DutyUntil == null` fest); der Kommentar `ClassTestPrepService.cs:289` behauptet das Gegenteil.
- Der Vertrag kennt weder `SourceKlassenarbeitId` noch `DutyUntil`: `CreatePositionDto` (`backend/Pugling.Contracts/Supervisor/StudyPlanDtos.cs:254-260`),
  `UpdatePositionDto`, `PositionResponse`. Wege ohne Bezug: `POST …/positions` (`Controllers/Supervisor/PlanPositionsController.cs:249-338`),
  `…/positions/from-words` (`:377`), KI-Creator `assign`/`plan` über `Pugling.Client/SupervisorApi.cs:214`, die Skripte vom 6./7.12.
- Eine Klassenarbeit mit `prepWindowDays = 0` (Theodors Fall) bekommt nie Positionen und bindet nichts.
- Tests: `VorbereitungsPflichtTests`, `VorbereitungsPflichtFolgtTests`, `VorbereitungsRaenderTests`.

## Die echte Lücke

„Endet mit der Arbeit“ gilt nur für täglich, vom Server angelegte Vorbereitung. Von Hand, per Skript oder KI-Creator angelegte und
wöchentliche Positionen können keinen Bezug tragen, also kein Ende bekommen – genau die Fälle vom 11.12.

## Entscheidungen (im Auftrag des Nutzers, 2026-12-12)

Delegation des Nutzers im Dialog am 2026-12-12 (wörtlich in [B-1564](B-1564-luecketext-gesamttext-nur-einmal.md) und im Protokoll
`docs/pm-sitzung-2026-12-12-grillen.md`): Entscheidungen nach der vorgelegten Empfehlung, zur Nachprüfung durch den Vater gesammelt.

1. **Der Bezug kommt in den Vertrag:** `sourceKlassenarbeitId` optional in `CreatePositionDto` und `UpdatePositionDto` (mit Schalter
   `clearSourceKlassenarbeit`, PATCH-Semantik), gelesen in `PositionResponse` samt `dutyUntil`. Prüfung: Arbeit gehört demselben Kind
   wie der Plan, bei gesetztem Fach beider dasselbe Fach – sonst `validation_error`. Begründung: der eine Hebel, über den Hand, Skript
   und KI-Creator die vorhandene Regel nutzen. Kosten: ein Fall in `PatchSemanticsTests`, Client-Parameter, Prüfungen.
2. **Auch wöchentliche Positionen enden mit der Arbeit.** `AlignSpansAsync`/`HandOverAsync` decken jede Taktung ab; die angebrochene
   letzte Woche kostet keinen Malus (wie beim Zurückschalten, B-1039 E2). Begründung: Theodors zehn Wochenziele waren der größere Teil
   der Last. Kosten: Abrechnungs-Tests für die angebrochene Woche.
3. **Keine stille Bindung vorhandener Positionen.** Eine Position, deren Übung im Bündel der Arbeit liegt, wird nur gebunden, wenn der
   Vater es ausdrücklich setzt; der irreführende Kommentar `ClassTestPrepService.cs:289` wird korrigiert. Begründung: eine Daueraufgabe
   des Vaters darf nicht überraschend befristet werden. Kosten: die Lücke bleibt für Altbestand, bis jemand bindet.
4. **Bezug auch bei Fenster 0.** Eine Arbeit mit `prepWindowDays = 0` legt weiter nichts an, beendet aber gebundene Positionen.
   Begründung: Theodors Fall. Kosten: der Abgleich darf nicht nur Arbeiten mit Fenster betrachten.
5. **Vater-Web in derselben Story:** im Positionsformular eine Auswahl „Vorbereitung auf …“ (künftige Arbeiten des Kindes, passend zum
   Fach des Plans) und an der Position „Pflicht bis …“. Begründung: jeder Endpunkt braucht ein UI (Frontend-Norm); ohne Auswahl bliebe
   der Bezug Skript-Wissen. Kosten: ein Formularfeld, eine Anzeige. Das Formular `PlanPositions.tsx` lag am 2026-12-12 im Revier von
   Nachtlauf c – erst nach dessen Merge bauen.
6. **Keine Datenkorrektur nötig:** die Fälle vom 11.12. sind von Hand beendet (`scripts/tageslast-2026-12-11.ps1`). Die Skripte
   `friedrich-controle-…`/`theodor-englischarbeit-…` und `assign --class-test` setzen künftig das Feld (Folgearbeit an Skripten, kein AK).

### Nachentscheidungen nach Sprint 280 (im Auftrag des Nutzers, 2026-12-13)

Der Nutzer im Dialog am 2026-12-13: „Beantworte die Fragen an den Vater selber nach deinen eigenen Empfehlungen.“

7. **Erst B-1860, dann Abnahme.** B-1860 wird als Nächstes gebaut (klein, nur Frontend). Danach laufen Rollengang und E2E, und
   B-1694 wird abgenommen. Begründung: Die Auswahl zeigt sonst bei jeder benoteten Arbeit „keine“. Das ist genau die Lüge, die
   das Formular vermeiden soll.
8. **Lösen entfernt nur ein laufendes Ende.** `clearSourceKlassenarbeit` streicht ein Ende ab heute. Ein vergangenes Ende und
   eine freigegebene Spanne bleiben stehen. Begründung: AK 1 („beendet nichts rückwirkend“) gilt in beide Richtungen. Abgerechnete
   Tage werden weder neu belastet noch nachträglich erlassen. Bestätigt wird damit der gebaute Stand.
9. **Die Auswahl bleibt bei künftigen Arbeiten** (Entscheidung 5 gilt weiter). Den Fall „Arbeit von gestern“ aus AK 6 erledigen
   Skript und API, wie es die Altlasten vom 11.12. schon getan haben (Entscheidung 6). Wer im Web eine Pflicht beenden will, stellt
   die Taktung auf „keine“. Begründung: Eine Bindung an Vergangenes ist eine Aufräum-Handlung, keine Vorbereitung. Die Liste
   bliebe außerdem schlanker, und die gebundene Arbeit wird ohnehin weiter angezeigt (B-1860). **AK 6 präzisiert:** Im
   Rollengang bindet der Vater im Web eine künftige Arbeit, an die Arbeit von gestern bindet er über die API. Genau so ist es
   gebaut und in der E2E-Spec beschrieben.
10. **Eine von Hand gebundene Position endet mit dem Tag ihrer Arbeit, nicht mit einer Fensteränderung.** Wird das Fenster einer
    schon gestarteten Arbeit später auf 0 gesetzt, soll eine ausdrücklich gebundene Position trotzdem bis zum Vortag der Arbeit
    laufen, so wie es Entscheidung 4 für Fenster 0 festlegt. Die Positionen, die der Start selbst angelegt hat, schließen weiter
    nach B-758. Begründung: Das Fenster steuert, was die App anlegt. Was der Vater gebunden hat, folgt dem Termin. Da diese
    Folgerung nur am Code gelesen und nicht nachgestellt ist, kommt sie als eigene Story
    [B-1861](B-1861-gebundene-position-ueberlebt-fenster-null.md) (`unverifiziert`), nicht als Nacharbeit dieser Story.

## Akzeptanzkriterien

1. `POST`/`PATCH …/positions` nehmen `sourceKlassenarbeitId`; `PositionResponse` zeigt Bezug und `dutyUntil`. Fremdes Kind oder fremdes
   Fach → `validation_error`; `clearSourceKlassenarbeit` leert und beendet nichts rückwirkend.
2. Eine gebundene tägliche **und** eine gebundene wöchentliche Position schulden ab dem Tag der Arbeit nichts; die angebrochene letzte
   Woche kostet keinen Malus. Termin verschieben, absagen, löschen wirkt auf beide wie heute auf tägliche (bestehende Tests grün,
   neue für wöchentlich).
3. Arbeit mit `prepWindowDays = 0` beendet gebundene Positionen.
4. Eine Position mit Bündel-Übung ohne ausdrücklichen Bezug bleibt unbefristet (Bestandstest bleibt, Kommentar korrigiert).
5. `Pugling.Client`: `AddPositionAsync`/`UpdatePositionAsync` mit optionalem Bezug.
6. Vater-Web: Auswahl „Vorbereitung auf …“ im Positionsformular, „Pflicht bis …“ an der Position; Rollengang: Vater bindet eine
   wöchentliche Position an eine Arbeit von gestern → Sohn sieht sie nicht mehr als Pflicht.

## Schätzung

- **Größe M** (Anker B-03); **wo** `beides`, Backend zuerst; **migration** nein (Spalten `SourceKlassenarbeitId`/`DutyUntil` gibt es);
  **vertragsbruch** nein (additive Felder).
- **Risiken:** die Abrechnung wöchentlicher Perioden mit taggenauem Ende (Perioden-Anfang vs. `DutyUntil`); `HandOverAsync` bei
  gemischten Taktungen; Revier-Überschneidung mit Nachtlauf c (`PlanPositions.tsx`) – Frontend erst nach dem Merge.
- **Angriffsplan:** Vertrag + Prüfungen → `AlignSpansAsync`/`HandOverAsync` für jede Taktung + Fenster 0 → Abrechnung der angebrochenen
  Woche → Client → Vater-Web → Rollengang.
- **Testweg:** `VorbereitungsPflichtTests`/`VorbereitungsPflichtFolgtTests` um wöchentliche und Hand-gebundene Fälle; `PatchSemanticsTests`
  für den Schalter; Vitest fürs Formular; E2E Vater bindet → Sohn ohne Pflicht. Reviewer `pugling-reviewer`, `frontend-reviewer`.

## Verlauf

- **2026-12-11** — angelegt (PM-Sitzung 2026-12-11) aus der Vater-Entscheidung zu B-1638.
- **2026-12-12** — ausformuliert gegen den Code (Recherche-Agent, Kernbelege `ClassTestPrepService.cs:423`, `:457`, Vertrag nachgeprüft).
- **2026-12-12** — gegrillt **im Auftrag des Nutzers** (Delegation vom 2026-12-12): Entscheidungen 1–6 nach Empfehlung, AK final.
- **2026-12-12** — geschätzt: M, beides, keine Migration, kein Vertragsbruch; Frontend erst nach dem Merge von Nachtlauf c.
- **2026-12-13** — `in-arbeit`, Sprint 280 (Nachtlauf h, [Protokoll](../pm-sitzung-2026-12-13-h.md)). Backend, Client und
  Frontend sind gebaut. **Angehalten, nicht abgenommen:** Die beiden 🟡 aus dem `frontend-reviewer` hätten den Fünfer-Zähler
  von 5 auf 7 gebracht, und damit endet der ganze Lauf. Sie stehen ungebaut in
  [B-1860](B-1860-vorbereitungsauswahl-zeigt-gebundene-arbeit.md). Ein Rollengang auf dem Kopie-Server und die E2E-Spec
  `vorbereitung-endet-mit-der-arbeit.spec.ts` sind **nicht gelaufen**.
  Belege je Fall, Tests in `VorbereitungEndetMitDerArbeitTests.cs`, Mutanten aus der Probe unten:
  - AK 1, POST bindet und zeigt Bezug und Ende → `:148`, M14/M15/M16 rot.
  - AK 1, PATCH bindet nach dem Login → `:165`, M17 rot.
  - AK 1, fremdes Kind → `:182`, M12 rot.
  - AK 1, fremdes Fach, ohne Fach erlaubt → `:204`, M5/M13 rot.
  - AK 1, Schalter leert und beendet nichts → `:224`, M18/M21 rot.
  - AK 1, Schalter nach der Arbeit → `:245`, M19 rot.
  - AK 1, Schalter an freigegebener Position → `:438`, M20 rot.
  - AK 1, PATCH-Tor → `PatchSemanticsTests.Jeder_ClearSchalter_Ist_Belegt`, vorhergesagt.
  - AK 2, täglich ab dem Termintag → `:264`.
  - AK 2, wöchentlich, angebrochene letzte Woche (−4 statt −8/−12) → `:283`, M1 rot.
  - AK 2, Spiegel `owesDuty` → `:374`, M2 rot.
  - AK 2, verschieben → `:302`.
  - AK 2, absagen → `:319`.
  - AK 2, löschen ungestartet → `:339`, M23 rot.
  - AK 2, Löschen übergibt wöchentlich → `:416`, M4 rot.
  - AK 2, wieder geplant → `:394`, M6 rot.
  - AK 2, Taktungswechsel → `:357`, M22 rot.
  - AK 2, Wöchentliche im Abgleich → M3/M10 rot.
  - AK 3, Fenster 0 → `:148`, M7 rot.
  - AK 4, Bündel-Übung ohne Bezug bleibt unbefristet → `:463`, M11 rot.
  - AK 5, Client → `:567`.
  - AK 6, Bindung an die Arbeit von gestern → `:593`, M8/M9 rot.
  - AK 6, Vater-Web → `PlanPositionsVorbereitung.test.tsx`; Frontend-Mutanten F1–F10 alle rot (13:07).
  - Review-Fund 1 → `:491`, M24 rot.
  - Review-Fund 2 → `:516`, M25 rot.
  - Review-Fund 3 → `:537`, M26 rot.
  - Backend-Mutantenprobe (`mutant-probe.py`, Debug, nach der letzten Backend-Änderung), gemessen an
    `901b3c7a + Arbeitsbaum geändert`, 2026-12-13 13:41: **M1–M26 alle rot**, Grundlinie danach grün.
- **2026-12-13** — Fragen 1–4 an den Vater im Auftrag des Nutzers entschieden (Entscheidungen 7–10). Neu ist
  [B-1861](B-1861-gebundene-position-ueberlebt-fenster-null.md).
- **2026-12-13** — **abgenommen** nach B-1860. Rollengang nach B-1860 (2026-12-13):
  - E2E `vorbereitung-endet-mit-der-arbeit.spec.ts` auf 5312/5182 nach der letzten Frontend-Änderung: 1 bestanden
    (Zusammenfassung gelesen). Der Vater bindet im Web ein Wochenziel an eine künftige Arbeit und sieht „Pflicht bis …“. Die
    Arbeit von gestern wird nicht angeboten. Bindung an gestern per API → `dutyUntil` vorgestern. Der Sohn sieht „Woche 0/1“
    statt „0/2“.
  - Kopie der echten DB, Server :5208 nach der letzten Änderung gestartet. Keine echte Position ist bisher gebunden.
    Theodors Arbeit 7 (7.12., Fenster 0) steht noch auf „Planned“. Wochenposition 101 aus Plan 13 per API an Arbeit 7
    gebunden: `dutyUntil` 2026-12-06. Theodors `today` zeigt `weeklyGoalsTotal` 1 → 0 und `goalsTotal` 5 → 4. Die
    Bindung bucht keinen Malus, die Buchungen des Tages stammen alle aus der Tagesabrechnung beim Login.
  - Der Abruf ohne Statusfilter liefert auch Theodors benotete Arbeit 2. Neu wählbar bleibt in seinen Plänen nichts,
    weil keine künftige geplante Arbeit vorliegt.
  - Vater **abgenommen**: AK 1–6 belegt, Auswahl und Anzeige korrekt. Sohn **abgenommen**: der Tag zählt die gebundene
    Pflicht nach der Arbeit nicht mehr. Creator: Regressionszeuge, Suite grün, kein Creator-Pfad im Diff.
