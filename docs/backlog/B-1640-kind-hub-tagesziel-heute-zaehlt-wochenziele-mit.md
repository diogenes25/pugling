---
tags: [typ/story, status/idee, bereich/supervisor, rolle/supervisor]
aliases: []
status: idee
prio: P2
art: Defekt
groesse: ""
wo: beides
migration: ""
vertragsbruch: ""
quelle: docs/pm-sitzung-2026-12-10.md
grund: ""
ersetzt_durch: []
wartet_auf: ""
---

# B-1640 · Kind-Hub: „Tagesziel heute“ zählt die Wochenziele mit

## User Story

Als Vater will ich im Kind-Hub dieselbe Aufteilung „heute / Woche“ sehen wie auf meiner Startseite und beim Sohn,
damit ich nicht zwei verschiedene Zahlen für denselben Tag lese.

**Fund aus dem Review von B-1636** (am Code): `VaterKindUebersicht.tsx:62-63` beschriftet `duty.goalsTotalToday` aus
`at-a-glance` als „Tagesziel heute“. Die Zahl kommt aus `ChildrenGlanceService` → `GlanceDayAsync` → `DayGoalsAsync`
und zählt die Wochenziele mit – derselbe Fehler, den B-1636 auf der Startseite behebt, eine Seite weiter. Bei Friedrich
stünde dort wieder 15, während die Startseite „heute 0/11 · Woche 0/4“ zeigt.

Möglicher Weg: `PlanDayGoals` zählt in derselben Schleife getrennt nach `IsDailyDuty(cadence)`, `GlanceDuty` bekommt
die Teile additiv (wie `ChildDay` in B-1636); mindestens die Beschriftung darf nicht mehr „Tagesziel“ heißen.

## Verlauf

- **2026-12-10** — angelegt (Review B-1636, Sprint 204). Nicht in B-1636: die Story nannte die Startseite und die
  Sohn-Startseite; der Blick braucht ein eigenes Vertragsfeld in `GlanceDuty`.
