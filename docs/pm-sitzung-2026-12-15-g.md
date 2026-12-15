---
tags: [typ/protokoll, bereich/pm]
aliases: [Nachtlauf g 2026-12-15]
---

# Nachtlauf g 2026-12-15 (Spur g, Vater/Planer)

Branch `claude/nl-1215-g-vater-9f7a05`, kein Push, kein Merge. Freigabe des Nutzers (Autonomer Modus) 2026-12-15, Entscheidungen nach Empfehlung des Agenten.

## Ergebnis

| Story | Stand | Beleg |
|---|---|---|
| B-4000 Klausurfehler ins Briefing | abgenommen | 1a20741a; Probe 1 von 1 rot |
| B-684 Klausur einscannen | abgenommen | B-3202/B-3203/B-4000 erfüllen Entscheidungen 1–6 |
| B-590 Lehrwerk-Bezug im Vater-Plan | abgenommen (Bezug) | 3ec27508, 566dff18; „schon durchgenommen“ → B-5207 |
| B-4701 Pflicht-Level sichtbar | in-arbeit (Server fertig) | d8d6e94a; Godot → B-5201, Mission → B-5202, Defekt B-5208 |
| B-4200 Münz-Vorhersage | geteilt, nichts gebaut | Teil 2 → B-5206, Teil 1 begründet zurückgestellt |
| B-1443 Bonusbereich in Ansicht als Kind | geteilt, nichts gebaut | B-5203 (gegrillt), B-5204, B-5205 |
| B-1153 | unberührt (Echtdaten) | |

B-1443 war entsperrt (B-1442 abgenommen), wurde aber nur gegrillt und geteilt.

## Zähler (Fünfer-Zähler)

2 gezählte Funde: Backend 🟡 N+1 in `OverviewAsync` (behoben), Frontend 🟡 Doppelung zur Kindseite (Kommentar + Test). Ohne Zählung: 🟢 Trim-Fall, 🟢 Deckel je Art, 🟡 Perioden-Abweichung als Defekt-Story B-5208 abgelegt (keine Änderung an Code/Tests in diesem Sprint). Stand 2 von 5.

## Betroffene Bestandstests / Migrationen

Keine Migration. Vertragsdokument `docs/openapi/v1.json` neu erzeugt. Läufe: ClassTestBriefing+FeedbackBriefing 16/16, TowerLevelDuty 8/8, TowerGame 28/28, Wächter/Vertrag 108/108, Position*/Vertrag 254/254, Vitest Vater-Positionen 109/109.

## Offenes

B-5201 (Handy), B-5202, B-5203 (Migration, zwei Sprints), B-5204, B-5205 (verwerfen?), B-5206, B-5207, B-5208 vor der Godot-Anzeige. Kein Browser-Rollengang gefahren (Ersatz: Integrations- und Render-Tests).

## Retro (nur Vorschlag)

Ein Reviewer-Fund zur Periode (`DutyCadenceOn` vs. `CadenceOn`) zeigt: neue Lesesichten auf die Pflichtlogik sollten die Cadence aus der Engine-Quelle beziehen; Vorschlag: ein Wächter-Test, der `DutyCadenceOn` außerhalb von `PositionProgressService` meldet.
