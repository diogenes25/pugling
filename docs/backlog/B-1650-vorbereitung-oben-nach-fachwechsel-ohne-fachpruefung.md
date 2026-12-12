---
tags: [typ/story, status/abgenommen, bereich/klassenarbeit, rolle/student]
aliases: []
status: abgenommen
prio: P3
art: Defekt
groesse: S
wo: backend
migration: nein
vertragsbruch: nein
quelle: docs/pm-sitzung-2026-12-10-a.md
grund: ""
ersetzt_durch: []
entgangen_bei: [B-1563]
wartet_auf: ""
nachgeschaut: "2026-12-12"
---

# B-1650 · „Vorbereitung oben“ hebt nach einem Fachwechsel die geschlossene Position im alten Fach an

`PositionProgressService.PreparationFirstAsync` (`PositionProgressService.cs:613-618`, B-1563) hebt eine Position an den
Anfang des Tages, deren `SourceKlassenarbeitId` auf eine geplante, noch kommende Arbeit zeigt – ohne das Fach zu prüfen.
Seit B-1572 startet eine Arbeit nach einem Fachwechsel im neuen Fach neu; die geschlossene Position im alten Plan zeigt aber
weiter auf sie und steht dann oben, als wäre sie Probe.

**Wirkung:** nur die Reihenfolge. „Als Nächstes dran“ nimmt die erste offene Position, die geschlossene ist nicht offen.
Dasselbe gab es schon vor B-1572 beim Verkleinern des Fensters.

**Vorschlag:** im Join `&& k.SubjectId == plan.SubjectId`, wie die Deckungsregel in `ClassTestPrepService.AlignSpansAsync`.
Nicht im Nachtlauf a gebaut: die Datei liegt im Revier von Spur b.

## User Story

Als Sohn möchte ich oben auf meinem Tag nur die Übung sehen, die wirklich auf meine nächste Klassenarbeit vorbereitet,
damit ich nicht eine Übung zuerst mache, deren Pflicht längst beendet ist.

## Ist-Stand am Code

- `PositionProgressService.PreparationFirstAsync` (`PositionProgressService.cs:608-630` auf `1c6f01fe`): die `made`-Hälfte
  nimmt jede Position des Tages, deren `SourceKlassenarbeitId` auf eine geplante Arbeit mit `ScheduledDate > day` zeigt
  (`:612-618`) – ohne Fach, ohne Blick auf die Pflicht. Die Bündel-Hälfte (`:619-631`) prüft beides (`OwesDuty`,
  `IsDailyDuty`, Fach des Plans).
- Wer die Position schließt: `ClassTestPrepService.AlignSpansAsync` (`ClassTestPrepService.cs:451-498`) ruft
  `CloseDutyAsync`, sobald keine Arbeit **des Fachs** sie mehr deckt; `CloseDutyAsync` setzt `DutyUntil` auf heute (heute
  erfüllt) oder gestern (`PositionProgressService.cs:312`). `SourceKlassenarbeitId` bleibt stehen (nur `HandOverAsync`
  hängt um, `:317-338`).
- Die Position bleibt in der Tagesliste (`InDayView`, `:97`), ihre Tageskadenz ist danach `None` (`DutyCadenceOn`, `:108`).

## Die echte Lücke

Zwei Fälle, beide nur Reihenfolge („Als Nächstes dran“ nimmt die erste **offene** Position):
(a) Arbeit aus dem Fenster geschoben, Pflicht gestern geschlossen → Kadenz heute `None`, trotzdem oben.
(b) Fachwechsel, nachdem die Position heute schon erfüllt war → `DutyUntil = heute`, Kadenz heute noch täglich, Arbeit
in fremdem Fach, trotzdem oben. Fall (b) fängt nur die Fachprüfung, Fall (a) nur die Pflichtprüfung.

## Entscheidungen

Autonom gegrillt (Freigabe 1, `art: Defekt`).

1. **`made` nur für Positionen mit täglicher Pflicht am Tag** (`IsDailyDuty(PositionStatus.Cadence)`). Begründung: die
   Doku der Methode sagt schon „Free and weekly positions are not lifted“. Kosten: an einem vom Planer bestimmten Tag ist
   eine Vorbereitungs-Position, die keine Aufgabe des Tages ist, nicht mehr oben – wie in der Bündel-Hälfte.
2. **Nicht `OwesDuty`**, anders als der Story-Vorschlag. Begründung: `OwesDuty` ist am freien Sonntag und in einer Pause
   falsch; die Probe am Sonntag vor einer Montagsarbeit soll oben bleiben. Kosten: die zwei Hälften prüfen nicht wörtlich
   gleich.
3. **Fach der Arbeit = Fach des Plans** im Join, wie `AlignSpansAsync`.

## Akzeptanzkriterien

1. Eine Vorbereitungs-Position, deren Pflicht gestern geschlossen wurde, steht nicht oben, obwohl ihre Arbeit geplant und
   noch voraus ist.
2. Eine Vorbereitungs-Position, deren Arbeit in ein anderes Fach gewechselt ist, steht nicht oben, auch wenn ihre Pflicht
   heute noch läuft.
3. Die Bestandsfälle von `VorbereitungObenTests` bleiben grün.

## Schätzung

**Größe: S**, `wo: backend`, keine Migration, kein Vertragsbruch. Risiko: Planer-Tage (Entscheidung 1). Angriffsplan:
rote Probe in `VorbereitungObenTests`, dann der Join. Testweg: Integrationstests, Mutanten je Bedingung. Vorhergesagte
Bestandstest-Änderung (Freigabe 13): `VorbereitungObenTests.AttachTest` (`:41-56`) setzt das Fach des Plans an die Arbeit,
sonst fällt `A_position_preparing_a_planned_test_stands_on_top` an der neuen Fachprüfung.

## Verlauf

- **2026-12-10** — angelegt (Nachtlauf a, `pugling-reviewer` 🟢 1 zu Sprint 1, ohne Zählung).
- **2026-12-11** — erweitert bei der Nachschau zu B-1563: die `made`-Hälfte prüft weder Fach noch Fenster noch, ob die Position heute schuldet. Eine aus dem Fenster geschobene Arbeit (Position geschlossen) hebt ihre Position ebenso an. Vorschlag: `made` auf `OwesDuty`-Positionen und das Fach des Plans beschränken. `entgangen_bei: B-1563`.
- **2026-12-11** — Nachtlauf a ([Protokoll](../pm-sitzung-2026-12-11-a.md)): am Code bestätigt (siehe Ist-Stand),
  autonom gegrillt (Freigabe 1), geschätzt S. Rote Probe: `A_closed_preparation_position_is_not_lifted` erwartet
  [gewöhnlich, Vorbereitung] / gemessen [Vorbereitung, gewöhnlich]; `A_preparation_position_of_a_test_moved_to_another_subject_is_not_lifted`
  ebenso (2 rot von 11).
- **2026-12-11** — gebaut: AK 1 → `VorbereitungObenTests.cs:A_closed_preparation_position_is_not_lifted`, Mutante M1
  (Pflichtfilter `:615` ausgeschaltet) → rot an genau diesem Test; AK 2 →
  `A_preparation_position_of_a_test_moved_to_another_subject_is_not_lifted`, Mutante M2 (Fachvergleich `:620` entfernt) →
  rot an genau diesem Test; AK 3 → 11/11 grün. Gemessen an `1c6f01fe + Arbeitsbaum`, Grundlinie nach dem Zurückspielen grün.
- **2026-12-11** — `pugling-reviewer`: keine 🔴/🟡. Drei 🟢, ohne Zählung: (1) Arbeit im selben Fach aus dem Fenster
  geschoben, Position heute schon erfüllt → `DutyUntil = heute`, sie bleibt bis Mitternacht oben. **Bewusst gelassen:**
  sie ist erfüllt, „Als Nächstes dran“ überspringt sie; ein Fenster-Check bräuchte die Fenster-Option im
  `PositionProgressService` für einen Tag Reihenfolge. (2) `null == null` im Fachvergleich (Fach gelöscht, `SetNull` an
  Plan und Arbeit) hebt weiter an – gleich wie `AlignSpansAsync:467`, das die Pflicht dann auch weiterlaufen lässt;
  beide Senken bleiben einig. (3) Doku-Zeile umbrochen (Kosmetik, behoben). Weitere Leser von `SourceKlassenarbeitId`
  geprüft (`SummaryAsync`, `HandOverAsync`, `PullInAsync`, `AlignSpansAsync`): keiner mit derselben Lücke; der Planer
  liest das Bündel ohne Fach → [B-1700](B-1700-tagesplaner-buendel-ohne-fachpruefung.md) (`Frage`).
- **2026-12-11** — **abgenommen** (Nachtlauf a, Sprint 1): zweiter voller Lauf `dotnet test Pugling.sln -c Release` **3510 von 3511 grün** (27 min 37 s unter der Last der vier
Spuren); der eine Fall `ContractDocumentTests.Vertragsdokument_BeschreibtDieLeitungWahrheitsgemaess` brach nach 4 min 54 s
beim Laden des OpenAPI-Dokuments ab („client aborted“) und lief einzeln grün. Rollengang Sohn an der Kopie `:5201` (Server nach dem letzten Code-Edit gestartet): Friedrichs Mathe-Vorbereitung (Arbeit 16.12.) steht oben, Theodor und Testjunge in Planreihenfolge; keine echte Position mit `SourceKlassenarbeitId` in einem aktiven Plan – die zwei Fälle trägt der Integrationstest. Commit `7b6e18c2`.
- **2026-12-12** — Nachschau (Spur a, Sprint 1): `7b6e18c2` und Merge-Fix `b38015cb` gelesen – `PositionProgressService` hebt nur `IsDailyDuty`-Positionen an, deren Arbeit geplant, künftig und im Fach des Plans liegt (`x.SubjectId != null && x.SubjectId == x.PlanSubjectId`, Z. 620–622); Fälle `VorbereitungObenTests` Z. 135/151. Kein Befund.
