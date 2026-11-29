---
tags: [typ/story, status/geschaetzt, bereich/lehrplan, bereich/training, bereich/auswertung, rolle/student]
aliases: [Begründung in der Sohn-App, eigene Kurve]
status: geschaetzt
prio: P1
art: Wunsch
groesse: M
wo: beides
migration: nein
vertragsbruch: nein
quelle: B-738
grund: ""
ersetzt_durch: []
---

# B-1206 · Der Sohn liest die Begründung an der Aufgabe und seine eigene Kurve

Vierte Teilstory aus der Teilung von [B-738](B-738-eingriffe-bonus-und-sohn-begruendung.md) (Nachtlauf A, 2026-11-29): B-738 AK 7.

## User Story

Als *Sohn* möchte ich zu jeder Aufgabe lesen, warum sie heute dran ist, und meine eigene Entwicklung als Kurve sehen, ohne die
Fehlerstatistik oder den Bruder zu sehen.

## Entscheidungen (geerbt)

1. **Die Sohn-App ist bewusst schmaler: die eigene Kurve und die Begründung an der Aufgabe; keine Fehlerstatistik, kein Vergleich mit dem
   Bruder** (B-644 Entscheidung 13, Vater).

### Schätz-Annahmen (aus B-738, stellvertretend, unbestätigt)

1. Die Kurve zeigt die gefestigten Wörter je Tag aus der Auswertung des Kindes (B-733). `GET student/children/{childId}/progress-curve`
   liefert nur Tag und Zahl; die Eigentumsprüfung trennt die Kinder.
2. Die Begründung kommt additiv in den Tagesplan der Sohn-Sicht: ein Textfeld, kein Zahlenwert.

## Akzeptanzkriterien

1. Die Sohn-App zeigt an jeder Aufgabe die Begründung und eine Kurve der eigenen gefestigten Wörter; sie zeigt weder Fehlerarten noch Zahlen
   des Bruders. *Rot, wenn* ein Student-Endpunkt Fehlerarten oder Zahlen eines anderen Kindes liefert (Eigentumsprüfung, Reflexionsprüfung
   nach `Actions_Geben_Nur_Vertragstypen_Zurueck`).

## Schätzung

**Größe: M**, `migration: nein`, `wo: beides` (ein Student-Lese-Endpunkt, ein additives Feld in der Sohn-Sicht, Sohn-App).

## Verlauf

- **2026-11-29** — angelegt durch Teilung von B-738 (Nachtlauf A), `geschaetzt` mit den geerbten Entscheidungen.
