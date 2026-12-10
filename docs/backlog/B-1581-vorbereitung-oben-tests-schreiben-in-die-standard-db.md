---
tags: [typ/story, status/idee, bereich/qualitaet]
aliases: [VorbereitungObenTests Standard-DB]
status: idee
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

## Verlauf

- **2026-12-10** — angelegt (Nachtlauf Spur b, Fund beim Suitenlauf zu B-586, [pm-sitzung-2026-12-09-b](../pm-sitzung-2026-12-09-b.md)).
