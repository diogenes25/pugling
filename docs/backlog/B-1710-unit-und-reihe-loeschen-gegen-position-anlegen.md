---
tags: [typ/story, status/abgenommen, bereich/katalog, rolle/creator, rolle/supervisor]
aliases: [Unit und Reihe löschen gegen Position anlegen]
status: abgenommen
prio: P3
art: Defekt
groesse: S
wo: backend
migration: nein
vertragsbruch: nein
quelle: docs/pm-sitzung-2026-12-11-b.md
nachgeschaut: "2026-12-12"
grund: ""
ersetzt_durch: []
entgangen_bei: []
wartet_auf: ""
nachgeschaut: "2026-12-12"
---

# B-1710 · Eine Unit oder Reihe löschen, während der Vater eine ihrer Übungen in einen Plan legt, endet in einem 500

Gefunden beim Bau von [B-1690](B-1690-buendel-und-keyresult-gegen-uebung-loeschen.md) (Spur b, 2026-12-11): dieselbe
Prüfen-dann-Schreiben-Form wie [B-1602](B-1602-uebung-loeschen-gegen-position-anlegen.md), eine Ebene höher.

## User Story

Als **Creator** möchte ich, dass das Löschen einer Unit oder einer ganzen Reihe neben dem Vater, der gerade eine ihrer
Übungen in einen Plan legt, entweder klappt oder sagt, dass der Inhalt verwendet wird – nie ein Serverfehler.

## Ist-Stand am Code (geprüft 2026-12-11, Spur b)

- Nachgestellt: `UnitLoeschenWettlaufTests` (zwei Fälle, je 20 Runden, `POST position {E}` neben `DELETE unit` bzw.
  `DELETE series`) am Stand `1c6f01fe`: erwartet `409 unit_content_in_use`, gemessen **500** auf der **Lösch**-Seite in
  beiden.
- Ursache am Code: `SeriesUnitsController.Delete` und `TextbookSeriesController.Delete` prüfen über
  `ExerciseUsageQueries.AnyBlockingAsync` und löschen danach, ohne Transaktion. Die Positions-Anlage speichert unter
  ihrer Sperre (B-1602) dazwischen; das Löschen kaskadiert auf die Übung und trifft `PlanPosition → Exercise` (Restrict).
- Die andere Reihenfolge (Unit weg, dann Anlage) ist schon richtig: die Anlage liest die Übung unter der Sperre und
  antwortet `400 invalid_reference`.

## Entscheidungen

1. **Das Unit- und das Reihen-Löschen nehmen dieselbe Schreibsperre** (Transaktion vor der Prüfung, bestätigt nach dem
   Löschen), wie `ExerciseControllerBase.Delete`. Begründung: alle Verweis-Schreiber sperren schon (B-1602, B-1690), also
   genügt die Sperre auf der Lösch-Seite. Kosten: keine sichtbaren.

## Akzeptanzkriterien

1. `POST position {E}` neben `DELETE unit` (E in der Unit): `201` + `409 unit_content_in_use` oder `204` + `400
   invalid_reference`, nie `500`, in 20 Runden. *Rot, wenn:* das Unit-Löschen außerhalb der Sperre prüft.
2. Dasselbe für `DELETE series`. *Rot, wenn:* das Reihen-Löschen außerhalb der Sperre prüft.
3. Ein Löschen unter der Sperre ist nach `204` vollzogen. *Rot, wenn:* `CommitAsync` fehlt.

## Schätzung

- **Größe S**, `wo: backend`, keine Migration, kein Vertragsbruch, kein neuer Fehlercode.
- **Angriffsplan:** in beiden `Delete` die Transaktion vor `AnyBlockingAsync`, `CommitAsync` nach `SaveChangesAsync`.
- **Testweg:** `UnitLoeschenWettlaufTests` (neu), Regression Unit-/Reihen-Löschtests, Mutanten-Probe.

## Verlauf

- **2026-12-11** — angelegt in Spur b ([Protokoll](../pm-sitzung-2026-12-11-b.md)) beim Bau von B-1690; am Code
  reproduziert (erwartet `409`, gemessen **500** auf dem Löschen, beide Fälle), allein gegrillt (Defekt) und geschätzt.
- **2026-12-11** — gebaut. AK 1 → `UnitLoeschenWettlaufTests.Unit_Loeschen_…`, M7 (`SeriesUnitsController.cs:168,178` ohne Sperre)
  → rot. AK 2 → `…Reihe_Loeschen_…`, M8 (`TextbookSeriesController.cs:297,307`) → rot. AK 3 → M15 (`SeriesUnitsController.cs:178`
  ohne Commit) gegen Katalog-Tests → rot; M16 (`TextbookSeriesController.cs:307`) gegen `CatalogManagementTests` **grün
  (abweichend)** – kein Test las die Reihe nach dem Löschen. Neuer Fall `…Reihe_Ist_Nach_Dem_Loeschen_Weg`, M16b → rot
  (Zähler-Fund 3). Mutanten-Probe (Debug, nach dem letzten Code-Edit, Tabelle im [Protokoll](../pm-sitzung-2026-12-11-b.md)). `pugling-reviewer`: kein Fund zu B-1710.
- **2026-12-12** — abgenommen (Spur b, Sprint 1, [Protokoll](../pm-sitzung-2026-12-11-b.md)). Rollengang: Vater an der Kopie (Port 5202): Position anlegen gegen Unit löschen 15 Runden – 10× `400 invalid_reference`/`204`, 5× `400 vocabulary_list_too_short`/`204` (die Anlage las die Übung, deren Wörter das Löschen schon mitnahm – ein sauberes `400`); kein `500`. Die `409`-Seite trägt der Integrationstest (an der Kopie gewann stets das Löschen). Creator: Regressionszeuge `CatalogManagementTests` grün. Volle Suite `dotnet test Pugling.sln -c Release` 3521/3521 bestanden; `exit=1` allein aus der Abdeckungs-Ratsche (`EndpointCoverageGuard`: 364 berührt statt 362, `TestResults/endpoint-coverage.txt` „0 offen“) – steht schon auf der Basis `1c6f01fe` (Spur c maß dasselbe ohne Route im Diff), dieser Diff fügt keine Action hinzu; nicht nachgezogen, Wert nach dem Gesamtmerge setzen.
- **2026-12-12** — Nachschau (Spur a, Sprint 1): `8f2375d0` gelesen – Lösch-Seite von Unit und Reihe in Ordnung. **Entgangen:** die Schreiber, die auf Reihe oder Unit *verweisen*, prüften weiter außerhalb der Sperre – Unit anlegen ([B-1730](B-1730-unit-anlegen-gegen-reihe-loeschen.md), am Code reproduziert: 500) und Lehrplan/Schulbuch/Creator-Profil ([B-1732](B-1732-weitere-katalog-verweise-ausserhalb-der-sperre.md)). Der Brief zählte nur die Schreiber von Verweisen auf `Exercise`.
- **2026-12-12** — nachgeschaut im Nachtlauf Spur b ([Protokoll](../pm-sitzung-2026-12-12-b.md), `pugling-reviewer`, nur gelesen): `SeriesUnitsController.Delete:168`/`TextbookSeriesController.Delete:297` sperren vor `AnyBlockingAsync`, prüfen die Existenz darunter und schreiben fest; Positionen ändern `ExerciseId` nur beim Anlegen (`:319`). **Befunde:** 🟡 Lehrplan-Unit außerhalb der Sperre → [B-1741](B-1741-lehrplan-prueft-fach-und-unit-ausserhalb-der-sperre.md); 🟢 Übung in gelöschte Unit → [B-1743](B-1743-uebung-in-geloeschte-unit-gibt-500.md).
