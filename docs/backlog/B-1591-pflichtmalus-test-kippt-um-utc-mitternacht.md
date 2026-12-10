---
tags: [typ/story, status/idee, bereich/test]
aliases: [Malus-Test kippt um UTC-Mitternacht]
status: idee
prio: P3
art: Defekt
groesse: S
wo: backend
migration: nein
vertragsbruch: nein
quelle: docs/pm-sitzung-2026-12-09-c.md
grund: ""
ersetzt_durch: []
entgangen_bei: []
wartet_auf: ""
---

# B-1591 · `PflichtMalusTests` kippt, wenn der Test über UTC-Mitternacht läuft

Gesehen in der vollen Suite im Nachtlauf c am 2026-12-10, Lauf von 23:41 bis 00:03 UTC. Diese Arbeit hat den Test nicht berührt.

## Ist-Stand am Code

- `GerissenePflicht_ZiehtMuenzMalusAb_ErlaubtSchuld_UndIstIdempotent` (`backend/Pugling.Api.Tests/PflichtMalusTests.cs`) legt den
  Plan auf `heute − 2` (UTC) an. Gleich danach rechnet der Kind-Login die geschlossenen Tage ab.
- Lief der Test kurz vor Mitternacht UTC, schloss beim Login ein dritter Tag: erwartet `-40`, gemessen `-90` (60 − 3 × 50).
  Allein wiederholt war er grün (23/23).

## Akzeptanzkriterium (Entwurf)

Der Test hängt nicht vom Zeitpunkt des Laufs ab, zum Beispiel weil „heute“ fest steht oder eine Uhr eingesetzt wird.
*Rot, wenn* der Test mit einer Uhr auf 23:59:59 UTC einen dritten Malus bucht.

## Verlauf

- **2026-12-10** — angelegt im Nachtlauf c (Fund in der vollen Suite, nicht im Increment).
