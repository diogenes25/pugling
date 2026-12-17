# PM-Sitzung: Nachtlauf h – Vorbereitung endet mit der Klassenarbeit (B-1694)

**Datum:** 2026-12-13  ·  **Moderation:** PM  ·  **Lauf:** Nachtlauf h (parallel zu g, i, j)
**Teilnehmer:** Creator · Vater (Supervisor) · Sohn (~11, Student) · Entwickler
**Ziel:** Eine Story, B-1694 (`geschaetzt`, M, `beides`, keine Migration), nach `pm-loop` und den Freigaben 1–13
aus `docs/nachtlauf.md`. Der Vater ist nicht am Platz; die Entscheidungen 1–6 der Story sind im Auftrag des
Nutzers getroffen (Protokoll `docs/pm-sitzung-2026-12-12-grillen.md`) und gelten nach Freigabe 8.

**Branch:** `claude/nachtlauf-2026-12-13-h-88cf99`. Der Worktree stand beim Start auf `1c6f01fe` und wurde per
`git merge --ff-only main` auf `901b3c7a` vorgespult, wie es der Hinweis von Spur c verlangt.

**Revier:** der Positions-Vertrag (nur `sourceKlassenarbeitId`, `clearSourceKlassenarbeit`, `dutyUntil`),
`ClassTestPrepService` und seine Nachbarn (Abrechnung in `PositionProgressService`, `KlassenarbeitenController.Delete`),
`PlanPositions.tsx` und die zugehörigen Tests. Nicht angefasst werden `ChildrenGlanceService` und die Glance-DTOs,
`VaterDashboard`/`HeuteKind` (Spur g), die Ledger-Referenz, `end`/Submit und die Rundenbildschirme des Sohns (Spur i),
die XP-Rechnung, die Kopfzeile von `SohnApp` und der Kind-Hub (Spur j) sowie `game/`.

## Sprint 280 — Ziel & Umfang

**Sprint-Ziel (Vater):** *„Ich binde im Vater-Web eine Position – auch eine wöchentliche – an eine Klassenarbeit. Ab dem
Tag der Arbeit ist sie für meinen Sohn keine Pflicht mehr, und die angebrochene letzte Woche kostet ihn nichts.“*
Aus Sicht des Sohns: *„Was für die Arbeit war, steht nach der Arbeit nicht mehr als Pflicht in meinem Tag.“*
Widerlegbar in Step 6: Der Vater bindet eine wöchentliche Position an eine Arbeit von gestern, und der Sohn sieht sie
trotzdem als Pflicht oder zahlt einen Malus.

**Umfang:** B-1694.

### Entwickler-Brief

**Quelle der Wahrheit:** `PlanPosition.SourceKlassenarbeitId` und `DutyUntil`/`CadenceUntil`. Die Spalten gibt es schon,
darum keine Migration. Das Ende rechnet nur `ClassTestPrepService.AlignSpansAsync`. Der Controller setzt kein eigenes
Ende, er ruft nach dem Binden den Abgleich (`ReconcileAsync`) auf. Damit gibt es eine Senke und keine zweite Regel.

**Reihenfolge:**

1. **Vertrag** (`Pugling.Contracts/Supervisor/StudyPlanDtos.cs`): `CreatePositionDto.SourceKlassenarbeitId`,
   `UpdatePositionDto.SourceKlassenarbeitId` + `ClearSourceKlassenarbeit`, `PositionResponse.SourceKlassenarbeitId` +
   `DutyUntil`. Alle Felder optional und am Ende der Liste, damit kein Aufrufer bricht (additiv, kein Vertragsbruch).
2. **Prüfung** im `PlanPositionsController` (POST und PATCH): Die Arbeit muss existieren und demselben Kind gehören wie
   der Plan, sonst `validation_error`. Haben Plan und Arbeit beide ein Fach, muss es dasselbe sein, sonst ebenfalls
   `validation_error`. Danach den Abgleich aufrufen. Beim PATCH gilt erst der Wert, dann der Schalter. Der Schalter leert
   den Bezug und beendet nichts: Ein laufendes Ende (`DutyUntil >= heute`) fällt weg, die Position ist wieder unbefristet.
   Ein schon vergangenes Ende bleibt stehen, rückwirkend ändert sich nichts.
3. **`AlignSpansAsync`/`HandOverAsync`** für `Daily` **und** `Weekly` (Entscheidung 2). `CadenceUntil` ist die Taktung
   der Position, nicht fest `Daily`. `UntilDone` bleibt draußen: Es kommt nur an Nacharbeit-Positionen vor und endet mit
   `CompletedOn`.
4. **Eigene Arbeit deckt** (Entscheidung 4): Eine gebundene Position läuft bis zum Tag vor ihrer eigenen Arbeit, wenn
   diese geplant ist, in der Zukunft liegt und **noch nicht gestartet** ist (`PrepStartedOn == null`). Das gilt bei
   Fenster 0, vor dem Fenster und bei einem leeren Bündel. Eine gestartete Arbeit folgt der Fenster-Regel von B-758
   unverändert (`Aus_Dem_Fenster_Geschoben…`, `Fenster_Null_Schliesst_Die_Pflicht` bleiben grün). Liegt die eigene
   Arbeit heute oder davor und ist nicht abgesagt, endet die Pflicht am Tag vor der Arbeit (`ScheduledDate − 1`) und nicht
   nach der Schließregel von heute. Das ist der Fall „Arbeit von gestern“ aus AK 6.
5. **Abrechnung der angebrochenen Woche** (`PositionProgressService.SettleClosedPeriodsAsync` und Spiegel `OwesDutyOn`):
   Eine Periode, deren Ende hinter `DutyUntil` liegt, schuldet nichts (`to > until` statt `from > until`). Für tägliche
   Perioden ist das gleichwertig (`from == to`). Bisher endete `DutyUntil` immer an einer Periodengrenze
   (`CloseDutyAsync`: `to` bzw. `from − 1`), darum ändert sich für Bestand nichts.
6. **Löschen** (`KlassenarbeitenController.Delete`): heute nur `Planned && PrepStartedOn != null`. Das wird erweitert um
   „eine Position ist an die Arbeit gebunden“, sonst bliebe einer von Hand gebundenen Position nach dem `SetNull` ein
   eingefrorenes Ende.
7. Den Kommentar `ClassTestPrepService.cs:289` korrigieren (Entscheidung 3).
8. **Client** (`Pugling.Client`): `AddPositionAsync`/`UpdatePositionAsync` nehmen das DTO, der Bezug ist damit schon
   optional. Ein Test belegt den Weg über den Client.
9. **Vater-Web** (`PlanPositions.tsx`): im Formular eine Auswahl „Vorbereitung auf …“ (künftige geplante Arbeiten des
   Kindes, passend zum Fach des Plans), an der Position die Anzeige „Pflicht bis …“.

**Drei Nachbarn je Senke bzw. neu gelesenem Feld:**

- *Andere Schreiber von `SourceKlassenarbeitId`/`DutyUntil`:* `AddPositionsAsync` (Start/Nachziehen), `HandOverAsync`,
  `AlignSpansAsync`, `CloseDutyAsync`, der Taktungswechsel im PATCH (leert die Spanne bei echtem Wechsel) und das
  `SetNull` beim Löschen. Der PATCH-Wechsel Daily→Weekly an einer gebundenen Position leert die Spanne; der Abgleich
  danach setzt sie neu. Dafür gibt es einen eigenen Fall.
- *Regeln, die am selben Ausgang schon etwas zurückhalten:* `DutyCadenceOn` (nach `DutyUntil` → `None`),
  `OwesDutyOn`, die Abrechnung und der Tagesplaner (`DailyPlanner.cs:244`). Alle lesen `DutyUntil`, keiner braucht eine
  eigene Änderung außer der Wochengrenze in Punkt 5.
- *Ereignis mit lazy gebauter Vorbedingung:* Der Abgleich läuft beim Login, beim Kauf und bei einer Änderung an der Arbeit.
  Das Binden ruft ihn jetzt selbst auf. Ein Test bindet vor dem Login und einer nach dem Login.

**Wächter-Checkliste, vorhergesagt (Freigaben 12/13):**

- `EndpointCoverageGuard.FullRunTouchedActions` (`EndpointCoverageGuard.cs:30`, 371): **keine neue Route**, die Ratsche
  bleibt bei 371.
- Kein neuer Fehlercode (`validation_error` gibt es), also kein Eintrag in `GERMAN_PROBLEM_TEXT`/`ProblemTextGuardTests`.
  Kein neuer Routenparameter-Typ, keine `OwnershipMatrixTests`-Zeile. Datum in Meldungen als `{x:O}`.
- `unknown_field`: Die neuen Felder sind echte DTO-Felder. Payloads in Tests und Frontend schreiben sie genau als
  `sourceKlassenarbeitId`/`clearSourceKlassenarbeit`. Kein bestehender `unknown_field`-Test sendet sie, also kippt keiner.
- `PatchSemanticsTests.Jeder_ClearSchalter_Ist_Belegt` (`PatchSemanticsTests.cs:456`) wird rot durch den neuen Schalter.
  Die Pflichtzeile ist der Fall `clearSourceKlassenarbeit → sourceKlassenarbeitId` in der `UpdatePositionDto`-Zeile
  (`PatchSemanticsTests.cs:300-314`); die Position wird dort mit Bezug angelegt.
- `ContractDocumentTests` schreibt `docs/openapi/v1.json` neu, und `DocsCaptureTests` schreibt
  `docs/api-examples/study-plans.md` und `feedback.md` neu (zwei neue `null`-Felder in jeder `PositionResponse`).
  Das sind Doku-Dateien, kein Test kippt.
- **Bestandstests, deren Verhalten die Story gewollt ändert:** keiner vorhergesagt. `VorbereitungsPflichtTests.cs:358`
  (`Uebung_Schon_Im_Plan_Bekommt_Keine_Zweite_Position`) bleibt nach Entscheidung 3 unverändert grün.

**Migration:** keine. **Testweg:** neue Datei `VorbereitungEndetMitDerArbeitTests.cs` (Binden, Prüfungen, wöchentlich,
Fenster 0, Löschen, Schalter, Client), dazu der `PatchSemanticsTests`-Fall, Vitest für Auswahl und Anzeige und eine E2E-Spec
„Vater bindet → Sohn ohne Pflicht“.

## Iteration 1 — umgesetzt

**Backend (API-First):** Vertrag um drei Felder erweitert (additiv, am Ende der Records). `PlanPositionsController`
prüft den Bezug (`SourceTestProblemAsync`), setzt ihn bei POST/PATCH, kennt den Schalter und ruft danach den Abgleich auf
(`ReconcileLinkedAsync`). `ClassTestPrepService.AlignSpansAsync`/`HandOverAsync` decken `Daily` und `Weekly` ab
(`EndsWithItsTest`). Eine Position mit ungestarteter, künftiger, geplanter eigener Arbeit läuft bis zum Tag davor
(`openIds`). Ist der Tag der eigenen Arbeit erreicht, endet die Pflicht am Vortag. Die Abrechnung und ihr Spiegel
`OwesDutyOn` lassen eine Periode aus, die über das Ende hinausreicht. `KlassenarbeitenController.Delete` schließt auch
gebundene Positionen einer ungestarteten Arbeit, bevor das `SetNull` den Bezug löscht. Der Kommentar
`ClassTestPrepService.cs:289` ist korrigiert.

**Client:** `AddPositionAsync`/`UpdatePositionAsync` tragen den Bezug über das DTO, ohne neue Methode. Belegt durch
`Client_Bindet_Beim_Anlegen_Und_Loest_Beim_Aendern`.

**Frontend:** `PlanPositions` bekommt von `VaterPlanDetail` den Plan-Kontext (Kind und Fach) und lädt die geplanten
Arbeiten des Kindes, mit eigenem `ListenAusfall`. Neues Feld „Vorbereitung auf …“ in `PositionFields` (Anlegen und
Bearbeiten), dazu die Anzeige „Pflicht bis …“ an der Zeile. Reine Funktionen `vorbereitungsAuswahl`, `arbeitText` und
`pflichtBisText`, eine Feldhilfe `vorbereitungAuf`.

**Fünfer-Zähler (Sprint 280):**

1. 🟡 Eigener Fund, Bestandstest nicht vorhergesagt: `VorbereitungsPflichtTests.Beendete_Pflicht_Laesst_Sich_Ueber_Kuer_Neu_Beginnen`
   (`VorbereitungsPflichtTests.cs:299`) erwartete, dass eine nach der Arbeit wiederbelebte Pflicht ohne Ende läuft. Sie trägt
   weiter den Bezug und endet darum mit der Arbeit (Entscheidung 1/AK 2). Schon vorher hätte der nächste Login sie nach B-758
   geschlossen; der Test prüfte nur den Stand direkt nach dem PATCH. Angepasst: Wiederbeleben mit Bezug → Ende bleibt;
   wiederbeleben und lösen (`clearSourceKlassenarbeit`) → ohne Ende. **Zähler 1.**
2. 🟡 Eigener Fund im neuen Test: `Woechentliche_Gebundene_Position_Angebrochene_Letzte_Woche_Kostet_Nichts` maß 0 statt −4,
   weil die Abrechnung nur 14 Tage zurückschaut (`MaxSettleLookbackDays`). Mit zwei Logins aufgebaut. Streng nach Freigabe 11
   gezählt, obwohl nur der neue Test betroffen war. **Zähler 2.**
3. 🟡 Bestandstest-Fixture nicht vorhergesagt: `PlanPositions.test.ts:23` (`LEER: PositionSettings`) brauchte die zwei neuen
   Pflichtfelder (tsc). **Zähler 3.**
4. 🟡 `pugling-reviewer` Fund 1: Der Zweig „Tag der eigenen Arbeit erreicht“ setzte das Ende auch dann auf den Vortag der
   eigenen Arbeit, wenn eine spätere Bündel-Arbeit die Pflicht schon verlängert hatte. Sagte man diese spätere Arbeit ab,
   wurden die gehaltenen Tage rückwirkend gestrichen. Die Verpflichtung nach B-659 entfiel damit. Behoben mit der Bedingung
   `pos.DutyUntil is null`. Regressionstest `Abgesagte_Spaetere_Arbeit_Kuerzt_Nicht_Auf_Die_Vergangene_Eigene`
   (erwartet D+4, nicht D+1). **Zähler 4.**
5. 🟡 `pugling-reviewer` Fund 2: Der PATCH prüfte einen unveränderten Bezug bei jedem Speichern. Nach einem Fachwechsel der
   Arbeit hätte das jede andere Einstellung der Position gesperrt, denn das Formular schickt den Bezug immer mit. Jetzt wird
   nur ein **geänderter** Bezug geprüft. Regressionstest `Unveraenderter_Bezug_Sperrt_Andere_Einstellungen_Nicht`.
   **Zähler 5.**

- 🟢 `pugling-reviewer` Fund 3, ohne Zählung: Eine gestartete eigene Arbeit urteilt jetzt über `SubjectFits` wie der Bezug
  selbst. Ein Plan ohne Fach behält so seinen Bezug. Test `Gestartete_Eigene_Arbeit_Haelt_Die_Position_Im_Plan_Ohne_Fach`.
- 🟢 `pugling-reviewer` Fund 4, ohne Zählung und ohne Änderung: Nach POST/PATCH gleicht `ReconcileLinkedAsync` das ganze
  Kind ab, nicht nur die eine Position. Das ist dieselbe Arbeit, die der nächste Login ohnehin tut, idempotent und nur bei
  gebundenen Positionen.

**Zählerstand 5 von 5.** Jeder weitere gezählte Fund beendet den Lauf.

## Runde 2 — Re-Review / Abnahme

**`frontend-reviewer` (13:45, nur gelesen):** zwei 🟡 und ein 🟢.

1. 🟡 Die Arbeiten werden mit `status: "Planned"` geladen. Eine gebundene, inzwischen benotete oder abgesagte Arbeit fehlt
   deshalb in der Auswahl, und das Formular zeigt „keine – Pflicht ohne Ende“, während die Zeile „Pflicht bis …“ trägt. Am
   Code bestätigt (`PlanPositions.tsx:101-104` gegen `:247-249`). Mein Vitest fütterte eine vergangene, aber noch geplante
   Arbeit und sah die Lücke darum nicht.
2. 🟡 Die Arbeiten tragen ihr Kind nicht an der Zeile (Regel B-170). Beim Planwechsel auf ein anderes Kind bietet das
   Ladefenster fremde Arbeiten an, und der Server weist sie mit `400` ab.
3. 🟢 Die Liste lädt nur beim Kindwechsel neu.

Beide 🟡 brauchen einen Code-Fix und zählen also. **Der Zähler stünde damit bei 7, über 5: Halt nach Freigabe 3/10, der
GESAMTE Lauf endet.** Die Funde sind nicht behoben. Sie stehen als Defekt in
[B-1860](backlog/B-1860-vorbereitungsauswahl-zeigt-gebundene-arbeit.md). Die Backend-Mutantenprobe lief noch zu Ende
(sonst wäre ein Mutant im Code stehen geblieben), dazu ein Gesamtlauf für ehrliche Zahlen. Danach habe ich nichts mehr
geändert.

**Rollengang:** **nicht gelaufen.** Es gab weder einen Kopie-Server auf :5208 noch einen E2E-Lauf. Die Spec
`frontend/e2e/vorbereitung-endet-mit-der-arbeit.spec.ts` ist geschrieben, aber nie ausgeführt.

- Vater: **noch nicht.** Die Auswahl lügt bei nicht mehr geplanten Arbeiten (B-1860).
- Sohn: **noch nicht.** Sein Weg ist nur durch Integrationstests belegt (`Bindung_An_Die_Arbeit_Von_Gestern_…`:
  `weeklyGoalsTotal` 1 → 0), nicht durch einen Klick.
- Creator: Regressionszeuge. Die Suite ist grün, kein Creator-Pfad steht im Diff.

## Retrospektive

**Nachschau:** wegen des Halts nicht durchgeführt. Index: Nachgeschaut 697 von 805 abgenommenen.

**Was durchkam:** Die eigenen Tore deckten die Regel „gebundene Arbeit bleibt wählbar“ nur bis zum Server-Filter ab. Der
Vitest prüfte die reine Funktion mit Daten, die der echte Abruf nie liefert. Die Komponentenprobe (F1–F10) mutierte nur
die Funktion, nie den Abruf. Gefunden hat es der Review, nicht ein Tor. Fund 2 ist eine bekannte Regel (B-170), die der
Brief nicht als Nachbarn nannte.

**Der eine Mechanismus:** keiner gelandet, weil der Lauf am Zähler endete. Vorschlag für den Vater, nicht umgesetzt: Der
Entwickler-Brief nennt bei einer Auswahl, die einen gespeicherten Wert behalten soll, auch den **Abruf** als Nachbarn
(„liefert der Server den gespeicherten Wert überhaupt?“). Dazu gehört ein Komponententest, dessen Mock den gespeicherten
Wert **nicht** liefert.

## Abschlussbericht

- **Ergebnis:** B-1694 **angehalten** (`in-arbeit`), nicht abgenommen. Grund: Der Fünfer-Zähler überschreitet 5, weil die
  beiden 🟡 des Frontend-Reviews auf die Zählerfunde 1–5 folgen.
- **Branch:** `claude/nachtlauf-2026-12-13-h-88cf99`, ein Commit auf `901b3c7a` (Hash im Commit-Log, ungepusht,
  ungemergt).
- **Tests:**
  - `dotnet test Pugling.sln -c Release`: **3630/3630 grün**, exit 0, nach der letzten Änderung.
  - Vitest: 180 Dateien / 2130 Tests grün; `tsc -b` sauber (vor den Backend-Review-Fixes, Frontend seitdem unverändert).
  - Backend-Mutanten M1–M26 alle rot, Frontend-Mutanten F1–F10 alle rot.
  - E2E: nicht gelaufen.
- **Migration:** keine.
- **Offene Fragen an den Vater:**
  1. B-1860 bauen (zwei Frontend-Funde, klein). Danach Rollengang und E2E, dann kann B-1694 abgenommen werden.
  2. Der Schalter „Bezug lösen“ entfernt ein laufendes Ende (≥ heute) bei Pflicht-Positionen. Vergangene Enden und
     freigegebene Spannen bleiben stehen. Das ist meine Auslegung von AK 1, bitte bestätigen.
  3. Die Auswahl bietet nur künftige Arbeiten an (Entscheidung 5). Der Rollengang aus AK 6 („Arbeit von gestern“) geht
     deshalb nur über die API bzw. das Skript, nicht über die Oberfläche. Soll die Oberfläche auch vergangene Arbeiten
     anbieten?
  4. Eine schon gestartete Arbeit, deren Fenster später auf 0 gesetzt wird, schließt auch von Hand gebundene Positionen
     (Semantik von B-758). Ist das gewollt?

**Nachtrag 2026-12-13, im Auftrag des Nutzers entschieden** („Beantworte die Fragen an den Vater selber nach deinen
eigenen Empfehlungen“; als Entscheidungen 7–10 in B-1694 eingetragen):

1. **Ja, erst B-1860 bauen**, dann Rollengang und E2E, dann B-1694 abnehmen.
2. **Bestätigt.** Lösen entfernt nur ein Ende ab heute. Vergangenes bleibt, abgerechnete Tage werden weder belastet noch
   erlassen.
3. **Nein, nur künftige Arbeiten.** Die Bindung an Vergangenes erledigen Skript und API. Im Web beendet „Taktung: keine“ eine
   Pflicht. AK 6 ist entsprechend präzisiert.
4. **Nein, nicht gewollt.** Eine von Hand gebundene Position soll ihrem Termin folgen, nicht dem Fenster. Das ist als
   [B-1861](backlog/B-1861-gebundene-position-ueberlebt-fenster-null.md) abgelegt (Defekt, unverifiziert, erst reproduzieren).

## Runde 3 — B-1860 und Abnahme (im Dialog mit dem Nutzer)

Der Nutzer im Dialog: „Ja, B-1860 bauen.“ Das ist kein Nachtlauf mehr. Der Fünfer-Zähler von Sprint 280 ist damit
abgeschlossen, und die Arbeit hier zählt nicht weiter.

- **Gebaut:** `PlanPositions.tsx` lädt die Klassenarbeiten ohne Statusfilter und reicht nur die des Plan-Kindes weiter. Eine
  gebundene Arbeit, die nicht mehr geplant ist, nennt ihren Zustand in der Option, etwa „(geschrieben)“ oder „(abgesagt)“.
  Drei Vitest-Fälle sind neu oder angepasst.
- **Belege:**
  - Mutanten G1–G4 alle rot, Grundlinie grün.
  - `tsc -b` sauber.
  - Vitest gesamt: 2132 Tests grün.
  - Re-Review `frontend-reviewer`: freigegeben, zwei 🟢 behoben, ein 🟢 offen (über 500 Arbeiten, Jahre entfernt).
- **E2E** `vorbereitung-endet-mit-der-arbeit.spec.ts` (5312/5182): 1 bestanden. Der Klick-Weg des Vaters und die Sicht des
  Sohnes sind damit maschinell gegangen.
- **Kopie-Gang :5208:**
  - Theodors Wochenposition 101 (Plan 13) an seine Arbeit vom 7.12. gebunden: `dutyUntil` 6.12., `weeklyGoalsTotal` 1 → 0,
    kein Malus aus der Bindung.
  - Auf den echten Zeilen ist bisher keine Position gebunden.
  - Beobachtung ohne Bezug zu dieser Story: Theodors Arbeiten 1 und 7 sowie Friedrichs Arbeiten 4 und 5 liegen in der
    Vergangenheit und stehen noch auf „Planned“. Beim ersten Login auf der Kopie buchte die Tagesabrechnung elf gerissene
    Tagesziele zu je −20. Das ist das bekannte Verhalten der Tagespflicht, keine Folge von B-1694.
- **Abnahme:** B-1694 und B-1860 **abgenommen**. Vater und Sohn haben abgenommen, der Creator ist Regressionszeuge.

### Abschlussbericht 2

- **Abgenommen:** B-1694, B-1860.
- **Offen:** B-1861 (Defekt, unverifiziert, erst reproduzieren).
- **Branch:** `claude/nachtlauf-2026-12-13-h-88cf99`, ungepusht, ungemergt. Keine Migration.
- **Tests:**
  - .NET 3630/3630 grün. Das Backend ist seit diesem Lauf unverändert.
  - Vitest-Endlauf: 180 Dateien, 2132 Tests grün.
  - E2E: 1/1.
