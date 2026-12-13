---
tags: [typ/story, status/abgenommen, bereich/katalog, rolle/creator, rolle/supervisor]
aliases: [Weitere Prüfen-dann-Schreiben-Stellen]
status: abgenommen
prio: P3
art: Defekt
groesse: S
wo: backend
migration: nein
vertragsbruch: nein
quelle: docs/pm-sitzung-2026-12-11-b.md
grund: ""
ersetzt_durch: []
entgangen_bei: []
wartet_auf: ""
nachgeschaut: "2026-12-13"
---

# B-1713 · Drei weitere Prüfen-dann-Schreiben-Stellen gegen ein Löschen im Katalog

Hinweise aus dem Review von Sprint 1 der Spur b vom 2026-12-11 (`pugling-reviewer`, 🟢), am Code gelesen, nicht
nachgestellt. Dieselbe Familie wie [B-1690](B-1690-buendel-und-keyresult-gegen-uebung-loeschen.md),
[B-1710](B-1710-unit-und-reihe-loeschen-gegen-position-anlegen.md), [B-1711](B-1711-fach-loeschen-gegen-etappe-anlegen.md):

1. **Stundenplan-Eintrag gegen Fach-Löschen:** `TimetableController` (Anlegen, ~Z. 46–61) prüft das Fach außerhalb der
   Sperre; ein Fach-Löschen dazwischen lässt den Insert am Fremdschlüssel (`TimetableEntry → Subject`, Restrict) scheitern.
   Kein 500 – der pauschale `catch (DbUpdateException)` macht daraus `409 timetable_slot_taken`, also **der falsche Grund**
   („Platz belegt“ statt „Fach weg“). `SchoolTimetableService` (~Z. 62–76) antwortet in derselben Lage
   `concurrency_conflict` – vertretbar.
2. **Übung anlegen gegen Unit-Löschen:** `ExerciseControllerBase` (Anlegen, ~Z. 147) und `WeakWordReviewService` (~Z. 106)
   prüfen die Unit vor ihrer eigenen Transaktion; ein Unit-Löschen dazwischen → Fremdschlüssel → 500 beim Creator. Der
   Creator läuft hier nur gegen sich selbst (eigene Unit).
3. **Reihe anlegen/ändern gegen Fach-Löschen** (selbst gefunden beim Messen von B-1711, nicht vom Reviewer):
   `TextbookSeriesController` (~Z. 114) prüft das Fach vor dem Speichern ohne Sperre. Ein Fach-Löschen dazwischen lässt
   das Speichern am Fremdschlüssel der Reihe auf das Fach scheitern (500), oder – wenn es danach kommt – eine Reihe mit
   Übungen ohne Fach zurück, was B-404 verbieten will.

Vor dem Bau nachstellen (Muster `FachLoeschenWettlaufTests`, `UnitLoeschenWettlaufTests`). Nicht in Sprint 1: das
Sprint-Ziel (kein 500 zwischen Löschen und Verweisen des Vaters) ist ohne sie erfüllt – Punkt 1 ist kein 500, Punkt 2
und 3 sind Creator-Wege.

## User Story

Als **Creator** (und als **Vater** bei der Wiederholung schwacher Wörter) möchte ich, dass Anlegen oder Ändern neben dem
Löschen genau des Eintrags, auf den es zeigt, entweder klappt oder sauber abgelehnt wird – nie ein Serverfehler.

## Ist-Stand am Code (geprüft 2026-12-12, Spur a)

- **Punkt 1 ist erledigt**: der Merge-Review `b38015cb` hat `TimetableController.Create` unter die Sperre gestellt und
  den `catch` auf UNIQUE (2067) verengt; `FachLoeschenWettlaufTests.Stundenplan_Eintrag_Neben_Fach_Loeschen_Nennt_Den_Richtigen_Grund`
  hält es. `SchoolTimetableService` bleibt bei `concurrency_conflict` (vertretbar, wie notiert).
- Punkt 2 und 3 nachgestellt am Stand `b38015cb` mit `KatalogLoeschenFensterTests` (`DeleteInWriteWindow`, je Lauf
  deterministisch): Übung anlegen neben Unit löschen **500**; Wiederholung aus Wörtern neben Unit löschen **500**; Reihe
  anlegen neben Fach löschen **500**; Reihe auf ein Fach umhängen neben dessen Löschen **500**.
- Nachbar gleicher Form: Unit anlegen neben Reihe löschen **500** → eigene Story [B-1730](B-1730-unit-anlegen-gegen-reihe-loeschen.md).
  Ändern einer gerade gelöschten Zeile (andere Form) → [B-1731](B-1731-aendern-einer-gerade-geloeschten-zeile.md), `idee`.

## Entscheidungen

1. **Die Schreibseite nimmt die Sperre vor ihrer Prüfung**: `ExerciseControllerBase.Create` immer und als erstes (bisher
   nur mit Bauziel), Commit nach Rechte-Vergabe und Wörtern; `WeakWordReviewService` vor dem Lesen der Unit;
   `TextbookSeriesController.Create`/`Update` vor `ValidateReferencesAsync`. Begründung: alle Löscher sperren schon
   (B-1602, B-1710, B-1711). Kosten: jedes Anlegen einer Übung hält die Sperre während seiner Prüfungen.
2. **Die Doppel-Prüfung der Wiederholung läuft dadurch mit unter der Sperre**: zwei gleiche Anfragen antworten
   nacheinander (die zweite `409 review_already_in_plan`) statt beide durchzulassen. Begründung: Nebenwirkung derselben
   Sperre, nur richtiger. Kosten: keine.

## Akzeptanzkriterien

1. Übung anlegen neben Unit löschen: `201`, danach `204`, die Übung ist mit der Unit weg. *Rot, wenn:* `Create` die Unit
   außerhalb der Sperre prüft.
2. Wiederholung aus Wörtern neben Unit löschen: `201`, danach `409 unit_content_in_use`. *Rot, wenn:* die Wiederholung die
   Unit außerhalb der Sperre liest.
3. Reihe anlegen neben Fach löschen: `201`, danach `204`, die Reihe steht ohne Fach. *Rot, wenn:* `Create` das Fach
   außerhalb der Sperre prüft.
4. Reihe auf Fach S umhängen neben S löschen: `200`, danach `409 subject_in_use`, die Reihe hängt an S. *Rot, wenn:*
   `Update` das Fach außerhalb der Sperre prüft.

## Schätzung

- **Größe S**, `wo: backend`, keine Migration, kein Vertragsbruch, kein neuer Fehlercode.
- **Angriffsplan:** je Schreiber die Transaktion vor die Prüfung, `CommitAsync` nach dem letzten Speichern;
  `BuildPathLockAsync` in `Create` entfällt (sonst verschachtelt).
- **Testweg:** `KatalogLoeschenFensterTests` (neu), Regression Katalog-, Bauweg- und `WeakWordReviewTests`, Rückspiel-Probe.

## Verlauf

- **2026-12-11** — angelegt in Spur b ([Protokoll](../pm-sitzung-2026-12-11-b.md)) aus dem Review von Sprint 1.
- **2026-12-12** — am Code nachgestellt (Stand `b38015cb`, `KatalogLoeschenFensterTests` mit `DeleteInWriteWindow`): Punkt 1 schon behoben (`b38015cb`); Punkt 2 und 3 je erwartet `201`/`200` auf der Schreibseite, gemessen **500** in allen vier Fällen. Allein gegrillt (Defekt), geschätzt S, gebaut.
- **2026-12-12** — AK 1 → `…Uebung_Anlegen_Neben_Unit_Loeschen…` (Z. 69), Rückspiel `ExerciseControllerBase.cs` → nur dieser Fall rot. AK 2 → `…Wiederholung_Aus_Woertern…` (Z. 90), Rückspiel `WeakWordReviewService.cs` → nur dieser rot. AK 3 und 4 → `…Reihe_Anlegen…` (Z. 125) und `…Reihe_Fach_Aendern…` (Z. 147), Rückspiel `TextbookSeriesController.cs` → beide rot; Mutante nur in `Update` (Sperre durch `null` ersetzt) → nur AK 4 rot, AK 3 hängt also an `Create`. Grundlinie nach jedem Rückspiel 6/6 grün.
- **2026-12-12** — `pugling-reviewer`: kein 🔴, ein 🟡 außerhalb des Diffs (weitere Schreiber → [B-1732](B-1732-weitere-katalog-verweise-ausserhalb-der-sperre.md), zählt nicht), 🟢 Doku-Umbruch und Reihenfolge `CreateClient`/`Armed` im Nachzug-Test behoben (ohne Zählung); Zähler Sprint 1: 0. Volle Suite `dotnet test Pugling.sln -c Release` (37 min unter vier parallelen Spuren): 3540/3541; der eine Fall `ImpersonationTests.Lesegang_Durch_Die_Sohn_Oberflaeche_Hinterlaesst_Nichts` brach mit HTTP-Timeout (100 s) ab und lief allein grün (23/23 mit den Fenster-Tests, Release) – Last, nicht der Diff. Kein Frontend berührt, Vitest nicht gelaufen.
- **2026-12-12** — abgenommen (Spur a, Sprint 1). Rollengang an der Kopie (Port 5201), Creator/Vater: Fach, zweites Fach, Reihe mit Fach, Unit, Vokabel-Übung (`201`, `grantCount` 1, zwei Items) angelegt; Übung in unbekannter Unit `404`; Reihe umgehängt `200`, auf unbekanntes Fach `400 invalid_reference`; Fach mit Übungen löschen `409 subject_in_use`; Wiederholung aus Wort 25 in Plan 13 `201`, dieselbe noch einmal `409 review_already_in_plan`. Die Wettläufe selbst sind von Hand nicht zu treffen; sie trägt der Integrationstest. Sohn: Regressionszeuge (alle Kinder `200` beim Login).
