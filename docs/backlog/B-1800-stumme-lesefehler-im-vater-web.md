---
tags: [typ/story, status/idee, bereich/frontend, rolle/vater]
aliases: [Stumme Lesefehler, useAsync ohne Fehleranzeige]
status: idee
prio: P3
art: Defekt
groesse: ""
wo: frontend
migration: nein
vertragsbruch: nein
quelle: docs/pm-sitzung-2026-12-13-c.md
unverifiziert: true
grund: ""
ersetzt_durch: []
entgangen_bei: []
wartet_auf: ""
---

# B-1800 · Stumme Lesefehler im Vater-Web: `useAsync` ohne jede Fehleranzeige

Beim Ausformulieren von [B-1744](B-1744-listenausfall-mit-platzhalter-daneben.md) gefunden: Abfragen, deren `.error` die Datei
nirgends liest – scheitert das Laden, steht eine leere Liste oder eine leere Auswahl, ohne Kasten und ohne „Erneut laden“.
Gemessen per Skript über `src/vater/*.tsx` (eine `const x = useAsync`-Variable, deren Datei weder `x.error` noch
`abfrage={x}` enthält), Stand `515597ff`: **41 Abfragen**. Die meisten speisen Auswahlfelder (Fächer, Reihen, Units, Tags –
dort ist die Hausregel aus B-172, den Ausfall neben die Liste zu stellen, noch nicht durchgezogen); auffällig, weil
Hauptinhalt: die **Katalogsuche der Klassenarbeit** (`VaterClassTests.tsx:317/361`, nach gescheiterter Suche steht nichts) und
der **Vokabel-Store im Übung-Anlegen** (`VaterExerciseCreate.tsx:378/539`, leeres Raster).

Nicht in B-1744 gezogen: eine andere Form (kein Kasten da, der falsch steht, sondern keiner), und je Stelle zu entscheiden, ob
ein Kasten hingehört (eine Auswahl, die ein anderer Kasten schon deckt, braucht keinen zweiten).

## Verlauf

- **2026-12-12** — angelegt im Nachtlauf c ([Protokoll](../pm-sitzung-2026-12-13-c.md)) beim Ausformulieren von B-1744; nicht gebaut.
