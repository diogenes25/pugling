---
tags: [typ/story, status/gegrillt, bereich/klassenarbeit, bereich/auswertung, rolle/supervisor]
aliases: [Probe-Prognose beim Vater]
status: gegrillt
prio: P2
art: Wunsch
groesse: ""
wo: ""
migration: ""
vertragsbruch: ""
quelle: B-249
grund: ""
ersetzt_durch: []
wartet_auf: ""
---

# B-1752 · Der Vater sieht die Prognose der Probeklausuren neben der echten Note

Teil 3 von [B-249](B-249-probeklausur-mit-notenprognose.md). Die Vater-Liste der Klassenarbeiten
(`frontend/src/vater/VaterClassTests.tsx:193`, `PrognoseZelle`) zeigt heute die Prognose-Stufe vom Klausurtag (B-744/B-746).
Daneben sollen die Probeklausuren des Kindes stehen (B-1750), damit der Vater nach der echten Arbeit Prognose und Note
vergleicht.

## User Story

Als *Vater* möchte ich nach der echten Arbeit Prognose und Note nebeneinander sehen, damit ich der Prognose trauen oder sie
ignorieren kann.

## Ist-Stand am Code (2026-12-12, nach B-1750)

- `GET …/class-tests/{id}/probes` liefert dem Vater je Probetag die erste gewertete Runde (Prozent, Prognose-Note,
  `runId`); die Vater-Liste (`VaterClassTests.tsx`, `PrognoseZelle`) liest das noch nicht.
- Die echte Note steht an der Klassenarbeit (`Grade`), die Stufen-Prognose aus B-746 daneben.

## Offene Punkte

1. **Welche Zahl ist „die Prognose“?** B-1750 liefert je Tag die erste Runde. Zur Wahl: die jüngste Tageszeile (nah am
   Termin), das Mittel aller Tage (B-249 Punkt 3, Alternative) oder alle Tage als Verlauf. Produktentscheidung – der
   Nachtlauf hat sie nicht getroffen.
2. Steht die Probe-Prognose neben der Stufen-Prognose (B-746) oder ersetzt sie diese in der Zelle, wenn beide da sind?
3. **Zählt eine nicht abgegebene erste Runde?** Gebaut ist (B-1750, Review 2026-12-12): wer die erste Probe des Tages
   nicht abgibt, hat heute keine Prognose, die offene Runde verfällt am nächsten Tag. Die Alternative wäre, sie beim
   Verfallen zu werten (offene Fragen als falsch) – dann ließe sich eine schlechte Runde nicht durch Liegenlassen tilgen.

## Entscheidungen (2026-12-13, nach Empfehlung, Vater delegiert)

1. **Die Prognose ist die jüngste Tageszeile** (erste gewertete Runde des letzten Probetags vor der Arbeit), dazu klein
   die Zahl der Probetage („aus 3 Proben“). Begründung: sie liegt am nächsten am Stand am Klausurtag; ein Mittel zöge
   frühe, schwache Tage mit, die das Kind längst aufgeholt hat – genau das Lernen, das die Probe zeigen soll.
2. **Die Probe-Note ersetzt in der Zelle die Stufen-Prognose (B-746), wenn es eine gewertete Probe gibt;** ohne Probe
   bleibt die Stufe. Begründung: der Vater will eine Vorhersage mit der Note vergleichen – zwei Vorhersagen in einer
   Zelle machen den Vergleich unscharf, und die Probe ist die gemessene, die Stufe die geschätzte.
3. **Eine nicht abgegebene erste Runde zählt nicht** (bleibt wie gebaut). Begründung: die Probe ist freiwillig und ohne
   Münzen/Malus; würde ein Abbruch als schlecht gewertet, ließe das Kind die Probe eher ganz liegen. Das Tilgen durch
   Liegenlassen trifft nur die Vorhersage für den Vater, nicht Münzen oder Pflicht.

## Akzeptanzkriterien

1. Arbeit mit gewerteten Proben an mehreren Tagen: die Zelle zeigt die Prognose-Note des jüngsten Probetags und „aus N
   Proben“ neben der echten Note.
2. Arbeit ohne gewertete Probe: die Zelle zeigt wie bisher die Stufen-Prognose; keine Sechs, kein Strich als Note.
3. Eine nur begonnene, nicht abgegebene Runde ändert die Zelle nicht.

## Verlauf

- **2026-12-12** — angelegt beim Teilen von B-249 (Nachtlauf Spur c). Nicht geschätzt: Punkt 1 ist eine Entscheidung, die
  B-249 nicht hergibt (Freigabe 9 → anhalten). `wartet_auf: Vater`.
- **2026-12-13** — Vater hat die Fragen delegiert („nach deinen eigenen Empfehlungen“, Nachfrage zum Abschluss von Nachtlauf b, [Protokoll](../pm-sitzung-2026-12-13-b.md)); Entscheidungen oben, `wartet_auf` geräumt → gegrillt.
