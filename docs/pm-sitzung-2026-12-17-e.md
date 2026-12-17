---
tags: [typ/protokoll, bereich/pm]
aliases: [Nachtlauf e 2026-12-17]
---

# Nachtlauf e, 2026-12-17: Generator/Aufgabenmuster (Creator)

Freigabe des Nutzers (Autonomer Modus) 2026-12-17, Entscheidung nach Empfehlung des Agenten. Branch `claude/nachtlauf-2026-12-17-e-0daea8`.

## Ergebnis

| Story | Stand | Kern |
| --- | --- | --- |
| [B-5101](backlog/B-5101-generierte-typen-in-positionen-spielbar.md) | abgenommen | Drill in Positionen spielbar; Muster = Atom; Zahlen je Lerntag aus Regeln+Tag+Muster |
| [B-5102](backlog/B-5102-leitner-atom-aufgabenmuster.md) | verworfen (zusammengelegt in B-5101) | keine Migration nötig |
| [B-5103](backlog/B-5103-generator-je-aufgabenmuster.md) | abgenommen | fünf Gleichungs-Muster, Editor-Checkboxen |

## Zähler (Fünfer)

4: Frontend 🟡 (stilles x²=0), Feedback-Tag 🟡, Wege ohne Lerntag 🟡, Index-Reihenfolge 🟡. Ohne Zählung: Seed hasht nur Regeln (🟢, billig). Die Kette endete nicht am Zähler (4 von höchstens 5). Nachgezogen wurde in einem zweiten Anlauf nur die Prüfung der Creator-Stories (siehe unten); gebaut wurde keine weitere.

## Nachgeschaut

- Alle Spielwege lösen Aufgaben über `PositionPlayService.ItemsOfAsync(pos, day)` auf; Sitzung und Versuch tragen ihren `Day` (geprüft in `PositionPracticeController`, `PositionTestsController`).
- Student erreicht `Answer`/`Equation` eines Atoms nirgends vor der Antwort (Reviewer: kein Controller gibt `ContentItem` zurück).

## Retro (nur Vorschlag)

- Aufrufer von `ItemsOfAsync` ohne `day` sind ein Fehlerklasse-Kandidat: ein Wächter, der bei erzeugten Typen jeden Tag-losen Aufruf in Student-Pfaden meldet.
- Längenschutz beim Speichern einer Übung kennt nur „kürzer“; für Typen mit Muster-Atomen müsste auch das Umordnen blockiert werden (Story-Kandidat).

## Offen

Volle Suite und E2E nicht gefahren (Parallellast). Keine Handy-/Echtdaten-Läufe. 
## Nachzug weiterer Creator-Stories (zweiter Anlauf)

Gescannt: `idee`/`gegrillt`/`geschaetzt` mit Katalog-/Creator-Bezug. Nicht gebaut:
- B-1220 (Vater/Datenlauf, ausdrücklich ausgenommen).
- B-642 (XL, neuer Typ; Bestätigung „Mathe wird angenommen“ weiter unbeobachtet; Entscheidung 1 der Story verweist nun auf B-5101, das steht).
- B-600 (L, zwei Sprints): Entscheidung 3 am Code geprüft. `StageOptions` ist nur bei Rechen-Drill-nahen Typen und Vokabeln gesetzt (`QuadraticEquationExerciseType`, `VocabularyExerciseType`); `Grammar`/`Translation` erben die leere Liste. Eine Auswahlstufe braucht Stufenwahl im Manifest *und* in der Sohn-Übungsoberfläche (Spur c). Nicht in dieser Spur bauen; Stufe bleibt `idee`.
- B-3700 (Sohn-Üben-Rückmeldung, Spur c).
Es gab keine Creator-Story ohne Vater, Datenlauf oder fremde Spur. Keine Zählung im Fünfer-Zähler.
