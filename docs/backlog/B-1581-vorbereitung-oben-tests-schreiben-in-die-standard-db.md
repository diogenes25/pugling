---
tags: [typ/story, status/abgenommen, bereich/qualitaet]
aliases: [VorbereitungObenTests Standard-DB]
status: abgenommen
prio: P2
art: Defekt
groesse: S
wo: backend
migration: nein
vertragsbruch: nein
quelle: docs/pm-sitzung-2026-12-09-b.md
grund: ""
ersetzt_durch: []
wartet_auf: ""
entgangen_bei: B-1563
nachgeschaut: 2026-12-11
---

# B-1581 · `VorbereitungObenTests` schreiben in die Standard-`pugling.db` statt in eine Wegwerf-DB

`backend/Pugling.Api.Tests/VorbereitungObenTests.cs:15` nimmt eine nackte `WebApplicationFactory<Program>` als
Klassen-Fixture statt `PuglingWebAppFactory`. Damit gilt die Verbindung aus `appsettings.json`
(`Data Source=pugling.db`), und die Tests migrieren und beschreiben eine `pugling.db` im Ausgabeordner
(`Pugling.Api.Tests/bin/<Konfiguration>/net10.0/`), die von Lauf zu Lauf liegen bleibt.

**Beobachtet** im Nachtlauf Spur b (2026-12-10): Die Datei trug noch eine verworfene Migration
(`20261209223601_FeedbackReply`, vor dem Neuanlegen unter neuem Zeitstempel). Die volle Suite fiel darauf mit fünf
roten Tests dieser Klasse (`duplicate column name: RepliedAt`); nach Löschen der Datei grün. In CI (frischer Runner)
unsichtbar, lokal nach jedem Neuanlegen einer Migration rot – und ein Test, der eine bleibende Datei beschreibt, verletzt
die Wegwerf-Regel aus `backend/Pugling.Api.Tests/CLAUDE.md`.

Nicht in Spur b behoben: die Datei gehört zum Revier von Spur a (B-1563).

**Vorschlag:** `PuglingWebAppFactory` als Fixture; dazu prüfen, ob ein Tor (Konventions-Test: keine Testklasse nimmt
`WebApplicationFactory<Program>` direkt) die Klasse von Fehlern abfängt.

## Entscheidungen

1. **Die Fixture ist schon behoben** (`a1f3c5c0`, B-1563-Nacharbeit, 2026-12-09). Offen ist nur das Tor.
2. **Ein Konventions-Tor: keine Testklasse nimmt `WebApplicationFactory<Program>` als Klassen-Fixture.** Gemessen: 0
   Verstöße auf `dea48efb`; die Fehlerklasse kam zweimal vor (B-1563 und der Grund für
   `PuglingWebAppFactoryBase`). Begründung: Der Schaden ist nicht ein roter Test, sondern eine beschriebene
   Entwicklungs-DB – das sieht keine Suite. Kosten: Wer bewusst einen Host ohne Wegwerf-DB will, muss ihn in die
   Ausnahmeliste schreiben. Das Tor ist ein Story-AK (vom Vorschlag der Story getragen), kein Retro-Mechanismus.

## Akzeptanzkriterien

1. `ConventionGuardTests` fällt, sobald eine Testklasse `IClassFixture<WebApplicationFactory<Program>>` (oder einen
   Konstruktor-Parameter dieses Typs) trägt. *Rot, wenn* die Fixture von `VorbereitungObenTests` zurückgedreht wird.

## Schätzung

**Größe: S**, keine Migration. Ein Test.

## Verlauf

- **2026-12-10** — angelegt (Nachtlauf Spur b, Fund beim Suitenlauf zu B-586, [pm-sitzung-2026-12-09-b](../pm-sitzung-2026-12-09-b.md)).
- **2026-12-10** — gegrillt (autonom, Freigabe 1: `art` Defekt) und geschätzt im Nachtlauf a ([pm-sitzung-2026-12-10-a](../pm-sitzung-2026-12-10-a.md)); Ist-Stand am Code von `dea48efb` nachgeprüft.
- **2026-12-11** — gebaut: `ConventionGuardTests.Test_Hosts_Nehmen_Die_Wegwerf_Datenbank` (`ConventionGuardTests.cs:1155`): jede `IClassFixture`/`ICollectionFixture`, die eine `WebApplicationFactory<Program>` ist, muss von `PuglingWebAppFactoryBase` erben; Selbstschutz gegen leeren Scan. Gemessen auf `dea48efb`: 0 Verstöße. Mutante `B-1581` (Fixture von `VorbereitungObenTests` zurück auf die nackte Factory) → rot. **Neues Tor als Story-AK** – im Abschlussbericht gesondert genannt.
- **2026-12-11** — **abgenommen** (Sprint 1 Nachtlauf a): Commit `296cffcc`; Rollengang an der Kopie `:5201` (Vater + Sohn abgenommen, Creator Regressionszeuge), `pugling-reviewer` ohne Blocker (1 🟡 behoben), Mutanten nach der letzten Änderung alle belegt; volle Suite 3495 von 3496 grün – der eine rote Test (`DayPreviewTests`, UTC-Fenster, allein 5/5 grün) liegt außerhalb des Diffs → [B-1651](B-1651-tagesvorschau-test-kippt-um-utc-mitternacht.md).
- **2026-12-11** — Nachschau (Nachtlauf a, [Protokoll](../pm-sitzung-2026-12-11-a.md)): `ConventionGuardTests.Test_Hosts_Nehmen_Die_Wegwerf_Datenbank` (`:1155-1172`) scannt `IClassFixture<>` und `ICollectionFixture<>`; ein Konstruktor-Parameter ohne eine der beiden löst xUnit nicht auf, die AK-Formulierung ist damit gedeckt. Selbstschutz (`Assert.Contains(... PuglingWebAppFactory)`) vorhanden. Ein `new WebApplicationFactory<Program>()` im Testrumpf fängt das Tor nicht – außerhalb der AK. Kein Befund.
