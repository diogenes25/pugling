---
tags: [typ/story, status/verworfen, bereich/backend, rolle/vater]
aliases: [Lehrplan prüft Fach und Unit außerhalb der Schreibsperre]
status: verworfen
prio: P3
art: Defekt
groesse: ""
wo: backend
migration: nein
vertragsbruch: nein
quelle: docs/pm-sitzung-2026-12-12-b.md
grund: "gegenstandslos: schon behoben durch B-1732 (99c8a15a) und B-1713 (8ae4807a), auf main seit dem Merge 67a0adff; Spur b las den Code auf b38015cb"
ersetzt_durch: []
entgangen_bei: [B-1710, B-1711]
wartet_auf: ""
---

# B-1741 · Lehrplan anlegen/ändern prüft Fach und Unit außerhalb der Schreibsperre

Fund der Nachschau im Nachtlauf Spur b vom 2026-12-12 (`pugling-reviewer`, 🟡, nicht nachgebaut). Sprint-Ziel von B-1710/B-1711
war „Unit, Reihe, Fach gegen den **Plan**“ – aber `StudyPlansController.Create` (`:95-100`) und `Update` (`:206`) prüfen
`Subjects.AnyAsync` und `FindUnitAsync` ohne Transaktion. `StudyPlan.SubjectId`/`SeriesUnitId` sind `SetNull`-Fremdschlüssel
(`PuglingDbContext.cs:682-688`).

**Szenario:** `POST study-plans {subjectId: S}` neben `DELETE subjects/S` (bzw. `seriesUnitId: U` neben `DELETE units/U`, Unit
unbenutzt). Das Löschen gewinnt zwischen Prüfung und Einfügen, das Einfügen trifft FK 787 → **500** statt
`400 invalid_reference`.

Dieselbe Lücke bei weiteren Fach-Schreibern: `TextbookSeriesController:114` (Reihe anlegen/ändern), `TextbooksController:69/102`,
`CreatorProfilesController:213`. Der Kommentar `SubjectsController.cs:160-162` („jeder Schreiber einer Verwendung nimmt die
Sperre“) stimmt damit nicht. B-1711 Entscheidung 3 stellt nur den Stundenplan-Import zurück.

Vorschlag des Reviewers: in diesen Schreibern die Transaktion vor der Fach-/Unit-Prüfung beginnen (mindestens Lehrplan, den das
Sprint-Ziel nennt), sonst den Kommentar verengen und den Rest als eigene Story führen.

## Verlauf

- **2026-12-12** — angelegt aus der Nachschau von B-1710/B-1711 im Nachtlauf Spur b ([Protokoll](../pm-sitzung-2026-12-12-b.md)); Backend, außerhalb des Reviers
  dieser Spur (nur `frontend/`), darum nicht gebaut.
- **2026-12-13** — verworfen, gegenstandslos. Am Code nachgestellt in Spur a vom 2026-12-13 ([Protokoll](../pm-sitzung-2026-12-13-a.md)): die Fenster-Fälle in `KatalogLoeschenFensterTests` sind an `515597ff` grün (13/13, Release). Nachgelesen: `StudyPlansController.cs:97` und `:211` öffnen die Transaktion vor `Subjects.AnyAsync`/`FindUnitAsync`; `TextbookSeriesController.cs:114` liegt in `ValidateReferencesAsync`, aufgerufen nach der Sperre `:139`/`:234`; `TextbooksController.cs:71`/`:107` und `CreatorProfilesController.cs:92`/`:141` ebenso. Fenster-Fälle `Plan_Anlegen_Neben_Fach_Loeschen…`, `Plan_Unit_Setzen_Neben_Unit_Loeschen…`, `Reihe_…` (2), `Lehrbuch_…` (2), `Profil_…` (2); ihre Rückspiel-Probe steht im Protokoll der Spur a vom 2026-12-12 (Iteration 1/2). Die Kommentar-Behauptung `SubjectsController.cs:160-162` stimmt damit.
