---
tags: [typ/story, status/idee, bereich/turmspiel, rolle/student]
aliases: []
status: idee
prio: P3
art: Defekt
groesse: ""
wo: game
migration: ""
vertragsbruch: ""
quelle: Nachtlauf d 2026-12-13 (docs/pm-sitzung-2026-12-13-d.md), Rollengang Sprint 240
unverifiziert: true
grund: ""
ersetzt_durch: []
entgangen_bei: []
wartet_auf: ""
---

# B-1814 · Turmspiel: `smoke_export.sh` hängt, wenn der Export einen adb-Server startet

Im Nachtlauf d (2026-12-12, 16:18) schrieb `tests/smoke_export.sh` das Paket `build/testpaket/game.pck` (16:19:11),
kam aber nie zum ersten Smoke: der Konsolen-Starter von Godot blieb über fünf Minuten ohne CPU stehen. Zur selben
Sekunde (16:19:14) startete ein neuer `adb`-Prozess – vermutlich vom Android-Export-Plugin, das dabei die
Ausgabe-Pipe des Konsolen-Starters erbt, sodass dieser auf ihr Ende wartet. Im Export-Log steht als Letztes
`EditorSettings not instantiated yet when getting setting "export/android/shutdown_adb_on_exit"`. In Sprint 203 lief
das Skript durch (dort lief adb wohl schon). Umgangen durch Abbrechen und die drei Smokes direkt gegen das fertige
Paket. Bewusst nicht in Sprint 240: dessen Ziel (Smokes zählen Engine-Fehler) ist ohne das erreicht.

## Verlauf

- **2026-12-12** — angelegt im Nachtlauf d.
