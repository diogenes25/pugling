---
tags: [typ/story, status/idee, bereich/katalog, rolle/creator]
aliases: [Ziel löschen gegen Vorstufe anlegen]
status: idee
prio: P3
art: Defekt
groesse: ""
wo: backend
migration: ""
vertragsbruch: ""
quelle: docs/pm-sitzung-2026-12-04-l.md
unverifiziert: true
grund: ""
ersetzt_durch: []
entgangen_bei: []
wartet_auf: ""
---

# B-1530 · Ein Ziel löschen, während jemand eine Vorstufe darauf anlegt, endet vermutlich in einem 500

Nachbar von [B-860](B-860-aufbau-weg-wettlauf-baut-kette.md), beim Entwickler-Brief gefunden, gelesen am Code, nicht
nachgestellt. `Delete` prüft „hat dieses Ziel Vorstufen?“ (`backend/Pugling.Api/Controllers/Creator/ExerciseControllerBase.cs`,
Abfrage auf `BuildTargetExerciseId == exerciseId` vor `Remove`) ohne die Sperre aus B-860. Läuft ein `POST X {target: T}`
dazwischen, besteht `DELETE T` die Prüfung, und das Löschen trifft auf den Fremdschlüssel `NoAction`
(`Data/PuglingDbContext.cs`) – vermutlich ein 500 statt `409 exercise_is_build_target`. Keine Kette, kein Datenverlust;
darum nicht in B-860 mitgenommen (dessen Ziel ist ohne diesen Fall erfüllt). `entgangen_bei` bleibt leer: der Fall liegt im
Code von B-700, ein Rennen, das dessen Abnahme nicht prüfen sollte – zuordnen erst nach dem Nachstellen.

## Verlauf

- **2026-12-03** — angelegt im Nachtlauf l ([Protokoll](../pm-sitzung-2026-12-04-l.md)), aus dem Brief zu B-860.
