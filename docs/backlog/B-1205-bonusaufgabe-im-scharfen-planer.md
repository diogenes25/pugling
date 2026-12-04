---
tags: [typ/story, status/geschaetzt, bereich/lehrplan, bereich/training, rolle/student, rolle/supervisor]
aliases: [Bonusaufgabe, vorgeschlagenes Bonus-Training]
status: geschaetzt
prio: P1
art: Wunsch
groesse: M
wo: beides
migration: ja
vertragsbruch: nein
quelle: B-738
grund: ""
ersetzt_durch: []
wartet_auf: ""
---

# B-1205 · Der scharfe Planer schlägt eine Bonusaufgabe vor

Dritte Teilstory aus der Teilung von [B-738](B-738-eingriffe-bonus-und-sohn-begruendung.md) (Nachtlauf A, 2026-11-29): B-738 AK 6.

## User Story

Als *Sohn* möchte ich nach der Pflicht ein vorgeschlagenes Bonus-Training mit Begründung sehen, das mir im Rahmen des Bonus-Deckels Münzen
bringt.

## Entscheidungen

Geerbt aus B-738:

1. **Eine Bonusaufgabe ist ein vom Planer vorgeschlagenes Bonus-Training mit Begründung, gedeckelt durch `BonusDailyCoinCap`; Tagesbox und
   Missionen bleiben unverändert** (B-644 Entscheidung 15, stellvertretend, unbestätigt). Schließt aus: Bonus ohne Münzdeckel.

Entscheidungen des Nutzers (Chat 2026-12-03), Antwort auf die Fragen 1–3 aus dem Verlauf vom 2026-12-01:

<!-- markdownlint-disable MD029 -->

2. **Der Planer wählt die schwächste Position des Fachs.**
3. **Höchstens eine Bonusaufgabe je Kind und Tag. Fällt nichts über den Deckel, gibt es keinen Vorschlag.**
4. **Die Bonusaufgabe spielt die Übung der Position; der Fortschritt zählt, es gibt keinen Malus.**

<!-- markdownlint-enable MD029 -->

### Schätz-Annahmen (aus B-738, stellvertretend, unbestätigt)

1. Die Bonusaufgabe ist ein `DailyTask` der Art Bonus mit einer Übung und ohne eigene Münze; das Kind startet sie über den vorhandenen
   `POST extra-training/{exerciseId}/runs`. Die Sperre „erst die Pflicht“ bleibt; ist der Deckel voll, erscheint der Vorschlag nicht mehr.
2. Eine Bonusaufgabe ist nie Pflicht: `DutyCalendar` und die Malus-Abrechnung lesen sie nicht.

## Akzeptanzkriterien

1. Eine Bonusaufgabe bucht nur im Rahmen von `BonusDailyCoinCap`; ist der Deckel voll, wird sie nicht vorgeschlagen. *Rot, wenn* eine
   Bonusaufgabe Münzen außerhalb des Deckels bucht.
2. Eine Bonusaufgabe zählt nicht zur Pflicht und kostet keinen Malus. *Rot, wenn* sie den Tag offen hält.

## Schätzung

**Größe: M**, `migration: ja` (Art der Aufgabe an `DailyTask`), `wo: beides`. Berührt `ExtraTrainingService` und die Sohn-Sicht.

## Verlauf

- **2026-11-29** — angelegt durch Teilung von B-738 (Nachtlauf A), `geschaetzt` mit den geerbten Entscheidungen.
- **2026-12-01** — Nachtlauf: **angehalten, nicht gebaut** (Freigabe 8, „zu früh geschätzt“). Die Entscheidungen sagen, *was* eine
  Bonusaufgabe ist, aber nicht, *welche* Übung der Planer vorschlägt. Nachgesehen in `DailyPlanRules.Compose`
  (`Services/Supervisor/DailyPlanRules.cs`): Positionen über dem Aufgaben-Deckel fallen heute still weg (Warnung „… fielen über den
  Deckel“). B-644 nennt als **Vorschlag** (Abschnitt „Der Planer ist regelbasiert“, Regel 7) „Was über den Deckel hinausgeht oder Kür
  ist, wird Bonusaufgabe“, aber das ist keine nummerierte Entscheidung. Fragen an den Vater:
  1. Woraus wählt der Planer die Bonusaufgabe: die erste Position über dem Deckel, die schwächste Position, oder etwas anderes?
  2. Wie viele Bonusaufgaben gibt es am Tag, und was passiert an einem Tag, an dem nichts über den Deckel fällt (kein Vorschlag oder
     eine Ersatzregel)?
  3. Spielt die Bonusaufgabe die Übung der Position (Fortschritt zählt) oder als freies Bonus-Training ohne Lernstand?
  Dazu fehlen für `geschaetzt` Angriffsplan und Testweg.
- **2026-12-03** — Entscheidung des Nutzers (Chat 2026-12-03, eingetragen beim Merge der Nachtläufe i–l am 2026-12-04): Vorschlagsregel entschieden (Entscheidungen 2–4): schwächste Position des Fachs, höchstens eine je Kind und Tag, kein Vorschlag, wenn nichts über den Deckel fällt; sie spielt die Übung der Position, der Fortschritt zählt, kein Malus. `wartet_auf` geleert. Die Stufe bleibt `geschaetzt`; für `geschaetzt` fehlen weiterhin Angriffsplan und Testweg. Schätz-Annahme 1 (Start über `extra-training`) ist gegen Entscheidung 4 (Fortschritt der Position zählt) neu zu prüfen.
