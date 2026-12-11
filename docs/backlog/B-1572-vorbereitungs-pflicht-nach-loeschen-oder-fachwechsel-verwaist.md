---
tags: [typ/story, status/abgenommen, bereich/klassenarbeit]
aliases: []
status: abgenommen
prio: P3
art: Defekt
groesse: M
wo: "backend"
migration: nein
vertragsbruch: nein
quelle: "B-944 (geteilt im Nachtlauf a 2026-12-09, Befunde am Code geprüft)"
grund: ""
ersetzt_durch: []
entgangen_bei: []
wartet_auf: ""
nachgeschaut: 2026-12-11
---

# B-1572 · Vorbereitungs-Pflicht verwaist nach Löschen oder Fachwechsel der Arbeit

**User Story.** Als Kind möchte ich keine Vorbereitungs-Pflicht für eine Arbeit, die abgesagt, verschoben oder in ein
anderes Fach gelegt wurde, damit ich nicht für einen Termin lerne (und Münzen verliere), den es so nicht mehr gibt.

**Ist-Stand.**

- **Löschen** (`Controllers/Supervisor/KlassenarbeitenController.cs:257-273`): Zuerst wird die Arbeit abgesagt und abgeglichen. Deckt eine zweite Arbeit die Position mit, verlängert der Abgleich sie bis zu deren Termin. Danach setzt der FK (`Data/PuglingDbContext.cs:702`, `SetNull`) `SourceKlassenarbeitId` auf null. `AlignSpansAsync` lädt nur Positionen mit `SourceKlassenarbeitId != null` (`Services/Shared/ClassTestPrepService.cs:356`) und sieht diese Position nie wieder. Wird später auch die zweite Arbeit abgesagt oder verschoben, läuft die Pflicht bis zum alten Ende weiter.
- **Fachwechsel** (`KlassenarbeitenController.cs:196-202`): Die eigene Arbeit deckt ihre Position ohne Prüfung des Fachs (`ClassTestPrepService.cs:369`, `k.Id == pos.SourceKlassenarbeitId`). Die Pflicht läuft deshalb im Plan des alten Fachs weiter. Weil `PrepStartedOn` schon gesetzt ist, entsteht im neuen Fach keine.

**Die echte Lücke.** Die Kopplung Position → Arbeit hängt an einer Fremdschlüssel-Spalte, die beim Löschen verschwindet und das
Fach nicht mitprüft.

**Akzeptanzkriterien (Entwurf).**

1. Wird eine Arbeit gelöscht, deren Position eine zweite Arbeit mitdeckt, dann schließt diese Position, sobald auch die zweite Arbeit sie nicht mehr deckt. Dazu gibt es einen Test mit zwei Arbeiten.
2. Nach einem Fachwechsel endet die Pflicht im alten Fach. Ob im neuen Fach eine Vorbereitung startet, ist Entscheidung 1 (unten). Dazu gibt es einen Test.
3. Die Kette der Migrationen wird nur verlängert, falls überhaupt nötig.

**Offene Punkte.**

1. Fachwechsel: die Vorbereitung im neuen Fach neu starten (`PrepStartedOn` zurücksetzen) oder nur die alte Pflicht schließen?
2. Löschen: Die verwaisten Positionen vorher auf die deckende Arbeit umhängen, oder `AlignSpansAsync` auch Positionen mit `SourceKlassenarbeitId == null` und offenem `DutyUntil` erfassen lassen?

## Entscheidungen

1. **Fachwechsel startet die Vorbereitung im neuen Fach neu** (`PrepStartedOn` und `PrepLeftOutExerciseIds` zurück auf
   leer, danach Abgleich). Begründung: Die Arbeit gibt es weiter, nur in einem anderen Fach; „nur schließen“ ließe sie für
   immer ohne Pflicht, weil der Start einmalig ist – das ist die zweite Hälfte des Defekts. Kosten: Das Bündel wird neu
   eingefroren; was seit dem ersten Start ins Bündel kam, zählt jetzt mit. Der Neustart schuldet ab heute, nie rückwirkend.
2. **Die eigene Arbeit deckt ihre Position nur im eigenen Fach.** `AlignSpansAsync` prüft das Fach auch für
   `SourceKlassenarbeitId`. Begründung: sonst läuft die alte Pflicht im alten Plan weiter. Kosten: keine bekannte – eine
   Position im Plan eines anderen Fachs war nie gewollt.
3. **Löschen hängt laufende Positionen auf die deckende Arbeit um**, bevor der FK sie verwaist (Variante 1 des offenen
   Punkts 2). Begründung: Variante 2 („auch Positionen ohne Quelle abgleichen“) würde jede gewöhnliche tägliche Position
   ohne Klassenarbeit erfassen und schließen – sie sind von Vorbereitungs-Positionen nicht zu unterscheiden. Kosten: Die
   Position zählt danach als „für die deckende Arbeit gemacht“ (`PullInAsync` → `made`); das ist für deren späteres
   Nachziehen richtig, denn die Position ist jetzt ihre.

## Akzeptanzkriterien

1. Zwei Arbeiten decken dieselbe Übung; die frühere (Quelle) wird gelöscht, die spätere danach abgesagt → die Position
   schließt. *Rot, wenn* sie bis zum alten Ende weiterläuft.
2. Fachwechsel einer gestarteten Arbeit → die Position im alten Plan schließt, im aktiven Plan des neuen Fachs entsteht
   eine neue ab heute. *Rot, wenn* die alte weiterläuft oder im neuen Fach keine entsteht.
3. Keine Migration.

## Schätzung

**Größe: M**, keine Migration, kein Vertragsbruch. `KlassenarbeitenController.Update`/`Delete`,
`ClassTestPrepService.AlignSpansAsync`, zwei bis drei Tests.

## Verlauf

- **2026-12-09** — aus [B-944](B-944-vorbereitungs-pflicht-restpunkte.md) herausgelöst (Nachtlauf a, Protokoll [pm-sitzung-2026-12-09-a.md](../pm-sitzung-2026-12-09-a.md)); Ist-Stand am Code des Branches `claude/nachtlauf-2026-12-09-a-a1db3e` geprüft.
- **2026-12-10** — gegrillt (autonom, Freigabe 1: `art` Defekt) und geschätzt im Nachtlauf a ([pm-sitzung-2026-12-10-a](../pm-sitzung-2026-12-10-a.md)); Ist-Stand am Code von `dea48efb` nachgeprüft.
- **2026-12-11** — rote Proben: `VorbereitungsRaenderTests.cs:140` Löschen+Absagen **erwartet DutyUntil D−1, gemessen D+4**; `VorbereitungsRaenderTests.cs:164` Fachwechsel **erwartet D−1, gemessen D+2** (alte Pflicht lief weiter, im neuen Fach entstand keine).
- **2026-12-11** — gebaut: `AlignSpansAsync` deckt nur im Fach des Plans (auch die eigene Arbeit); `Update` setzt beim Fachwechsel `PrepStartedOn`/`PrepLeftOutExerciseIds` zurück; `Delete` ruft `HandOverAsync` (hängt laufende Positionen auf die deckende gestartete Arbeit mit dem spätesten Termin um). AK 1 → `VorbereitungsRaenderTests.cs:140`, Mutante `B-1572-loeschen` → rot. AK 2 → `VorbereitungsRaenderTests.cs:164`, Mutanten `B-1572-fach-deckt` und `B-1572-neustart` → rot. AK 3: keine Migration.
- **2026-12-11** — Review-Fund 🟡 (`pugling-reviewer`, gezählt): nach dem Fachwechsel zählte `PullInAsync` die geschlossene Position im alten Plan als „gemacht“ und gab der ersten Position im neuen Plan nur einen Anteil des Malus. Rote Probe `VorbereitungsRaenderTests.cs:195` **erwartet 5, gemessen 2**; behoben (`made` nur im Zielplan), Mutante `B-1572-review-made` → rot. 🟢 „Vorbereitung oben“ ohne Fachprüfung → [B-1650](B-1650-vorbereitung-oben-nach-fachwechsel-ohne-fachpruefung.md) (Revier Spur b, ohne Zählung); 🟢 eine Bündel-Abfrage je (Position × Arbeit) in `HandOverAsync` behoben (ohne Zählung).
- **2026-12-11** — Rollengang Kopie `:5201` (Testjunge, Kind 4): zwei Arbeiten (11.12.+3/+5) mit Übung 190 → Position 270 Quelle 8; DELETE 8 → Quelle 9, Ende 15.12. bleibt; PATCH 9 abgesagt → Ende 10.12. (heute 11.12., offen gezählt nicht). Fachwechsel Englisch→Französisch: Plan 17 Ende 10.12., Plan 18 neu ab 11.12. bis 13.12., Malus 5.
- **2026-12-11** — **abgenommen** (Sprint 1 Nachtlauf a): Commit `9fc932be`; Rollengang an der Kopie `:5201` (Vater + Sohn abgenommen, Creator Regressionszeuge), `pugling-reviewer` ohne Blocker (1 🟡 behoben), Mutanten nach der letzten Änderung alle belegt; volle Suite 3495 von 3496 grün – der eine rote Test (`DayPreviewTests`, UTC-Fenster, allein 5/5 grün) liegt außerhalb des Diffs → [B-1651](B-1651-tagesvorschau-test-kippt-um-utc-mitternacht.md).
- **2026-12-11** — nachgeschaut (Nachtlauf a, Retro Sprint 2): Prüfpunkt Schreiber von `SubjectId`/`PrepStartedOn` außerhalb des Controllers – die Oberfläche ruft `updateClassTest` nur mit Note/Status (`VaterClassTests.tsx:90`) und Fenster (`:274`), einen Fachwechsel bietet sie nicht; der einzige Weg bleibt `PATCH`, den `VorbereitungsRaenderTests` hält. Kein Befund.
