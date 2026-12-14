---
tags: [typ/story, status/gegrillt, bereich/planer, rolle/student]
aliases: [Vorab-Übung als Planer-Aufgabe]
status: gegrillt
prio: P2
art: Wunsch
groesse: S
wo: backend
migration: ja
vertragsbruch: nein
quelle: docs/backlog/B-1448-hausaufgaben-check-vor-schulbeginn.md (Teilung Nachtlauf C 2026-12-14)
grund: ""
ersetzt_durch: []
wartet_auf: ""
---

# B-2301 · Vorab-Übung als Aufgabe des Tagesplaners

Rest von [B-1448](B-1448-hausaufgaben-check-vor-schulbeginn.md) (Entscheidungen 2–4): Beim Öffnen der App am Vortag wird
die Vorab-Übung aus [B-2300](B-2300-vorab-uebung-in-der-tagesvorschau.md) als Aufgabe **des Tages von morgen** vorgemerkt, ohne
eigenen Malus. Problem: der Plan von morgen entsteht erst um 6 Uhr (`DailyPlanner.ComposeTodayAsync`) und ist danach eingefroren –
es braucht eine Vormerkung (neue Tabelle, Migration), die der Planer beim Zusammenstellen liest.

Gehört in den Planer-Kern (Nachtlauf-Spur Planer), darum hier nur als `idee` abgelegt, nicht gebaut.

## Entscheidungen

1. **Die Vorab-Übung ist ein Vorschlag am Plan, keine `DailyTask`.** Begründung: eine Aufgabe ohne Malus bräuchte eine Art-Spalte und einen Filter in allen Lesern von `DailyTasks` (Abrechnung, Serie, Stichtag, …); der Bonus-Vorschlag aus B-1205 trägt denselben Gedanken als Spalten am `DailyPlan` (Migration `DailyPlanBonus`). Kosten: sie erscheint in der Warteschlange des Kindes, nicht in der Aufgabenliste des Vaters.
2. **Vormerkung = eigene Tabelle `PrepReminder` (ChildId, Day = der Tag, für den vorgemerkt ist, ExerciseId, HomeworkId, eindeutig je Kind/Tag/Übung).** Sie entsteht beim Öffnen der Tagesvorschau am Vortag (B-2300, B-1448 E2) und ist idempotent. Der Planer liest sie um 6 Uhr beim Zusammenstellen und kopiert sie auf den Plan; danach ist der Plan eingefroren wie bisher.
3. **Start über `extra-training/{exerciseId}/runs`** (die Übung muss keine Position sein), im Bonus-Deckel. Ist die Hausaufgabe bis dahin erledigt, entfällt der Eintrag beim Lesen.
4. **Nur im scharfen Planer sichtbar** (wie der Bonus).

## Verlauf

- **2026-12-14** — angelegt (Nachtlauf C, Teilung von B-1448).
- **2026-12-14** — Nachtlauf 2/B ([Protokoll](../pm-sitzung-2026-12-14-b2.md)), Freigabe des Nutzers (Autonomer Modus) 2026-12-14, Entscheidung nach Empfehlung des Agenten: gegrillt (Entscheidungen 1–4), nicht gebaut: braucht eine zweite Tabelle plus Lese-Seam im Planer und das Kind-UI auf einmal; erst nach der Abnahme von B-1205, dessen Vorschlags-Muster sie wiederverwendet. Änderung gegenüber der Teilung vom 2026-12-14: aus „Aufgabe des Planers“ (B-1448 E4) wurde „Vorschlag am Plan“, mit Begründung in Entscheidung 1.
