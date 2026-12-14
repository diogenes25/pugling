---
tags: [typ/story, status/verworfen, bereich/training, rolle/student]
aliases: []
status: verworfen
prio: P3
art: Defekt
groesse: ""
wo: backend
migration: nein
vertragsbruch: nein
quelle: docs/pm-sitzung-2026-12-10.md
grund: "entschieden 2026-12-14: die Serie zählt den Planertag mit erledigter Nacharbeit (Variante 1), bleibt wie gebaut"
ersetzt_durch: []
wartet_auf: ""
---

# B-1639 · Serie zählt eine erledigte Nacharbeit am Planertag als geschafften Tag, die Tagessicht zeigt ihn leer

## User Story

Als Sohn will ich, dass meine Serie dieselben Tage als geschafft zählt, die mir die Tagessicht als geschafft zeigt.

**Fund aus dem Review von B-1635** (am Code, nicht an Daten beobachtet): `PositionProgressService.DutyStateAsync`
(Serie und Zeitleiste) filtert die Positionen **nicht** mit `InDayView`, `ComputeDayAsync` und `DayGoalsAsync` tun es.
Der Unterschied zeigt sich nur, wenn ein Planertag (`EnforcedDuty`) eine Nacharbeit „bis erledigt“ nennt, die schon
vor diesem Tag fertig war: Die Tagessicht lässt sie weg, die Serie fragt nach ihrem Ziel.

## Ist-Stand am Code (geprüft 2026-12-10, Spur b)

- **Gemessen** (Wegwerf-Probe, nicht eingecheckt): ein Kind, ein Plan ab 01.03., eine Nacharbeit „bis erledigt“ mit
  `CompletedOn` 04.03., ein erzwungener Planertag 05.03. mit genau dieser Aufgabe. `ComputeDayAsync(05.03.)`: 0 Ziele,
  `DutyDone = false`. `ChildStreakAsync(05.03.)` = **2**, `ChildStreakAsync(04.03.)` = 1 – die Serie zählt den Tag, den
  die Tagessicht leer zeigt.
- Ursache: am Planertag fragt `CadenceOn` → `TaskCadence` nur „steht eine Aufgabe da?“; für die fertige Nacharbeit
  liefert `IsGoalMetInAsync` → `RemediationDayMetAsync` „erfüllt“ (`CompletedOn <= day`). Der Tag hat damit eine
  erfüllte Pflicht.
- **Echter Weg:** der Planer plant nur heute (`DailyPlanner.ComposeTodayAsync`) und nimmt nur Positionen mit Pflicht
  (`IsObligationOn` → `HasDutyOn`) – eine vorher fertige Nacharbeit kommt so nicht auf den Tag. Erreichbar ist die Form
  nur über ein **nachträglich zurückdatiertes** `CompletedOn`: `StampFinishedRemediationAsync` setzt es auf den Tag der
  letzten erledigten Aufgabe, wenn der Vater eine Nacharbeit, deren Aufgaben schon fertig waren, auf „bis erledigt“
  stellt, nachdem der Planer sie heute als Aufgabe eingeplant hat. Selten, und zugunsten des Sohns.

## Warum die Story anhält

Ein `InDayView`-Filter in `DutyStateAsync` allein macht den Tag nicht „übersprungen“, sondern **gerissen**: der Plan hat
dann keine Pflicht, `IsCompleteDay` sieht keinen erfüllten Pflicht-Plan, und `ChildStreakAsync` bricht ab
(`DayOwesDuty` ist wahr, die Aufgabe steht ja da). Drei Antworten sind möglich, jede für den Sohn sichtbar:

1. **Zählt** (heute): der Tag trägt die Serie, obwohl die Tagessicht nichts zeigt.
2. **Übersprungen** wie ein Planertag ohne Aufgabe (B-644 Entscheidung 19): weder gezählt noch gerissen – braucht, dass
   `DayOwesDuty` bzw. die Serie einen Tag ohne verbliebene Aufgabe wie einen Tag ohne Plan behandelt (Serie, Zeitleiste
   und Missionen über `CompleteChildDaysAsync`).
3. **Reißt** (bloßer Filter).

Das ist eine Entscheidung über die Serie, keine Reparatur (pm-loop Step 5: „change the behaviour or document“ ist eine
Entscheidung, wenn eine Rolle es sieht). Vorschlag des Laufs ohne Entscheidungsrecht: 2.

## Entscheidungen

1. **Die Serie zählt den Tag (Variante 1, heutiges Verhalten).** Begründung: erreichbar nur über ein zurückdatiertes `CompletedOn`,
   selten, und zugunsten des Sohns; Variante 2 (übersprungen) müsste `DayOwesDuty`, `CompleteChildDaysAsync` und die
   Missions-Serie (`MetricsService`) gleichziehen – drei Leser für eine Form, die der echte Weg nicht erzeugt. Variante 3 (reißt)
   bestrafte den Sohn für eine Nacharbeit, die er erledigt hat. Kosten: Tagessicht (0 Ziele) und Serie (zählt) sagen für diesen
   einen Fall Verschiedenes; ein Kommentar an `DutyStateAsync` hält es fest.

## Verlauf

- **2026-12-10** — angelegt (Review B-1635, Sprint 204). Nicht in B-1635 behoben: die Serie war nicht Gegenstand der
  Story, und ein Planer mit Planertagen läuft in der echten DB noch nicht.
- **2026-12-10** — Spur b ([Protokoll](../pm-sitzung-2026-12-10-b.md)): am Code nachgestellt (Serie 2 statt 1, Tagessicht
  0 Ziele), echten Weg benannt; angehalten mit `wartet_auf`, weil die Reparatur die Serien-Regel entscheidet.
- **2026-12-14** — Entscheidung Variante 1, nichts umzubauen; Kommentar an `PositionProgressService.DutyStateAsync` → `verworfen`. Freigabe des Nutzers (Autonomer Modus) 2026-12-14, Entscheidung nach Empfehlung des Agenten (Nachtlauf b, [Protokoll](../pm-sitzung-2026-12-14-b.md)).
