---
tags: [typ/story, status/abgenommen, bereich/frontend, rolle/supervisor]
aliases: [Stufe im Bearbeiten wählen]
status: abgenommen
prio: P3
art: Wunsch
groesse: S
wo: frontend
migration: nein
vertragsbruch: nein
quelle: docs/backlog/B-882-stufe-im-positions-bearbeiten.md (Entscheidung 4)
grund: ""
ersetzt_durch: []
wartet_auf: ""
---

# B-3201 · Die Stufe einer Position im Bearbeiten-Formular wählen

Der Server nimmt `UpdatePositionDto.currentBuildLevel` (mit `build_level_in_play`); das Bearbeiten-Formular hat kein Feld dafür. Das Feld
`StartLevelField` gibt es für „Neue Position“; im Bearbeiten fehlt die Unit der Übung (`PositionResponse` trägt sie nicht) – entweder nachladen
(`searchExercises` über die Unit der Übung) oder `seriesUnitId` in den Vertrag. Nur Stufen des Wegs, kein „ohne Aufbau-Weg“ (B-882 Entscheidung 3);
gesendet wird nur eine **geänderte** Stufe.

## Verlauf

- **2026-12-14** — angelegt (Nachtlauf 2/C) als Teil aus B-882.
- **2026-12-14** — Nachtlauf 3/B: Freigabe des Nutzers (Autonomer Modus) 2026-12-14, Entscheidung nach Empfehlung des Agenten. Gebaut: `StufeAendernField` im Bearbeiten-Formular einer gestuften Position (Unit über `getExercise` nachgeladen, ohne „ohne Aufbau-Weg“), gesendet wird nur eine geänderte Stufe (`geaenderteStufe`). Rote Probe (Echo gesendet): 2 von 4 Fällen fallen (erwartet kein `currentBuildLevel`, gemessen vorhanden). Rollengang nicht im Browser; bleibt `in-arbeit` bis dahin.

- 2026-12-15 Rollengang (Browser, Wegwerf-DB, Port 55000/55001): Feld Start-Stufe im Bearbeiten-Formular (ohne ‚ohne Aufbau-Weg‘), Stufe 2 gespeichert, Zeile zeigt ‚Stufe 2 von 3‘. Abgenommen. Freigabe des Nutzers (Autonomer Modus) 2026-12-14, Entscheidung nach Empfehlung des Agenten.
