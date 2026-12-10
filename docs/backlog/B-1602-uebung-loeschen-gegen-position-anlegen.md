---
tags: [typ/story, status/idee, bereich/katalog, rolle/creator, rolle/supervisor]
aliases: [Übung löschen gegen Position anlegen]
status: idee
prio: P3
art: Defekt
groesse: ""
wo: backend
migration: nein
vertragsbruch: nein
quelle: B-1530
unverifiziert: true
grund: ""
ersetzt_durch: []
entgangen_bei: []
wartet_auf: ""
---

# B-1602 · Eine Übung löschen, während der Vater sie in einen Plan legt, endet vermutlich in einem 500

Nachbar von [B-1530](B-1530-ziel-loeschen-gegen-vorstufe-anlegen.md): `ExerciseControllerBase.Delete` prüft die
Verwendung (`ExerciseUsageQueries.CountBlockingAsync`) und löscht danach. Das Anlegen einer Plan-Position nimmt keine
Sperre; läuft es dazwischen, trifft das Löschen auf den Fremdschlüssel `PlanPosition → Exercise` (`Restrict`). Gelesen am
Code, nicht nachgestellt. Nicht in B-1530 mitgenommen: dessen Ziel (Bau-Pfad) ist ohne diesen Fall erfüllt, und die
Reparatur bräuchte eine Sperre auch auf der Positions-Anlage.

## Verlauf

- **2026-12-09** — angelegt im Nachtlauf Spur d ([Protokoll](../pm-sitzung-2026-12-09-d.md)), aus dem Brief zu B-1530.
