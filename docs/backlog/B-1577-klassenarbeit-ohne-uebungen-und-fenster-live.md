---
tags: [typ/story, status/abgenommen, bereich/klassenarbeit, rolle/supervisor]
aliases: []
status: abgenommen
prio: P3
art: Wunsch
groesse: ""
wo: "beides"
migration: ""
vertragsbruch: ""
quelle: "B-944 (geteilt im Nachtlauf a 2026-12-09, Befunde am Code geprüft)"
unverifiziert: false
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
- **2026-12-14** — Nachtlauf 2/B ([Protokoll](../pm-sitzung-2026-12-14-b2.md)), Freigabe des Nutzers (Autonomer Modus) 2026-12-14, Entscheidung nach Empfehlung des Agenten, Entscheidung 1: beide Wünsche nach Empfehlung bauen. (1) Der Server nennt `prepBlockedReason: no_exercises`, wenn die geplante Arbeit weder ein Bündel noch eine eigene Position hat (`ClassTestPrepService`); die Liste sagt „noch keine Übungen zugewiesen“ statt „etwa 0 Karten je Tag“. Ein Bündel, das nur 0 Karten ergibt (zurückgezogenes Material), behält seine 0 und seinen Hinweis. (2) `FensterEditor` zieht einen geänderten Serverwert nach (abgeleiteter Zustand statt Schlüssel, damit die Erfolgsmeldung bleibt – B-942); dieselbe Zahl lässt eine halb getippte Eingabe stehen. Rote Proben: Backend `Arbeit_Ohne_Uebungen_Nennt_Den_Grund…` erwartet `no_exercises`, gemessen `null` (Grund fehlte); vitest „zieht ein geändertes Fenster nach“ erwartet 9, Altcode behielt 5. 136 Tests (Vorbereitung/Klassenarbeit) grün, vitest `VaterClassTests` 33 grün.
