---
tags: [typ/story, status/ausformuliert, bereich/klassenarbeit]
aliases: []
status: ausformuliert
prio: P3
art: Defekt
groesse: ""
wo: "backend"
migration: ""
vertragsbruch: ""
quelle: "B-944 (geteilt im Nachtlauf a 2026-12-09, Befunde am Code geprüft)"
grund: ""
ersetzt_durch: []
entgangen_bei: []
wartet_auf: ""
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

## Verlauf

- **2026-12-09** — aus [B-944](B-944-vorbereitungs-pflicht-restpunkte.md) herausgelöst (Nachtlauf a, Protokoll [pm-sitzung-2026-12-09-a.md](../pm-sitzung-2026-12-09-a.md)); Ist-Stand am Code des Branches `claude/nachtlauf-2026-12-09-a-a1db3e` geprüft.
