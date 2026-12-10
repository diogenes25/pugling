---
tags: [typ/story, status/idee, bereich/training, rolle/student]
aliases: []
status: idee
prio: P3
art: Aufräumen
groesse: ""
wo: "beides"
migration: ""
vertragsbruch: ""
quelle: "Reviews des Friedrich-Sprints im Nachtlauf a 2026-12-09 (🟢, ohne Zählung), docs/pm-sitzung-2026-12-09-a.md"
unverifiziert: true
grund: ""
ersetzt_durch: []
entgangen_bei: []
wartet_auf: ""
---

# B-1570 · Friedrich-Sprint: Restpunkte aus den Reviews von B-1562, B-1563 und B-1567

Hinweise ohne Zählung (🟢) aus `pugling-reviewer` und `frontend-reviewer` vom 2026-12-09, gesammelt statt einzeln. Die
billigen sind im Lauf behoben (Live-Region `sr-only`, Testfall „falsch ohne Wiederholung“, verrutschter JSDoc in
`e2e/helpers.ts`, Doku von `ChildDayRollup.Positions`). Offen:

1. **Kosten der Klausur-Abfrage.** `PositionPlayService.NewContentFirstAsync` läuft in `DueItemIndicesAsync` je Position mit
   wirksamer Kappe und stellt dabei je 2–3 Abfragen (`ClassTestBundlesInWindowAsync`); das läuft in jedem
   `ComputeChildDayAsync` (Truhe, Bonus, Heute, Queue). Vorschlag: Bündel je (Kind, Tag) im Request zwischenspeichern.
2. **E2E ohne Wartepunkt.** `frontend/e2e/sprint-82-rollengang.spec.ts:232` und `frontend/e2e/lernkarte-leichter.spec.ts:94`
   prüfen nach „Weiter“ einen Zähler, der vor und nach dem Kartenwechsel gleich lautet („noch N“ sinkt bei einer
   zurückkommenden Karte nicht) – die Zusicherung wartet nicht mehr auf den Wechsel. Vorschlag: vorher auf ein Merkmal der
   neuen Karte warten.
3. **Zwei Ansagen zugleich.** Bei der ersten zurückkommenden Karte füllen sich im selben Render die Blatt-Ansage und der
   Hinweis (`SohnPractice.tsx`, zwei `polite`-Regionen); Screenreader verlieren gelegentlich eine.
4. **Regel doppelt.** `frontend/src/sohn/NochEinmal.tsx` (`zaehltZurSperre`) bildet `PositionProgressService.RewardObligations`
   nach. Ein Flag je Position vom Server (etwa `PositionStatus.countsForReward`) hielte sie an einer Stelle.

## Verlauf

- **2026-12-09** — angelegt im Nachtlauf a (Sprint 1, Friedrich-Sprint): 🟢-Hinweise der Reviews, gesammelt und
  zurückgestellt. Protokoll [pm-sitzung-2026-12-09-a.md](../pm-sitzung-2026-12-09-a.md).
