---
tags: [typ/story, status/abgenommen, bereich/planer, rolle/student]
aliases: [Vorab-Übung als Planer-Aufgabe]
status: abgenommen
prio: P2
art: Wunsch
groesse: S
wo: beides
migration: nein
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
- **2026-12-14** — Nachtlauf 3/B: nachgeprüft am Code, **nicht gebaut**. Entscheidung 3 verlangt den Start über `extra-training/{exerciseId}/runs`; dieser Weg ist gesperrt, bis die Tagesziele erfüllt sind, und zahlt – das widerspricht B-2302 Entscheidung 1 (Aufwärmen ohne Münzen). Ein Eintrag in der Warteschlange ohne spielbaren Weg wäre ein toter Knopf. Vormerkung und Warteschlangen-Eintrag werden erst mit dem Lauf-Weg aus [B-3200](B-3200-aufwaermlauf-ohne-muenzen.md) gebaut. Vorab geklärt (Entscheidung 5): die Vormerkung `PrepReminder` muss nicht auf den Plan kopiert werden – die Warteschlange liest die Vormerkung des Tages direkt, gelesen nur bei scharfem Planer; das spart Spalten am `DailyPlan` und eine zweite Migration. `wartet_auf: B-3200`.
- **2026-12-15** — Nachtlauf Runde 4/B: B-3200 liefert jetzt den Lauf-Weg (`warm-up/{id}/runs`, ohne Münzen). Entscheidung 3 gilt damit nicht mehr als `extra-training/…/runs`, sondern über `warm-up`. Nicht gebaut (Lauf endete vorher); Warteschlangen-Eintrag + `PrepReminder` bleiben offen.

## Entscheidungen (Spur B, Runde 4, Autonomer Modus – ändern 2–4)

5. **Keine Tabelle `PrepReminder`, keine Migration: der Morgen liest die Vorschau für heute.** Die Vormerkung hätte nur abgeleitete Daten kopiert (Stundenplan, offene Hausaufgabe, erste Übung der Unit), die Tagesvorschau („liest nichts, bucht nichts“) zum Schreiber gemacht und sich mit der Wirklichkeit auseinanderentwickeln können (Hausaufgabe inzwischen abgegeben). Stattdessen: `GET …/day-preview?today=true` liest dieselbe Logik für den heutigen Wochentag; der Aufwärmlauf (`warm-up/{id}/runs|check`) akzeptiert die Vorab-Übung von morgen **oder** von heute. Kosten: der Morgen zeigt, was jetzt gilt, nicht was gestern gezeigt wurde; kein „Vorschlag am Plan“ in der Aufgabenliste des Vaters (Entscheidung 1 bleibt: keine `DailyTask`).
6. **Eigene Karte „Heute zum Aufwärmen“ auf der Startseite statt Eintrag in der Planer-Warteschlange.** Die Warteschlange gehört dem Planer (eingefroren um 6 Uhr); die Karte steht neben der Morgen-Karte und nennt nur Fächer mit Vorab-Übung. Entscheidung 4 (nur im scharfen Planer) entfällt: die Morgen-Karte und der Aufwärmlauf sind auch nicht daran gebunden.

## Verlauf (Fortsetzung)

- **2026-12-15** — Spur B, Runde 4: Freigabe des Nutzers (Autonomer Modus) 2026-12-14, Entscheidung nach Empfehlung des Agenten (Entscheidungen 5–6). Gebaut: `DayPreviewService.TodayAsync`, Query `today`, `WarmUpService` akzeptiert heute oder morgen, Frontend `HeuteAufwaermen`, Hinweistext „…für die Schule“. Test `Am_Schultag_Selbst_Bleibt_Die_Vorab_Uebung_Spielbar`; rote Probe (Aufwärmlauf nur morgen) → 1 von 8 fällt (erwartet ≥1, gemessen 1). Frontend: 2 Vitest-Fälle, Probe (Filter auf Vorab-Übung entfernt) → 2 von 5 fallen. Tore `ConventionGuard`/`SchemaGuard`/`ProblemTextGuard` + DayPreview 73/73 grün. Rollengang im Browser (Wegwerf-DB, Ports 55100/55101): Kind mit heutiger Stunde und offener Hausaufgabe sieht „Heute zum Aufwärmen“, der Link startet den Lauf, „1 / 1 richtig“, 0 Münzen. **abgenommen.** Nicht gedeckt: `today` ignorieren fällt nur über den Datumscheck im Test (nicht einzeln geprobt).

- 2026-12-15 gebaut mit B-1448 (Commit 15174121); Rollengang im Browser und Migrationsprobe an einer Kopie stehen noch aus – darum **nicht** abgenommen.
- 2026-12-15 Rollengang grün (siehe B-1448), Migration geprobt. Abgenommen.
- **2026-12-15** — Merge Runde 4: zwei Fassungen trafen sich (Spur A: Tabelle `PrepReminder` + Warteschlangen-Eintrag `prep`; Spur B: `?today=true` + Karte „Heute zum Aufwärmen“, keine Tabelle). Beide bleiben, der Lauf-Weg `warm-up/{id}` ist der von Spur B (Spur As doppelte Routen entfernt). Folge: zwei Einstiege für dieselbe Übung am Schultag – bei der Abnahme entscheiden, welcher bleibt.
