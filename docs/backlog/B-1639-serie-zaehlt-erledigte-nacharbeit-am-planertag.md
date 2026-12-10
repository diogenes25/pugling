---
tags: [typ/story, status/idee, bereich/training, rolle/student]
aliases: []
status: idee
prio: P3
art: Defekt
groesse: ""
wo: backend
migration: ""
vertragsbruch: ""
quelle: docs/pm-sitzung-2026-12-10.md
grund: ""
ersetzt_durch: []
wartet_auf: ""
---

# B-1639 · Serie zählt eine erledigte Nacharbeit am Planertag womöglich als offene Pflicht

## User Story

Als Sohn will ich, dass meine Serie dieselben Tage als geschafft zählt, die mir die Tagessicht als geschafft zeigt.

**Fund aus dem Review von B-1635** (am Code, nicht an Daten beobachtet): `PositionProgressService.DutyStateAsync`
(Serie und Zeitleiste) filtert die Positionen **nicht** mit `InDayView`, `ComputeDayAsync` und `DayGoalsAsync` tun es.
Der Unterschied zeigt sich nur, wenn ein Planertag (`EnforcedDuty`) eine Nacharbeit „bis erledigt“ nennt, die schon
vor diesem Tag fertig war: Die Tagessicht lässt sie weg, die Serie fragt nach ihrem Ziel. Ob die Serie dann reißt,
hängt davon ab, was `IsGoalMetInAsync` für die fertige Nacharbeit an diesem Tag sagt – erst reproduzieren.

Beleg-Szenario: `SchlankeTagesrechnungTests` baut genau diesen Fall (Kalender 3, Planertag 05.03. mit der am 04.03.
erledigten Nacharbeit); ein Fall `ChildStreakAsync` gegen die Tagessicht an diesem Tag würde es zeigen.

## Verlauf

- **2026-12-10** — angelegt (Review B-1635, Sprint 204). Nicht in B-1635 behoben: die Serie war nicht Gegenstand der
  Story, und ein Planer mit Planertagen läuft in der echten DB noch nicht.
