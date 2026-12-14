---
tags: [typ/story, status/abgenommen, bereich/lehrplan, bereich/training, rolle/student, rolle/supervisor]
aliases: [Bonusaufgabe, vorgeschlagenes Bonus-Training]
status: abgenommen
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

## Entscheidungen des Nachtlaufs 2/B (2026-12-14)

Auflösung des Widerspruchs zwischen Entscheidung 1 (Deckel, stellvertretend, unbestätigt) und 4 (Fortschritt zählt, vom Vater bestätigt) nach Empfehlung des Agenten:

5. **Entscheidung 4 gewinnt, Entscheidung 1 entfällt.** Die Bonusaufgabe ist ein Vorschlag, die Runde läuft im normalen Üben der Position (Fortschritt zählt, normale Münzen wie überall seit B-657), ohne Bonus-Deckel. Begründung: kein vorhandener Weg erfüllt beide; ein dritter Weg (Bonus-Runde nach der Mischwiederholung) wäre M–L mit neuer Route und Tabelle. Kosten: die Münzen der Runde stehen außerhalb von `BonusDailyCoinCap`, wie jedes normale Üben.
6. **Der Vorschlag ist keine `DailyTask`,** sondern drei Spalten am `DailyPlan` (`BonusPositionId`, `BonusExerciseTitle`, `BonusReason`, Migration `DailyPlanBonus`). Begründung: so liest keiner der rund zwanzig Leser von `DailyTasks` (Abrechnung, Serie, Stichtag …) sie als Pflicht; AK 2 gilt damit baulich. Schätz-Annahmen 1 und 2 sind ersetzt.
7. **Auswahl:** unter den Positionen, die der Aufgaben-Deckel abgeschnitten hat (und die der Auffüllschritt nicht zurückholte), die des Fachs mit dem höchsten Anteil falscher Antworten der letzten 28 Tage; sonst gilt die Rangfolge des Planers. Der Planer kennt Schwäche nur je Fach, nicht je Position. Eine Position ohne Antworten hat Schwäche 0, bleibt aber wählbar; eine Position ohne etwas zu spielen (nichts fällig, nichts neu, nichts eingeführt) nicht. Zwei Fächer über dem Deckel: das schwächere. Fällt nichts über den Deckel, gibt es keinen Vorschlag (Entscheidung 3).
8. **Sichtbarkeit:** nur bei scharfem Planer. Der Sohn sieht den Eintrag in „Heute“ erst, wenn keine Pflicht-Zeile offen ist, und nicht mehr, sobald er heute auf der Position geantwortet hat (eine Runde). Der Vater liest die Zeile am Tagesplan. Hat die Position schon eine Karten- oder Pflicht-Zeile, entfällt der Eintrag.

## Abnahme

- Tests: `TagesplanerRegelnTests.Bonus_ist_die_schwaechste…` (Auswahl, Fallback auf Rang, null ohne Deckelschnitt), `KindQueueTests` (nach der Pflicht, nach gespielter Runde weg, Schattenplan wirkt nicht), vitest `Warteschlange` und `Tagesplaene`. Rote Probe: erwartet 0 Bonus-Einträge bei offener Pflicht und 1 danach; nach der gespielten Runde erwartet 0.
- Migration `20261214074457_DailyPlanBonus` (drei nullable Spalten), an einer Kopie von `pugling.db.bak-auto-20261214-081947` geprobt.
- Review (`pugling-reviewer`): kein 🔴; 🟡 Bonus ohne Verbrauch (behoben: verschwindet nach der Runde), 🟡 doppeltes „freiwillig“ (behoben: Grundtext ohne den Zusatz), 🟡 „offene Pflicht“ = Pflicht-Zeilen der Warteschlange und 🟡 „ohne Deckelschnitt kein Bonus“ (beides gewollt und hier dokumentiert).
- Rollengang: kein Browser; Ersatz = Integrationstests und vitest. Nicht am Gerät gesehen.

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
- **2026-12-06** — Nachtlauf c ([Protokoll](../pm-sitzung-2026-12-06-c.md)): **angehalten, nicht gebaut.** Auftrag war, zuerst
  Schätz-Annahme 1 gegen Entscheidung 4 zu prüfen und Angriffsplan und Testweg zu ergänzen. Ergebnis am Code (Basis `5928de71`):
  - **Schätz-Annahme 1 ist widerlegt.** Das Bonus-Training schreibt keinen Positions-Fortschritt: `ExtraTrainingService` ruft weder
    `ApplyReview` noch `ItemProgressService` auf, `SubmitAsync` bucht nur `ExtraTrainingRun` und `ExtraTrainingCoins`
    (`backend/Pugling.Api/Services/Student/ExtraTrainingService.cs:143-239`). Eine Nicht-Vokabel-Übung, die eine Position eines Plans
    des Kindes ist, steht gar nicht im Pool (`ExtraTrainingService.cs:361`, `knownFromPath`); der Start über
    `extra-training/{exerciseId}/runs` antwortet für sie `404`. Über diesen Weg kann die Bonusaufgabe Entscheidung 4 nicht erfüllen.
  - **Der andere vorhandene Weg verletzt Entscheidung 1.** Das normale Üben der Position (`PositionPracticeController`) schreibt den
    Fortschritt (`ApplyReview`, `PositionPracticeController.cs:883`), zahlt aber seit B-657 auf jeder Position Basis-, Combo- und
    Tempo-Münzen ohne Bonus-Deckel (`PositionPracticeController.cs:864-894`); `CoinsTodayAsync` zählt nur Bonus-Läufe und
    Mischwiederholung (`ExtraTrainingService.cs:313-315`). Eine Bonusaufgabe auf diesem Weg bucht Münzen außerhalb von
    `BonusDailyCoinCap`, AK 1 wäre rot.
  - **Ein dritter Weg wäre neu und braucht Entscheidungen:** eine Bonus-Runde einer Position nach Vorbild der Mischwiederholung
    (B-764: schreibt `ApplyReview`, zahlt im geteilten Deckel). Die Mischwiederholung nimmt aber bewusst nur schon gelernte Karten
    und keine Position mit offener Pflicht der laufenden Periode, weil sonst die nächste Lernrunde leer und die Pflicht ohne Arbeit
    erfüllt wäre (`backend/Pugling.Api/Services/Student/MixedReviewService.cs:13-18`). Ob die Bonusaufgabe das genauso hält, sagen
    die Entscheidungen nicht.
  - Entscheidung 1 ist „stellvertretend, unbestätigt“ (aus B-644 E15), Entscheidung 4 vom Vater bestätigt. Beide zusammen lassen sich
    mit keinem vorhandenen Weg bauen; die Auswahl wäre eine neue Produktentscheidung, und die trifft der Nachtlauf nicht.

  Fragen an den Vater (die Nummern schließen an 1–3 an):

  <!-- markdownlint-disable MD029 -->

  4. **Woher kommen die Münzen der Bonusaufgabe?** (a) Sie spielt im normalen Üben der Position, zahlt die normalen Übungsmünzen ohne
     Bonus-Deckel und ist selbst nur Vorschlag mit Begründung. Dann entfällt Entscheidung 1 bzw. AK 1 (Größe S, keine eigene Münze).
     (b) Eine eigene Bonus-Runde der Position, die den Fortschritt schreibt und im Bonus-Deckel zahlt. Dann zusätzlich: nur schon
     gelernte Karten oder auch neue Wörter über die Tagesdosis hinaus? Was gilt, wenn die Position noch eine offene Wochenpflicht hat
     (die Runde könnte sie leer spielen)? Zählt die Runde für Ziel, Serie und Truhe? (Größe M–L, neue Route und Tabelle.)
     (c) Bonus-Training ohne Positions-Fortschritt: widerspricht Entscheidung 4.
  5. **Was heißt „schwächste“?** Der Planer kennt Schwäche heute nur je Fach (Anteil falscher Antworten über 28 Tage,
     `backend/Pugling.Api/Services/Supervisor/DailyPlanner.cs:355-364`). Gilt je Position derselbe Anteil oder der niedrigste
     Lernstand (Leitner-Box)? Und eine Position ohne Antworten (neu): zählt sie als schwach, oder fällt sie heraus?
  6. **Welches Fach, und aus welcher Menge?** Vermutlich das Fach, dessen Aufgaben über den Deckel fielen. Was gilt, wenn Aufgaben
     zweier Fächer darüber fallen? Und wählt der Planer nur unter den über den Deckel gefallenen Positionen oder unter allen Positionen
     des Fachs, also auch unter denen, die heute schon Pflichtaufgabe sind?

  <!-- markdownlint-enable MD029 -->

  **Was ohne Antwort schon feststeht** (Gerüst für den Angriffsplan): Vorschlag nur im scharfen Modus (`DailyPlan.Mode == Enforced`;
  der Schattenplan wirkt nirgends, `DailyPlanner.cs:12-13`). Die Auswahl ist eine reine Regel in `DailyPlanRules.Compose`, an der
  Stelle, an der heute `cut.Count > refilled` die Warnung „… fielen über den Deckel“ schreibt (`DailyPlanRules.cs:198-199`). Die Art
  der Aufgabe wird eine neue Spalte an `DailyTask` (Migration, Bestandszeilen per `UPDATE` auf Pflicht, Rohwert-Test per SQL). Jeder
  Leser von `DailyTasks` muss die Art filtern, damit die Bonusaufgabe nie die Pflicht offen hält oder Malus kostet (AK 2):
  `PositionProgressService` (2 Stellen), `DailyTaskStrikeService` (4), `DailyEvaluationService`, `PlannerCutoffService`,
  `PositionPlayService`, `DailyPlanner` (Liste „gestern offen“ `:215-220`, `TaskReasonsAsync` `:96-102`), `ChildrenController` (10),
  `ChildDailyTasksController`. Testweg je nach Antwort 4: Regeltests in `DailyPlanRulesTests` (kein Überlauf → kein Vorschlag;
  höchstens einer; die schwächste gewinnt, mit zwei verschieden schwachen Kandidaten), ein Integrationstest „Bonusaufgabe hält den Tag
  nicht offen und kostet keinen Malus“ über die Abrechnung, bei 4b zusätzlich Deckel- und Doppel-Submit-Tests nach Vorbild der
  Mischwiederholung. Dazu die Migration an einer Kopie der echten DB und eine E2E-Spec: der Sohn sieht nach der Pflicht den Vorschlag
  mit Begründung.
- **2026-12-14** — Nachtlauf 2/B ([Protokoll](../pm-sitzung-2026-12-14-b2.md)), Freigabe des Nutzers (Autonomer Modus) 2026-12-14, Entscheidung nach Empfehlung des Agenten: Widerspruch aufgelöst (Entscheidungen 5–8) und gebaut; **abgenommen**. Frage 4–6 vom 2026-12-06 sind damit beantwortet: 4 → (a), 5 → Fach-Schwäche, 6 → unter den über den Deckel gefallenen.
