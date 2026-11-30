---
tags: [typ/story, status/verworfen, bereich/turmspiel, rolle/student]
aliases: [Schreibrunde fortsetzen]
status: verworfen
prio: P3
art: Frage
groesse: ""
wo: ""
migration: ""
vertragsbruch: ""
quelle: "pm-sitzung-2026-11-30.md (Review zu B-1245)"
unverifiziert: false
grund: "Entschieden vom Nutzer 2026-11-30: ein App-Absturz zählt wie Abbrechen; das gebaute Verhalten aus B-1245 bleibt, kein Fortsetzen."
ersetzt_durch: []
entgangen_bei: []
nachgeschaut: ""
---

# B-1246 · Turmspiel: Soll eine offene Schreibrunde nach einem App-Absturz fortsetzbar sein?

Seit [B-1245](B-1245-turmspiel-upgrade-ab-vier-woertern-ohne-abbruch.md) zählt jede Runde eines Turms als Versuch, auch
eine, die noch offen ist, weil die App mitten im Schreiben geschlossen wurde oder der Abbruch den Server nicht erreichte
(`WaitsForNewWordAsync` in `TowerGameService.Upgrade.cs`). Ein Neustart am selben Turm wird dann mit
`tower_upgrade_needs_new_word` abgelehnt, sonst wäre Schließen-und-neu ein Gratis-Versuch. Die offene Runde könnte der
Server weiter beantworten, das Spiel kann sie aber nicht wieder aufnehmen: es gibt kein GET der offenen Runde, und die
Schreibmaske ruft immer den Start auf. Das Kind kommt nur mit einem neuen Wort für den Turm wieder heran.

Bewusst nicht in B-1245 gebaut: das Sprint-Ziel hält ohne sie, und ob ein Absturz wie „Abbrechen" zählen soll, ist eine
Entscheidung des Vaters, keine Reparatur. Frage an den Vater: Absturz = Abbrechen (so wie jetzt), oder soll das Spiel die
offene Runde dort fortsetzen, wo sie stand (Endpunkt zum Lesen der offenen Runde, Maske nimmt sie auf)?

## Entscheidung

2026-11-30, Nutzer im Gespräch: **Ein Absturz zählt wie Abbrechen.** Die offene Runde verbraucht den Versuch, der
nächste braucht ein neues Wort für den Turm – so, wie B-1245 es baut. Ein Fortsetzen der offenen Runde wird nicht gebaut.
