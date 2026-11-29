---
tags: [typ/story, status/abgenommen, bereich/lehrplan, rolle/supervisor]
aliases: [Restpunkte B-1037]
status: abgenommen
prio: P2
art: Defekt
groesse: S
wo: backend
migration: nein
vertragsbruch: nein
quelle: B-1037
grund: ""
ersetzt_durch: []
nachgeschaut: 2026-11-28
entgangen_bei: []
---

# B-1041 · Restpunkte aus dem Review von B-1037 (Malus je Tagesaufgabe)

Der `pugling-reviewer` fand im Review von [B-1037](B-1037-malus-je-tagesaufgabe-und-rueckstand.md) (Nachtlauf P, 2026-11-27) mehr Punkte, als der
Lauf beheben durfte: mit dem sechsten gezählten Fund endete der Nachtlauf (Freigabe 3). Diese Punkte sind **nicht** gebaut.

## 🟡 (zählten bzw. hätten gezählt)

1. **Ein Teilfall von B-736 AK 5 trägt nichts.** In `TagespflichtScharfTests.Tag_Ohne_Plan_Pause_Und_Heute_Kosten_Nichts` hat „Freitag scharf
   ohne Plan“ keine Aufgabenzeile; die Zusicherung liest nur `DailyTaskPenalties` und kann für diesen Tag nie fallen. Ergänzen: kein
   `GoalPenalty` im Kassenbuch für Freitag (fängt die alte Positions-Abrechnung an einem scharfen Tag ohne Plan).
2. **Preis eines vergangenen Tages.** `ComputeDayAsync` zeigt an jeder Aufgabe den **heutigen** Betrag des Kindes; ändert der Vater ihn nach
   der Buchung, zeigen Tagesansicht und `DailyTaskPenalty.Points` verschiedene Zahlen. Entweder den gebuchten Betrag zeigen, wo gebucht ist,
   oder die Lücke bewusst stehen lassen (dann in B-1037 vermerken).

## 🟢 (ohne Zählung)

- Die Erstattung in `FeedbackCorrectionService` nennt `pos.Exercise?.Title`, die Buchung den Schnappschuss `task.ExerciseTitle` – auf einem
  Aufbau-Weg zwei verschiedene Übungen. Den Schnappschuss nehmen.
- Die Zusammenfassung von `SettleClosedPeriodsAsync` sagt noch „no scheduler; login, shop purchase“ – seit B-1037 ruft auch der Zeitgeber.
- Der Zeitgeber rechnet für scharfe Kinder ab, ohne vorher `classTestPrep.ReconcileAsync` zu rufen wie Login und Kauf.
- Die Erstattungsbedingung `IsTaskMetAsync` hat keinen eigenen Fall (bei einer Tagesposition sind Periode und Aufgabentag gleich; ein Fall mit
  Wochenposition trüge sie).
- Kein Wettlauf-Test Login gegen Zeitgeber (der Code ist nach dem Muster von `SettleClosedPeriodsAsync` gesichert).

## User Story

Als *Vater* möchte ich an einem abgerechneten Tag denselben Malus-Betrag sehen, der gebucht wurde, und dass ein scharfer Tag ohne Plan
nirgends Malus kostet – auch nicht über die alte Positions-Abrechnung.

## Ist-Stand am Code (Lauf Q, 2026-11-28, `703c33b9`)

- Preis: `PositionProgressService.ComputeDayAsync` zeigt an jeder Aufgabe `dutyDays.TaskPenaltyCoins`, den **heutigen** Betrag des Kindes
  (`DutyCalendar.ForChildAsync` liest nur `PenaltyCoinsPerMissedTask`); `DailyTaskPenalty.Points` hält den gebuchten.
- Teilfall AK 5: `TagespflichtScharfTests.Tag_Ohne_Plan_Pause_Und_Heute_Kosten_Nichts` startet keine Malus-Uhr (B-535, erstes Spielen) und
  liest nur `DailyTaskPenalties` – eine alte Positions-Buchung für Freitag bliebe unsichtbar.
- Erstattung `FeedbackCorrectionService` nennt `pos.Exercise?.Title`, die Buchung `task.ExerciseTitle`.

## Entscheidungen (autonom gegrillt, `art: Defekt`, Freigabe 1)

1. **Preis eines gebuchten Tages = gebuchter Betrag.** B-1037 nennt als Kriterium „*Rot, wenn* Anzeige und Buchung verschiedene Beträge
   kennen“ – das ist die Regel, keine Produktfrage. Ein noch nicht gebuchter Tag zeigt weiter den Betrag von jetzt. Kosten: eine Abfrage
   mehr je `ForChildAsync` (gebuchte Aufgaben des Kindes), keine Migration.
2. **Der Teilfall startet die alte Malus-Uhr** (gescheiterter Test am Donnerstag) und prüft das Kassenbuch auf „gerissen“. Kosten: zwei Zeilen.
3. 🟢 Erstattungstext aus dem Schnappschuss; Zusammenfassung von `SettleClosedPeriodsAsync` nennt den Zeitgeber; der Zeitgeber ruft
   `ClassTestPrepService.ReconcileAsync` vor der Abrechnung wie Login und Kauf.
4. **Zurückgestellt (🟢, ohne Fall):** ein eigener Fall für `IsTaskMetAsync` in der Erstattung – er braucht eine Wochenposition, deren Woche
   durch einen anderen Tag erfüllt ist, und `MeldungBuchtNachTests` läuft auf der echten Uhr (der Fall hinge am Wochentag). Kein
   Wettlauf-Test Login gegen Zeitgeber (Muster von `SettleClosedPeriodsAsync`, eindeutiger Index). Kein Fall für den Reconcile-Aufruf im
   Zeitgeber (dieselbe Zeile wie bei Login und Kauf).

## Akzeptanzkriterien

1. Ein abgerechneter Tag zeigt an der Aufgabe den gebuchten Betrag, auch nachdem der Vater den Betrag ändert; ein offener Tag den neuen.
   *Rot, wenn* ein gebuchter Tag den Betrag von jetzt zeigt.
2. Ein scharfer Tag ohne Plan kostet keinen Positions-Malus, auch wenn die Malus-Uhr läuft. *Rot, wenn* `JudgedByTasks` einen Tag ohne
   Aufgaben nicht als scharf liest.
3. Die Erstattung nennt den Titel der Aufgabe wie die Buchung. *Rot, wenn* sie den heutigen Übungstitel nennt.

## Verlauf

- **2026-11-27** — angelegt aus dem Review von B-1037 im Nachtlauf P, nach dem Halt am Fünfer-Zähler.
- **2026-11-28** — autonom gegrillt und geschätzt (Lauf Q, `art: Defekt`, Freigabe 1): Entscheidungen 1–4 oben. **Gebaut** (Sprint Q1):
  `EnforcedDuty.BookedPenalties` in `DutyCalendar.ForChildAsync`, Preis über `ChildDutyDays.TaskPenaltyCoinsOn(day, position)`; Erstattung
  aus dem Schnappschuss (`OpenTaskPenaltyAsync` lädt die Aufgabe); Zusammenfassung; Reconcile im Zeitgeber. Fälle:
  - AK 1 → `TagespflichtScharfTests.Gebuchter_Tag_Zeigt_Den_Gebuchten_Betrag` (Freitag gebucht 3, Betrag danach 7: Freitag zeigt 3, heute 7);
    Mutanten Q2 (immer Betrag von jetzt), Q3 (ungebucht 0).
  - AK 2 → `Tag_Ohne_Plan_Pause_Und_Heute_Kosten_Nichts` (Malus-Uhr per gescheitertem Test am Donnerstag, keine „gerissen“-Zeile); Q1
    (`JudgedByTasks` nur mit Aufgaben). Vorher grün unter Q1 – der Teilfall trug nichts, wie das Review sagte.
  - AK 3 → `MeldungBuchtNachTests.Aufgaben_Malus_wird_durch_berechtigte_Meldung_zurueckgenommen` (Text „[Tagesplan · Aufgabe] …“); Q4 (alter Titel).
  - Rote Probe vor dem Fix: Q2 und Q4 sind der alte Code – beide rot (erwartet rot, gemessen rot).
- **2026-11-28** — Mutantenprobe nach der letzten Code-Änderung (`703c33b9 + Arbeitsbaum`, 2026-11-29 00:38 Ortszeit, Debug):

  | Mutante | Stelle | erwartet | gemessen |
  |---|---|---|---|
  | Q1 | DutyCalendar.cs:100 | red | red |
  | Q2 | DutyCalendar.cs:94 | red | red |
  | Q3 | DutyCalendar.cs:94 | red | red |
  | Q4 | FeedbackCorrectionService.cs:75 | red | red |

- **2026-11-28** — Review `pugling-reviewer` (gemeinsam mit B-1040): zu B-1041 kein 🔴/🟡. 🟢 behoben ohne Zählung: `ToDictionary` →
  `GroupBy` (zwei Aufgaben eines Tages auf einer Position würfen sonst), Zusammenfassung nennt die erstattete Zeile. 🟢 zurückgestellt: die
  Abfrage lädt alle gebuchten Aufgaben des Kindes (klein), der Zeitgeber baut den Plan vor dem Reconcile (nicht neu). Neu als Story: derselbe
  Preis-Befund an der alten Positions-Abrechnung → [B-1101](B-1101-positions-malus-preis-gebuchter-tag.md). Rollengang: kein Leser zeigt den
  Preis eines **vergangenen** Tages (Kind-Sicht nur heute, Verlauf ohne Preis) – AK 1 ist an der Oberfläche nicht sichtbar, belegt durch den
  Integrationstest.
- **2026-11-28** — Verifikation: Suite Release 2771/2771 grün. Rollengang an der frisch gestarteten Kopie: zweimal Kind-Login → genau zwei
  Aufgaben-Malus-Zeilen (−3); der Preis der offenen heutigen Aufgabe 202 folgt der Betragsänderung 3 → 5 (ungebucht). **abgenommen** (`94ba6d09`).
- **2026-11-28** — **Nachschau** (Retro Sprint Q2): Leser von `TaskPenaltyCoinsOn` erneut gegrept (einziger: `ComputeDayAsync`); B-1038 ändert
  `DutyCalendar` nicht. `GroupBy` statt `ToDictionary` gegen einen doppelten Aufgabeneintrag gelesen. Kein Defekt.
