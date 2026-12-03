---
tags: [typ/story, status/idee, bereich/frontend, bereich/test]
aliases: [E2E-Specs zählen den Tag in UTC]
status: idee
prio: P3
art: Defekt
groesse: S
wo: frontend
migration: nein
vertragsbruch: nein
quelle: docs/pm-sitzung-2026-12-03-g.md
grund: ""
ersetzt_durch: []
entgangen_bei: [B-730]
wartet_auf: ""
---

# B-1470 · E2E-Specs zählen „heute“ in UTC und scheitern zwischen 0 und 1 Uhr deutscher Zeit

Seit B-730 rechnet der Server den Lerntag in deutscher Zeit. Mehrere Specs leiten ihre Erwartung aber aus dem UTC-Kalender ab
(`new Date(...).toISOString().slice(0, 10)`, `getUTCDay`). In der Stunde nach deutscher Mitternacht (im Winter 0–1 Uhr) liegen
beide Tage auseinander, und die Specs scheitern, obwohl das Produkt richtig rechnet.

Gemessen im Nachtlauf g am 2026-12-03 (voller E2E-Lauf 3, Start gegen 0:10 Uhr deutscher Zeit, Branch
`claude/nachtlauf-2026-12-03-g-652615`):

- `assistent-klassenarbeit.spec.ts:87` und `:126`: `iso(1)` liefert den UTC-Morgen, die Seite erwartet „Frühestens am
  04.12.2026“ – das Feld nennt den deutschen Morgen.
- `erfolge-woche-frist.spec.ts:33`: `erwarteteWochenfrist` zählt den UTC-Wochentag; erwartet „noch 5 Tage inkl. heute“,
  die Seite zeigt richtig „noch 4 Tage“. Derselbe Fall schon in Lauf 2 (kurz vor Mitternacht).

Beide Specs liefen in den Läufen 1 und 2 vor dem Fenster grün.

## Idee

Die Specs rechnen „heute“ über `heuteImLerntag()` aus `src/lib/datum.ts` (dieselbe Zone wie der Server) statt über UTC.
Weitere Kandidaten, nach UTC-Rechnung gegrept und noch nicht einzeln geprüft: `auswertung-verlauf`, `klassenarbeit-countdown`,
`klassenarbeit-stoff-dicht`, `klassenarbeit-vorbereitung`. Eine rote Probe bekommt man, indem man die Zeitzone des
Browser-Kontexts oder die Uhr der Spec in das Fenster legt, statt um Mitternacht zu warten.

## Offene Punkte

## Verlauf

- **2026-12-03** — angelegt im Nachtlauf g ([Protokoll](../pm-sitzung-2026-12-03-g.md)), aus E2E-Lauf 3.
