---
tags: [typ/story, status/abgenommen, bereich/training, rolle/student]
aliases: []
status: abgenommen
prio: P3
art: Aufräumen
groesse: S
wo: frontend
migration: nein
vertragsbruch: nein
quelle: "Reviews des Friedrich-Sprints im Nachtlauf a 2026-12-09 (🟢, ohne Zählung), docs/pm-sitzung-2026-12-09-a.md"
grund: ""
ersetzt_durch: []
entgangen_bei: []
nachgeschaut: "2026-12-11"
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

## Ist-Stand am Code (geprüft 2026-12-10, Spur c, Stand `dea48efb`)

- Punkt 2 trifft zu – und schärfer als notiert: `setWiederholt(true)` fällt im selben Render wie das Blatt
  (`SohnPractice.tsx:291`), der Hinweis steht also schon **vor** „Weiter“. `lernkarte-leichter.spec.ts:93` prüft ihn nach
  „Weiter“ und wartet damit auf nichts; `sprint-82-rollengang.spec.ts:232` prüft „noch 1“, das vor und nach gleich lautet.
- Punkt 3 trifft zu: im selben Render füllen sich die Toast-Region (`:755`, die Ansage des Blatts) und die Hinweis-Region
  (`:617`, `role="status"`).
- Punkte 1 und 4 sind Backend (`PositionPlayService`, `PositionProgressService`) im Revier der Spur b dieses Laufs →
  abgetrennt nach [B-1671](B-1671-klausurbuendel-je-kind-und-tag-zwischenspeichern.md) und
  [B-1672](B-1672-belohnungspflicht-als-flag-vom-server.md).

## Entscheidungen

1. **Punkt 2:** beide Specs warten nach „Weiter“ darauf, dass das Blatt weg ist (der Satz „Das Wort kommt am Ende der Runde
   noch einmal.“ verschwindet), bevor sie den Zähler prüfen. Begründung: ein Merkmal, das sich beim Wechsel sicher ändert.
   Kosten: eine Zeile je Spec.
2. **Punkt 3:** fällt der erste Hinweis mit einem Blatt zusammen, sagt ihn die Ansage des Blatts mit (angehängt an den
   Toast), und die Hinweis-Region schweigt (`aria-live="off"`); ohne Blatt (Selbsteinschätzung) sagt ihn die Region wie
   bisher. Sichtbar ändert sich nichts. Begründung: eine Ansage statt zwei gleichzeitiger; der Zeitpunkt des sichtbaren
   Hinweises ist in B-1567 nicht entschieden und bleibt. Kosten: ein Zustand mehr.
3. **Punkte 1 und 4 abgetrennt** (Revier Spur b). Kosten: zwei Story-Dateien.

## Akzeptanzkriterien

1. `lernkarte-leichter.spec.ts` und `sprint-82-rollengang.spec.ts` warten nach „Weiter“ auf das Verschwinden des Blatts.
   Absichtserklärung ohne eigenen Test (die Specs selbst sind der Test; rot wäre ein Lauf, der ohne Wartepunkt flackert).
2. Bei der ersten zurückkommenden Karte mit Blatt trägt die Toast-Ansage den Hinweis, die Hinweis-Region steht auf
   `aria-live="off"`. *Rot, wenn:* beide Regionen ansagen oder der Toast den Hinweis nicht trägt.
3. Ohne Blatt sagt die Hinweis-Region den Hinweis (`aria-live` nicht `off`). *Rot, wenn:* der Hinweis stumm bleibt.

## Schätzung

- **Größe S**, `wo: frontend`, keine Migration, kein Vertragsbruch.
- **Testweg:** Vitest `SohnPractice.test.tsx` (AK 2, 3), E2E beider Specs (AK 1).

## Verlauf

- **2026-12-09** — angelegt im Nachtlauf a (Sprint 1, Friedrich-Sprint): 🟢-Hinweise der Reviews, gesammelt und
  zurückgestellt. Protokoll [pm-sitzung-2026-12-09-a.md](../pm-sitzung-2026-12-09-a.md).
- **2026-12-10** — Nachtlauf Spur c ([Protokoll](../pm-sitzung-2026-12-10-c.md)): Punkte 2 und 3 am Code bestätigt,
  1 und 4 nach B-1671/B-1672 abgetrennt; allein gegrillt (Aufräumen), geschätzt S.
- **2026-12-11** — Punkte 2 und 3 gebaut und **abgenommen** im Nachtlauf Spur c, Sprint 2 (Punkte 1 und 4 leben als
  B-1671/B-1672 weiter). AK 1 → die Wartepunkte in `lernkarte-leichter.spec.ts:92` und `sprint-82-rollengang.spec.ts:233`
  (Absichtserklärung, beide Specs passed); AK 2 → `SohnPractice.test.tsx` „Ansage des Blatts“ (Mutanten H1, H2 rot) und „nur
  beim ersten Mal“ (H4 rot); AK 3 → „ohne Blatt“ (H3 rot). Rollengang maschinell: E2E `lernkarte-leichter`,
  `sprint-82-rollengang` passed.
- **2026-12-11** — nachgeschaut im Nachtlauf Spur c ([Protokoll](../pm-sitzung-2026-12-11-c.md)): AK 2 an `SohnPractice.tsx:363-366` + `aria-live="off"` `:644` (Test `SohnPractice.test.tsx:1476-1488`), AK 3 ohne Blatt `polite` (Test `:1502-1513`), Rücksetzen in `startNextRound` `:261`. Kein Befund.
