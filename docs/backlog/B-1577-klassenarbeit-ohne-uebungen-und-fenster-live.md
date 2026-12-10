---
tags: [typ/story, status/idee, bereich/klassenarbeit, rolle/supervisor]
aliases: []
status: idee
prio: P3
art: Wunsch
groesse: ""
wo: "beides"
migration: ""
vertragsbruch: ""
quelle: "B-944 (geteilt im Nachtlauf a 2026-12-09, Befunde am Code geprüft)"
unverifiziert: true
grund: ""
ersetzt_durch: []
entgangen_bei: []
wartet_auf: ""
---

# B-1577 · Klassenarbeit ohne Übungen: ein Grund statt „etwa 0 Karten je Tag“; Fenster-Wert live

Zwei Wünsche aus B-944, die ein Mensch entscheiden muss:

1. Ohne zugewiesene Übungen zeigt die Liste „etwa 0 Karten je Tag“. Der Server liefert `sum = 0` ohne Sperrgrund (`ClassTestPrepService.cs:152-162`, Anzeige `VaterClassTests.tsx:225`). Besser wäre ein Grund wie „noch keine Übungen zugewiesen“.
2. Der `FensterEditor` liest seinen Wert nur beim Einhängen (`VaterClassTests.tsx:256`, `key={id}` seit B-942). Ändert ein anderer Erwachsener den Wert, sieht man ihn erst nach dem Neuladen.

## Verlauf

- **2026-12-09** — aus [B-944](B-944-vorbereitungs-pflicht-restpunkte.md) herausgelöst (Nachtlauf a, Protokoll [pm-sitzung-2026-12-09-a.md](../pm-sitzung-2026-12-09-a.md)); Ist-Stand am Code des Branches `claude/nachtlauf-2026-12-09-a-a1db3e` geprüft.
