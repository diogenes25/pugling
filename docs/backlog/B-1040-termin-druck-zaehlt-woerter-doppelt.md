---
tags: [typ/story, status/abgenommen, bereich/lehrplan, rolle/supervisor]
aliases: [Termin-Druck doppelt, Planer zählt Wörter doppelt]
status: abgenommen
prio: P2
art: Defekt
groesse: S
wo: backend
migration: nein
vertragsbruch: nein
quelle: docs/pm-sitzung-2026-11-27-p.md
grund: ""
ersetzt_durch: []
nachgeschaut: 2026-11-28
entgangen_bei: [B-680]
---

# B-1040 · Zwei Positionen derselben Übung zählen ihre Wörter im Termin-Druck doppelt

Gefunden in der Nachschau von Sprint 197 (Nachtlauf P, 2026-11-27) beim Rollengang an einer Kopie der echten DB.

## Befund (an der Kopie gemessen)

Friedrichs Englisch-Plan 16 führt dieselbe Übung zweimal: Übung 78 als Tagesposition 133 (33 Karten eingeführt) und als Wochenposition 218
(0 eingeführt), Übung 79 ebenso (134/219). Die Klassenarbeit am 04.12. nennt beide Übungen. Der Planer rechnet je Position
`NewWordsNeededPerDay` aus deren eigenem Fortschritt (`DailyPlanner.CandidatesAsync`, `newAvailable = pool - introduced`) und summiert sie zum
Budget-Bedarf (`DailyPlanRules.Compose`, `examNeed`). Die Wochenposition zählt damit jedes Wort der Übung als neu, auch die, die das Kind über
die Tagesposition längst kennt – der Plan meldet „99 neue Wörter pro Lerntag … fehlen etwa 558“ und hebt das Budget an den Deckel.

## Erwartung

Ein Wort, das das Kind schon kennt, ist nicht neu, gleich über welche Position es eingeführt wurde; der Termin-Druck zählt jedes Wort einer
Übung einmal. *Rot, wenn* eine zweite Position derselben Übung den Bedarf erhöht.

## Offene Punkte

- ~~Zählt „neu“ je Übung (höchster Fortschritt der Positionen) oder kind-weit über `ItemProgress`?~~ → Entscheidung 1.
- ~~Der Bedarf zählt Karten (Richtung „beide“ = zwei Karten je Wort), die Meldung sagt „Wörter“ – gehört das hierher oder zu
  [B-1038](B-1038-dosis-aus-der-tagesaufgabe.md)?~~ → Entscheidung 3.

## Entscheidungen (autonom gegrillt, `art: Defekt`, Freigabe 1 – Lauf Q, 2026-11-28)

1. **„Neu“ zählt je Übung, als Vereinigung:** ein Wort (Index im Pool) ist bekannt, wenn das Kind es an **irgendeiner** seiner Positionen
   dieser Übung eingeführt hat, in jedem Plan. Nicht „höchster Fortschritt“ (Tages- und Wochenposition könnten verschiedene Wörter kennen),
   nicht kind-weit über `ItemProgress`/`VocabularyId` (dieselbe Vokabel in einer anderen Übung ist eine andere Karte mit eigenem Pool – das
   wäre eine neue Regel, kein Defekt). Kosten: eine Abfrage je Übung im Planer.
2. **Der Bedarf einer Übung hängt an einer Position:** an der, die selbst die meisten Wörter eingeführt hat (sie trägt das Lernen), dann
   Planreihenfolge. Die anderen Positionen derselben Übung tragen 0 zum Termin-Druck bei; ihre Rest-Verteilung aus dem Budget bleibt wie sie
   ist. Kosten: ein Feld `ExamNewAvailable` am Kandidaten (reine Regel `DailyPlanRules` unverändert lesbar, `null` = wie bisher).
3. **Karten gegen Wörter gehört nicht hierher.** Der Defekt ist das Doppelzählen; ob Deckel, Budget und Meldung Karten oder Wörter meinen,
   ist eine Frage an den Vater (die Leitplanken heißen „neue Wörter“) → [B-1100](B-1100-planer-zaehlt-karten-nicht-woerter.md).

## Akzeptanzkriterien

1. Zwei Positionen derselben Übung, eine kennt 1 von 5 Wörtern, die andere keins: der Termin-Druck zählt 4, nicht 4 + 5. *Rot, wenn* die
   zweite Position den Bedarf erhöht.
2. Der Bedarf liegt bei der Position, die das Lernen trägt. *Rot, wenn* die Position ohne eingeführte Wörter den Termin trägt.
3. Ein Wort, das an der anderen Position eingeführt wurde, ist nicht neu; Wörter eines anderen Kindes und Wörter außerhalb des Pools zählen
   nicht. *Rot, wenn* „neu“ nur aus einer Position gezählt wird, ein fremdes Kind mitzählt oder ein Wort außerhalb des Pools.
4. Ein Typ ohne Lernkarten (Lückentext) bringt dem Termin keine neuen Wörter. *Rot, wenn* seine Lücken als neue Wörter zählen.

## Schätzung

**Größe: S** — eine Nachbearbeitung der Kandidaten in `DailyPlanner.CandidatesAsync` (`CountExamWordsOncePerExerciseAsync`), ein Feld am
Kandidaten. Keine Migration, kein Vertragsbruch. Risiko: der Bestand der Planer-Tests legt jede Position auf eine eigene Übung (darum fand
Sprint 197 den Fall nicht). Testweg: `TagesplanerTests` (Integration, echte Fortschrittszeilen), Mutanten, Trockenlauf an der Kopie
(Friedrich, Klassenarbeit 04.12.).

## Verlauf

- **2026-11-27** — angelegt aus der Nachschau von Sprint 197 (B-680) im Nachtlauf P.
- **2026-11-28** — autonom gegrillt und geschätzt (Lauf Q, `art: Defekt`, Freigabe 1), Entscheidungen 1–3. Rote Probe vor dem Fix: die zwei
  ersten Fälle rot mit Budget 6 statt 4 bzw. 3 (erwartet rot, gemessen rot: `Expected 4 / Actual 6`, `Expected 3 / Actual 6`).
- **2026-11-28** — **gebaut** (Sprint Q1): `DailyPlanner.CountExamWordsOncePerExerciseAsync`, Feld `PlannerCandidate.ExamNewAvailable`. Fälle in
  `TagesplanerTests`:
  - AK 1, AK 2 → `Zwei_Positionen_einer_Uebung_zaehlen_ihre_Woerter_einmal` (E kennt 1, C keins, E später im Plan: Budget 4, E trägt, keine
    Warnung); P2 (Träger nach Planreihenfolge statt Einführungen), P6 (jede Position trägt).
  - AK 3, Vereinigung und fremdes Kind → `Ein_Wort_aus_der_anderen_Position_ist_nicht_neu`; P3, P5. Pool → `Wort_ausserhalb_des_Pools_zaehlt_nicht`; P4.
  - Review-Fund verschieden große Pools → `Der_groessere_Pool_zaehlt`; P1.
  - AK 4 → `Lueckentext_bringt_der_Klassenarbeit_keine_neuen_Woerter`; P7. Der Fall war vorher grün (ein Lückentext hatte schon
    `NewAvailable` 0) – er hält die neue Bedingung, keinen alten Defekt.
  - P8 (ohne Prüfung tritt bei fehlender Arbeit nur eine Abfrage mehr auf) erwartet grün: reine Abkürzung, kein Verhalten.
- **2026-11-28** — Mutantenprobe nach der letzten Code-Änderung (`703c33b9 + Arbeitsbaum`, 2026-11-29 00:38; P1/P2/P6 nach der letzten
  Test-Änderung 00:49, Debug):

  | Mutante | Stelle | erwartet | gemessen |
  |---|---|---|---|
  | P1 | DailyPlanner.cs:251 (Pool vor Einführungen) | red | red (2. Lauf; 1. Lauf kompilierte die Mutante nicht) |
  | P2 | DailyPlanner.cs:251 (Einführungen) | red | red (2. Lauf; 1. Lauf grün – Fall geschärft) |
  | P3 | DailyPlanner.cs:262 (Vereinigung) | red | red |
  | P4 | DailyPlanner.cs:262 (`< pool`) | red | red |
  | P5 | DailyPlanner.cs:263 (Kind) | red | red |
  | P6 | DailyPlanner.cs:266 (nur der Träger) | red | red |
  | P7 | DailyPlanner.cs:250 (nur mit Neuem) | red | red |
  | P8 | DailyPlanner.cs:254 (Abkürzung ohne Arbeit) | green | green |

- **2026-11-28** — Review `pugling-reviewer`: 🟡 **verschieden große Pools** – der Träger nach Einführungen zählte nur bis zu seinem eigenen
  Pool und konnte den Bedarf auf 0 drücken (gezählt, behoben: Träger unter den Positionen mit Neuem, größter Pool zuerst; Fall
  `Der_groessere_Pool_zaehlt`). 🟢 ohne Zählung behoben: keine Abfrage ohne Arbeit, Vergleich über die Position statt den ganzen Datensatz.
  🟢 verworfen mit Grund: „Träger unter den gedrückten Positionen wählen“ – alle Positionen einer Übung teilen deren Arbeiten, der Druck ist in
  der Gruppe gleich. 🟢 benannt: der Träger kann sein Tempo für Wörter ausgeben, die die andere Position schon kennt (Entscheidung 1 zählt je
  Übung, die Einführung bleibt je Position).
- **2026-11-28** — Trockenlauf an der Kopie (Friedrich, Schatten, Leitplanken 2–5 Aufgaben / 2–8 Wörter): „Bis zur Klassenarbeit am 04.12.
  braucht der Stoff **54** neue Wörter pro Lerntag“ – nachgerechnet aus den Zeilen der Kopie: Übung 78 (206 Karten, 33 bekannt) 35, Übung 79
  (88/17) 15, Übung 131 (Arbeit 08.12.) 4; die Wochenpositionen 218/219 tragen 0 (vorher je 42 bzw. 18 dazu). Die Zahl zählt Karten → B-1100.
- **2026-11-28** — Verifikation: Suite Release 2771/2771 grün; `dotnet format --verify-no-changes` für die geänderten Dateien grün.
  **abgenommen** (`94ba6d09`): Rollengang an der Kopie (Vater, siehe Trockenlauf oben, nach der letzten Änderung neu gestartet), Sohn und
  Creator als Regressionszeugen; `docs/pm-sitzung-2026-11-28-q.md`, Runde 2.
- **2026-11-28** — **Nachschau** (Retro Sprint Q2): Zusammenspiel mit B-1038 gelesen – die Positionen einer Übung ohne Bedarf bekommen im Plan
  0 neue Wörter und spielen im scharfen Modus jetzt auch 0 (Runde, Test) – stimmig mit Entscheidung 2. `Compose` gegen den Träger
  nachgerechnet: `granted` = min(Budget-Rest, NewAvailable des Trägers, Bedarf). Kein Defekt.
