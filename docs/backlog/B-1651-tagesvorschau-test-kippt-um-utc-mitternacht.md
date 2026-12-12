---
tags: [typ/story, status/abgenommen, bereich/qualitaet]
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
entgangen_bei: [B-1447]
wartet_auf: ""
nachgeschaut: "2026-12-12"
---

# B-1651 · `DayPreviewTests` kippt zwischen 0 und 1 Uhr deutscher Zeit

`backend/Pugling.Api.Tests/DayPreviewTests.cs:16` nimmt „morgen“ als `DateOnly.FromDateTime(DateTime.UtcNow).AddDays(1)`.
Der Server rechnet „heute“ und „morgen“ im deutschen Lerntag (`LearningDay`, B-730). Zwischen 23:00 und 24:00 UTC (im
Winter 0–1 Uhr in Berlin) zeigen beide auf verschiedene Tage.

**Beobachtet** im Nachtlauf a (2026-12-11): die volle Suite lief 23:35–00:18 UTC; `Morgen_Zeigt_Faecher_Mit_Thema_Aus_Der_Schule_Sonst_Aus_Der_Unit`
fiel mit erwartet 3 / gemessen 1 (`DayPreviewTests.cs:103`). Allein wiederholt um 01:25 Berlin: 5 von 5 grün.

Dieselbe Familie wie B-1470 (UTC-Specs) und B-1591 (`PflichtMalusTests`).

**Vorschlag:** den Test auf die `TestClock` der Fabrik stellen (`Clock.FreezeAt`) oder „morgen“ über `LearningDay` bilden.

## User Story

Als Entwickler möchte ich, dass `DayPreviewTests` zu jeder Uhrzeit dasselbe Ergebnis liefert, damit ein rotes Test-Tor
nachts einen echten Fehler meint und nicht die Uhr.

## Ist-Stand am Code

- `DayPreviewTests.cs:16` (auf `1c6f01fe`): `Tomorrow => DateOnly.FromDateTime(DateTime.UtcNow).AddDays(1)`, als
  Property bei **jedem** Zugriff neu gerechnet.
- Die Suite rechnet den Lerntag in UTC (`PuglingWebAppFactory.cs:78`, `LearningDay:TimeZone = UTC`); der Server liest
  „heute“ aus der `TestClock` der Fabrik (`:73`), die ungefroren die Systemzeit liefert.

## Die echte Lücke

**Die Diagnose der Idee stimmt nicht.** Test und Server rechnen beide in UTC; einen Versatz Berlin/UTC gibt es in der
Suite nicht. Der Fall kippt, wenn **ein einzelner Testfall über UTC-Mitternacht läuft**: die Stunden werden für das alte
„morgen“ eingetragen (`:84-98`), die Vorschau fragt den Server nach Mitternacht (`:100`) – dann trifft nur Kunst, die
für „übermorgen“ eingetragen war. Genau das ergibt erwartet 3 / gemessen 1. 00:00 UTC ist 01:00 Berlin; der beobachtete
Lauf ging 23:35–00:18 UTC über diese Grenze.

## Entscheidungen

Autonom gegrillt (Freigabe 1, `art: Defekt`, nur Testcode).

1. **Die Uhr der Fabrik je Testfall einfrieren** (`TestClock.FreezeNow` im Feld-Initialisierer, xUnit baut die Klasse je
   Fall neu) und `Tomorrow` aus derselben Uhr bilden. Begründung: Test und Server lesen einen Zeitpunkt; die Kreuzung
   ist damit ausgeschlossen, nicht nur unwahrscheinlicher. Kosten: die Fabrik ist je Testklasse eigen, ein Einfrieren
   wirkt nur in `DayPreviewTests`.

## Akzeptanzkriterien

1. Ein Lauf über UTC-Mitternacht ändert das Ergebnis von `Morgen_Zeigt_Faecher_Mit_Thema_Aus_Der_Schule_Sonst_Aus_Der_Unit`
   nicht.
2. Alle fünf Fälle der Klasse bleiben grün.

## Schätzung

**Größe: XS**, `wo: backend` (nur Test), keine Migration, kein Vertragsbruch. Testweg: rote Probe mit simulierter
Kreuzung (Uhr des Servers vor der Abfrage auf 00:00:01 des eingetragenen „morgen“ gesetzt), dann der Umbau.

## Verlauf

- **2026-12-11** — angelegt (Nachtlauf a, Fund beim Suitenlauf nach Sprint 1; nicht im Diff des Sprints, ohne Zählung).
- **2026-12-11** — Nachtlauf a ([Protokoll](../pm-sitzung-2026-12-11-a.md)): am Code geprüft, Diagnose korrigiert (siehe
  Die echte Lücke), autonom gegrillt, geschätzt XS. Rote Probe am Ausgangsstand mit simulierter Kreuzung (Server-Uhr vor
  der Abfrage auf 00:00:01 UTC des eingetragenen „morgen“): erwartet 3 / gemessen 1 – dieselbe Zahl wie in der Nacht.
- **2026-12-11** — gebaut: Uhr je Fall eingefroren, `Tomorrow` aus der Fabrik-Uhr. AK 2 → 5/5 grün. AK 1 ist
  **strukturell** belegt, nicht per Mutante: ohne Einfrieren ist der Fall außerhalb von 23:59–00:00 UTC grün, eine
  Mutante „FreezeNow entfernt“ bliebe tagsüber grün (Absichtserklärung im Sinne von `CLAUDE.md`). Die rote Probe oben
  zeigt den Mechanismus; nach dem Umbau kann die Server-Uhr während des Falls nicht mehr laufen.
- **2026-12-11** — `pugling-reviewer`: keine 🔴/🟡. Geprüft: die Fabrik ist je Testklasse eigen (kein Durchsickern),
  JWT rechnet mit der Systemuhr (`TokenService.cs:80`), der WebUntis-Import liest `learningDay.Today` aus der gefrorenen
  Uhr. 🟢 ohne Zählung: `TimetableEntry.CreatedAt` nimmt die Wanduhr (`TimetableEntities.cs:30`), die Vorschau vergleicht
  mit gefrorenen Tagen; der Reviewer hat den Mitternachtsfall von `Ein_Altes_Schulthema_…` nachgerechnet (Rand 7 gegen 6
  Tage) – hält. Gelassen.
- **2026-12-11** — **abgenommen** (Nachtlauf a, Sprint 1): zweiter voller Lauf `dotnet test Pugling.sln -c Release` **3510 von 3511 grün** (27 min 37 s unter der Last der vier
Spuren); der eine Fall `ContractDocumentTests.Vertragsdokument_BeschreibtDieLeitungWahrheitsgemaess` brach nach 4 min 54 s
beim Laden des OpenAPI-Dokuments ab („client aborted“) und lief einzeln grün. Rollengang: die Rolle ist der Entwickler; Beleg ist die Suite (kein Produktpfad im Diff). Commit `7b6e18c2`.
- **2026-12-12** — Nachschau (Spur a, Sprint 1): `DayPreviewTests` friert die Uhr je Fall ein (`Frozen(host)` im Konstruktor, Z. 17/24; `Tomorrow` liest die Fabrik-Uhr, Z. 20). Kein Befund.
