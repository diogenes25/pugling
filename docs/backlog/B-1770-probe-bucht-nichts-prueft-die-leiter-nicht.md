---
tags: [typ/story, status/idee, bereich/klassenarbeit]
aliases: [Probe-Test ohne Leiter]
status: idee
prio: P3
art: Aufräumen
groesse: ""
wo: backend
migration: nein
vertragsbruch: nein
quelle: docs/pm-sitzung-2026-12-12-merge.md
unverifiziert: true
grund: ""
ersetzt_durch: []
entgangen_bei: []
wartet_auf: ""
---

# B-1770 · Der Test „Probe bucht nichts“ sieht die Auszeichnungs-Leiter nicht

`ProbeKlausurTests.Probe_Bucht_Nichts_Und_Beruehrt_Keinen_Lernstand` prüft Ledger, `ItemProgress`, `ReviewEvents` und `PositionItemProgress`, aber nicht `LadderAwards` – Spur c entstand vor der Leiter aus [B-221](B-221-level-leiter-fuer-auszeichnungen.md). Ein bloßes `Assert.False(LadderAwards.Any(…))` könnte nie fallen: ein frisches Kind steht überall auf 0. Tragend wird der Fall erst, wenn das Kind vorher auf einer Zählkennzahl mindestens 5 hat (etwa fünf bestandene Tests) und die Probe die Leiter trotzdem leer lässt; rot macht ihn ein Gamification-Aufruf im Abgeben.

## Verlauf

- **2026-12-12** — angelegt im Review des Merges der Nachtläufe a–d ([Protokoll](../pm-sitzung-2026-12-12-merge.md)), nur am Code gelesen.
