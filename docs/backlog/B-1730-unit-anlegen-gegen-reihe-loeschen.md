---
tags: [typ/story, status/abgenommen, bereich/katalog, rolle/creator]
aliases: [Unit anlegen gegen Reihe löschen]
status: abgenommen
prio: P3
art: Defekt
groesse: S
wo: backend
migration: nein
vertragsbruch: nein
quelle: docs/pm-sitzung-2026-12-12-a.md
grund: ""
ersetzt_durch: []
entgangen_bei: [B-1710]
wartet_auf: ""
nachgeschaut: "2026-12-13"
---

# B-1730 · Eine Unit anlegen, während ihre Reihe gelöscht wird, endet in einem 500

Gefunden beim Bau von [B-1713](B-1713-weitere-pruefen-dann-schreiben-stellen.md) (Spur a, 2026-12-12): dieselbe
Prüfen-dann-Schreiben-Form wie B-1713 Punkt 2, eine Ebene höher.

## User Story

Als **Creator** möchte ich, dass das Anlegen einer Unit neben dem Löschen ihrer Reihe (etwa aus zwei offenen Tabs)
entweder klappt oder „nicht gefunden“ sagt – nie ein Serverfehler.

## Ist-Stand am Code (geprüft 2026-12-12, Spur a)

- Nachgestellt: `KatalogLoeschenFensterTests.Unit_Anlegen_Neben_Reihe_Loeschen_Endet_Nie_Im_500` am Stand `b38015cb`:
  erwartet `201` + `204`, gemessen **500** auf dem Anlegen.
- Ursache: `SeriesUnitsController.Create` liest die Reihe (Eigentum, Fach für Grammatik-Themen) ohne Sperre und
  speichert danach; `TextbookSeriesController.Delete` löscht unter der Sperre (B-1710) dazwischen, das Einfügen trifft
  `SeriesUnit → TextbookSeries`.

## Entscheidungen

1. **`SeriesUnitsController.Create` nimmt die Schreibsperre vor dem Lesen der Reihe** und bestätigt nach dem
   Speichern. Begründung: das Löschen sperrt schon, also genügt die Sperre auf der Schreibseite; die andere Reihenfolge
   (Reihe weg, dann Anlegen) antwortet unter der Sperre `404`. Kosten: keine sichtbaren.

## Akzeptanzkriterien

1. `POST …/units` neben `DELETE textbook-series/{R}` im Fenster zwischen Lesen und Schreiben: `201`, danach `204`, die
   Unit ist mit der Reihe weg. *Rot, wenn:* das Anlegen die Reihe außerhalb der Sperre liest.

## Schätzung

- **Größe S**, `wo: backend`, keine Migration, kein Vertragsbruch, kein neuer Fehlercode.
- **Angriffsplan:** Transaktion vor `FirstOrDefaultAsync` der Reihe, `CommitAsync` nach `SaveChangesAsync`.
- **Testweg:** `KatalogLoeschenFensterTests` (neu), Regression Katalog-Tests, Rückspiel-Probe.

## Verlauf

- **2026-12-12** — angelegt in Spur a ([Protokoll](../pm-sitzung-2026-12-12-a.md)) beim Bau von B-1713; am Code
  nachgestellt (erwartet `201`/`204`, gemessen **500** auf dem Anlegen), allein gegrillt (Defekt) und geschätzt; gebaut.
- **2026-12-12** — AK 1 → `KatalogLoeschenFensterTests.Unit_Anlegen_Neben_Reihe_Loeschen…` (Z. 170); Rückspiel `SeriesUnitsController.cs` auf `HEAD` → nur dieser Fall rot (Anlegen 500), Grundlinie danach grün.
- **2026-12-12** — `pugling-reviewer`: kein 🔴, ein 🟡 außerhalb des Diffs (weitere Schreiber → [B-1732](B-1732-weitere-katalog-verweise-ausserhalb-der-sperre.md), zählt nicht), 🟢 Doku-Umbruch und Reihenfolge `CreateClient`/`Armed` im Nachzug-Test behoben (ohne Zählung); Zähler Sprint 1: 0. Volle Suite `dotnet test Pugling.sln -c Release` (37 min unter vier parallelen Spuren): 3540/3541; der eine Fall `ImpersonationTests.Lesegang_Durch_Die_Sohn_Oberflaeche_Hinterlaesst_Nichts` brach mit HTTP-Timeout (100 s) ab und lief allein grün (23/23 mit den Fenster-Tests, Release) – Last, nicht der Diff. Kein Frontend berührt, Vitest nicht gelaufen.
- **2026-12-12** — abgenommen (Spur a, Sprint 1). Rollengang an der Kopie: Unit anlegen `201`, nach dem Löschen der Reihe `404`. Den Wettlauf trägt der Integrationstest.
