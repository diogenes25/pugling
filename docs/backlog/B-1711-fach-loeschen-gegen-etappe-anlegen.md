---
tags: [typ/story, status/abgenommen, bereich/katalog, rolle/creator, rolle/supervisor]
aliases: [Fach löschen gegen Etappe anlegen]
status: abgenommen
prio: P3
art: Defekt
groesse: XS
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

# B-1711 · Ein Fach löschen, während der Vater eine Etappe darauf setzt, endet in einem 500

Gefunden beim Bau von [B-1690](B-1690-buendel-und-keyresult-gegen-uebung-loeschen.md) (Spur b, 2026-12-11): dieselbe
Form wie [B-1710](B-1710-unit-und-reihe-loeschen-gegen-position-anlegen.md), am Fach.

## User Story

Als **Creator** möchte ich, dass das Löschen eines Fachs neben dem Vater, der gerade eine Etappe auf dieses Fach setzt,
entweder klappt oder sagt, dass das Fach verwendet wird – und als **Vater**, dass meine Etappe dann klar abgewiesen wird.

## Ist-Stand am Code (geprüft 2026-12-11, Spur b)

- Nachgestellt: `FachLoeschenWettlaufTests` (`POST …/key-results {subjectId: S}` neben `DELETE subjects/{S}`, 20 Runden)
  am Stand `1c6f01fe`: erwartet `400 invalid_reference` oder `409 subject_in_use`, gemessen **500** (die Etappe traf den
  Fremdschlüssel `KeyResult → Subject`, Restrict).
- Ursache am Code: `SubjectsController.Delete` prüft `KeyResults`/`TimetableEntries`/`Exercises` und löscht danach ohne
  Transaktion; `ObjectiveService.AddKeyResultAsync` prüft das Fach und speichert ohne Transaktion.

## Entscheidungen

1. **Das Fach-Löschen nimmt die Schreibsperre**; die Etappen-Schreiber nehmen sie mit B-1690 (Entscheidung 2 dort). Kosten:
   keine sichtbaren.
2. **Auch die Klassenarbeit prüft ihr Fach unter der Sperre** (Anlegen und PATCH; Review-Fund 🟡-1 des Sprints). Ihr
   Fremdschlüssel auf das Fach ist `SetNull` – sie blockiert das Löschen nicht, aber ihr Insert/Update mit einem eben
   gelöschten Fach scheitert am Schlüssel. Kosten: PATCH einer Klassenarbeit hält die Sperre ab der Fach-Prüfung.
3. **Der Stundenplan-Import bleibt ungesperrt** (zurückgestellt). Er schreibt `TimetableEntries` mit Fach im
   Hintergrund (WebUntis); ein Fach-Löschen genau dann ist unwahrscheinlich, und der Import hat eine eigene
   Fehlerbehandlung je Lauf. Kosten: dort bleibt der seltene Fehler möglich, als Hinweis im Protokoll.

## Akzeptanzkriterien

1. `POST key-results {subjectId: S}` neben `DELETE subject S`: `201` + `409 subject_in_use` oder `204` + `400
   invalid_reference`, nie `500`, in 20 Runden. *Rot, wenn:* das Fach-Löschen ohne Sperre prüft (500 auf dem Löschen) oder
   die Etappe ohne Sperre prüft (500 auf der Etappe).
2. `POST class-tests {subjectId: S}` neben `DELETE subject S`: Löschen `204`, die Arbeit `201` oder `400
   invalid_reference`, nie `500`, in 20 Runden. *Rot, wenn:* `Create` das Fach außerhalb der Sperre prüft.
3. Dasselbe für `PATCH class-tests/{id} {subjectId: S}` (`200`). *Rot, wenn:* `Update` das Fach außerhalb der Sperre prüft.

## Schätzung

- **Größe XS**, `wo: backend`, keine Migration, kein Vertragsbruch, kein neuer Fehlercode.
- **Angriffsplan:** nach B-1690; in `SubjectsController.Delete` die Transaktion vor die Verwendungsprüfung, `CommitAsync`
  nach dem Löschen; in `KlassenarbeitenController.Create`/`Update` die Transaktion vor die Fach-Prüfung.
- **Testweg:** `FachLoeschenWettlaufTests` (neu), Regression `FachEigentumTests`/`FachLoeschenSperreTests`, Mutanten-Probe.

## Verlauf

- **2026-12-11** — angelegt in Spur b ([Protokoll](../pm-sitzung-2026-12-11-b.md)) beim Bau von B-1690; am Code
  reproduziert (erwartet `400`/`409`, gemessen **500**), allein gegrillt (Defekt) und geschätzt.
- **2026-12-11** — gebaut. AK 1 → `FachLoeschenWettlaufTests.Fach_Loeschen_Neben_Etappe_Anlegen_…`, M9 (`SubjectsController.cs:162,180`
  ohne Sperre) → rot, M6 (Etappe ohne Sperre) → rot; M17 (`:180` ohne Commit) gegen Fach-Tests → rot. Review 🟡-1: die
  Klassenarbeit prüft ihr Fach außerhalb der Sperre – nachgestellt (zwei neue Fälle, je 20 Runden, erwartet `2xx`/`400`,
  gemessen **500** in beiden), Entscheidung 2 und AK 2/3 ergänzt. AK 2 → `…Klassenarbeit_Mit_Fach_Anlegen_…`, M1
  (`KlassenarbeitenController.cs:138,167`) → rot; AK 3 → `…Klassenarbeit_Fach_Aendern_…`, M2 (`:200,256`) → rot, M11 (`:256`
  ohne Commit) → rot. Mutanten-Probe (Debug, nach dem letzten Code-Edit, Tabelle im [Protokoll](../pm-sitzung-2026-12-11-b.md)).
- **2026-12-12** — abgenommen (Spur b, Sprint 1, [Protokoll](../pm-sitzung-2026-12-11-b.md)). Rollengang: Vater an der Kopie (Port 5202): Etappe mit Fach gegen Fach löschen 15 Runden – 12× `400`/`204`, 3× `201`/`409 subject_in_use`; Klassenarbeit mit Fach gegen Fach löschen 15 Runden – 10× `201`/`204`, 5× `400`/`204`; kein `500`. Volle Suite `dotnet test Pugling.sln -c Release` 3521/3521 bestanden; `exit=1` allein aus der Abdeckungs-Ratsche (`EndpointCoverageGuard`: 364 berührt statt 362, `TestResults/endpoint-coverage.txt` „0 offen“) – steht schon auf der Basis `1c6f01fe` (Spur c maß dasselbe ohne Route im Diff), dieser Diff fügt keine Action hinzu; nicht nachgezogen, Wert nach dem Gesamtmerge setzen.
- **2026-12-12** — Nachschau (Spur a, Sprint 1): `bcf8dfc5` gelesen – Fach-Löschen unter der Sperre in Ordnung. **Entgangen:** weitere Schreiber eines Fach-Verweises außerhalb der Sperre ([B-1732](B-1732-weitere-katalog-verweise-ausserhalb-der-sperre.md): Lehrplan, Schulbuch, Creator-Profil, Kategorie, Grammatik-Thema); Reihe anlegen/ändern stand schon als Hinweis in B-1713.
- **2026-12-12** — nachgeschaut im Nachtlauf Spur b ([Protokoll](../pm-sitzung-2026-12-12-b.md), `pugling-reviewer`, nur gelesen): `SubjectsController.Delete:163` sperrt vor den Verwendungsprüfungen `:168/:176`, prüft die Existenz `:165`, schreibt `:183` fest; Klassenarbeit `Create`/`Update` prüfen das Fach unter der Sperre. **Befund 🟡:** Lehrplan und weitere Fach-Schreiber außerhalb der Sperre, Kommentar `:160-162` zu weit → [B-1741](B-1741-lehrplan-prueft-fach-und-unit-ausserhalb-der-sperre.md).
