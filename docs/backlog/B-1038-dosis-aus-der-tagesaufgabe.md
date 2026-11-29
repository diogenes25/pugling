---
tags: [typ/story, status/abgenommen, bereich/lehrplan, bereich/training, rolle/student, rolle/supervisor]
aliases: [Dosis aus der Tagesaufgabe]
status: abgenommen
prio: P1
art: Wunsch
groesse: S
wo: beides
migration: nein
vertragsbruch: nein
quelle: B-736
grund: ""
ersetzt_durch: []
nachgeschaut: ""
---

# B-1038 · Im scharfen Modus nennt die Tagesaufgabe die Zahl der neuen Wörter

Dritter Teil aus der Teilung von [B-736](B-736-pflicht-aus-der-tagesaufgabe.md) (Nachtlauf P, 2026-11-27): Kriterium 9. Baut auf
[B-1036](B-1036-pflicht-quelle-tagesaufgabe.md) auf.

## Ist-Stand am Code

`PositionPlayService.DailyDose` (`Services/Shared/PositionPlayService.cs:230`, `:236`) liest `NewItemsPerDay`; Leser: die Lernrunde (`:497`),
die Antwortprüfung (`PositionPracticeController.cs:595`), der Testanteil (`PositionTestsController.cs:183`), die Vater-Maske
(`PlanPositionsController.cs:48`). **0 heißt dort „keine Dosis“ (alles), nicht „keine neuen Wörter“** – eine Aufgabe mit `NewWords = 0`
(nur Wiederholung, Deckel erreicht) muss aber null neue Wörter bringen.

## Entscheidungen (geerbt)

B-736 Kriterium 9: das Kind bekommt genau so viele neue Wörter, wie die Aufgabe nennt; Vater-Maske und Spielen kennen dieselbe Dosis.

### Offener Punkt (für den Vater)

Eine Position **ohne** Aufgabe an einem scharfen Tag (Kür) spielt mit ihrer eigenen `NewItemsPerDay` – damit lässt sich der Wörter-Deckel des
Planers über Kür umgehen. Ob Kür an scharfen Tagen neue Wörter bringen darf, ist eine Produktfrage und hier nicht entschieden.

### Schätz-Annahmen (stellvertretend, unbestätigt — Lauf Q, 2026-11-28)

Beim Bau nötig, von den Entscheidungen nicht ausdrücklich gedeckt; jede hält eine bestehende Regel, statt eine neue zu setzen:

1. **Eine Liste, die als Menge wertet, hat auch unter einer Aufgabe keine Dosis** (B-478: eine Dosis versteckte dort richtige Antworten).
2. **Ein Test unter einer Aufgabe mit 0 neuen Wörtern und nichts Fälligem prüft die zwei schwächsten Wörter** – „höchstens zweimal die
   Dosis“ ergäbe einen leeren Test, und die Pflicht soll erfüllbar bleiben (Begründung der bestehenden Rückfallregel, B-04).
3. **Ein Schattenplan setzt keine Dosis** (er zeigt nur, was gälte – B-734).
4. **Die Vater-Maske bekommt ein zusätzliches Feld** `TaskNewWordsToday` (additiv, kein Vertragsbruch): `DailyDoseInForce = 0` hieße dort
   schon „keine Dosis“, eine Aufgabe mit 0 muss davon unterscheidbar sein.

## Akzeptanzkriterien

1. An einem scharfen Tag bringt eine Aufgabe genau `NewWords` neue Wörter, auch 0. *Rot, wenn* eine Aufgabe mit 0 neue Wörter einführt
   oder mit 3 mehr als 3.
2. Die Vater-Maske zeigt dieselbe Dosis wie das Spielen. *Rot, wenn* beide verschieden sind.
3. An Tagen ohne scharfen Plan bleibt `NewItemsPerDay`. *Rot, wenn* sich das Bestandsverhalten ändert.

## Schätzung

**Größe: S** — eine Dosis-Funktion mit Aufgaben-Quelle und einem Wert „keine neuen“; vier Leser.

## Verlauf

- **2026-11-27** — angelegt durch Teilung von B-736 (Nachtlauf P), `geschaetzt`; der offene Punkt zur Kür berührt die Kriterien nicht und bleibt beim Vater.
- **2026-11-28** — **gebaut** (Lauf Q, Sprint Q2; geschätzt + `Wunsch` → baubar nach Freigabe 8). Eine Regel
  `PositionPlayService.DoseInForce(pos, types, day, taskNewWords)` (`null` = keine Dosis), die Aufgabe aus
  `EnforcedTaskNewWordsAsync`; Leser: Runde (`DueItemIndicesAsync`), Antwortprüfung (`PositionPracticeController`), Testanteil
  (`PositionTestsController`), Vater-Maske (`PlanPositionsController`, Feld `TaskNewWordsToday`, Zeile im Vater-Web). Die alte statische
  `DailyDose` liest dieselbe Regel ohne Aufgabe (Vater-Maske ohne Plan, Einführungstag der alten Abrechnung). Fälle in
  `TagesdosisScharfTests` und `TagesportionTests`:
  - AK 1 + AK 3, Runde → Theorie `Runde_Bringt_Die_Neuen_Woerter_Der_Aufgabe` (scharf 0 → nur die zwei fälligen; scharf 3 → drei neue; Schatten 0
    und ohne Plan → die gespeicherten 2).
  - AK 1, Antwortprüfung → `Antwort_Ausserhalb_Der_Runde_Wird_Abgewiesen` (404, nichts eingeführt).
  - AK 1, Test → `Test_Bringt_Keine_Neuen_Woerter_Ohne_Neue_In_Der_Aufgabe` (2, nicht 4 und nicht 3); Annahme 2 →
    `TagesportionTests.Dosis_Null_Prueft_Die_Zwei_Schwaechsten_Ohne_Neue`.
  - AK 2 → Theorie `Vater_Sieht_Die_Dosis_Des_Spiels` (Einzel- und Listenansicht; scharf 0/0, Schatten 2/null); Vater-Web
    `PlanPositions.test.ts` („heute keine neuen laut Tagesplan“).
  - Annahme 1 → bestehend `DosisResteTests.Dosis_Gilt_Nicht_Mehr_Wenn_Die_Liste_Ungeordnet_Wird`.
- **2026-11-28** — Rote Probe vor dem Fix: D1 (Aufgabe ignoriert = alter Code) rot an `Runde_…`, `Antwort_…`, `Test_…` und `Vater_…`
  (erwartet rot, gemessen rot). Mutantenprobe nach der letzten Code-Änderung des Baus (`488fc364 + Arbeitsbaum`, 2026-11-29 01:37, Debug):

  | Mutante | Stelle | erwartet | gemessen |
  |---|---|---|---|
  | D1 | PositionPlayService.cs:254 (Aufgabe ignoriert) | red | red |
  | D2 | PositionPlayService.cs:252 (Mengen-Regel) | red | red |
  | D3 | PositionPlayService.cs:269 (nur scharfe Pläne) | red | red |
  | D4 | PositionPlayService.cs:652 (Rückfall bei 0) | red | red |
  | D5 | PositionPracticeController.cs:595 (0 als „keine Dosis“) | red | red |
  | D6 | PositionTestsController.cs:184 (0 als „keine Dosis“) | red | red |
  | D7 | PlanPositionsController.cs:61 (Aufgabenfeld nur mit Aufgabe) | red | red |
  | D8 | PlanPositionsController.cs:74 (Liste liest die Aufgaben) | red | red |

- **2026-11-28** — Review `pugling-reviewer` und `frontend-reviewer`. Leserliste vom Reviewer gegengeprüft (Lernkarten-Runde, Info-Modus,
  Turmspiel, Nachtrag des Vaters): alle lesen die eine Regel oder führen nichts ein. Funde:
  - 🟡 Backend: eine Aufgabe mit 0 an einer Position **ohne** eingeführtes Wort ergibt einen leeren Test, der nie besteht. Der Fix
    widerspräche AK 1 oder verlangte eine Planer-Regel – eine Entscheidung, keine Reparatur → Frage [B-1102](B-1102-aufgabe-ohne-neue-woerter-an-leerer-position.md)
    (vor B-737), Verhalten wie gebaut belassen. Nicht gezählt (kein Code).
  - 🟡 Frontend (gezählt, behoben): eine Vitest-Zusicherung nutzte für Dosis und Aufgabe dieselbe Zahl und hätte den falschen Feldleser nicht
    bemerkt → verschiedene Zahlen. 🟡 Frontend (gezählt, behoben nach dem Vertragslauf): der Parametertyp von `dosisText` kommt aus
    `PositionResponse` statt aus einer Handkopie.
  - 🟢 ohne Zählung behoben: Vertragsdoku von `DailyDoseInForce`; die alte `DailyDose` ist in `DoseInForce` aufgegangen (ein Ort der Regel, der
    Einführungstag der alten Abrechnung liest sie ohne Aufgabe). 🟢 benannt, nicht gebaut: der Hinweis der Klassenarbeits-Vorbereitung
    (`ClassTestPrepService`, Karten je Tag) summiert die gespeicherte Dosis; eine Runde, die vor dem scharfen Plan des Tages begann, behält ihre
    eingefrorene Reihenfolge; eine Abfrage mehr je Runde.
- **2026-11-28** — Nach den Review-Funden erneut gemessen (`488fc364 + Arbeitsbaum`, 2026-11-29 02:32): D1–D8 rot (Zeilen nach dem Zusammenlegen
  von `DailyDose`: PositionPlayService.cs:244/242/259/642); Vitest-Mutanten der Vater-Zeile F1 (`!== undefined`), F2 (Aufgabenzweig weg), F3
  (falsches Feld) rot. Suite Release **2780/2780**, Vitest `src/vater` 636/636, `tsc -b` grün, `dotnet format --verify-no-changes` grün.
- **2026-11-28** — **Rollengang** an einer frischen Kopie der echten DB (:5221, nach der letzten Änderung gestartet), Friedrich, Position 134
  (gespeicherte Dosis 4): im Schatten zeigt die Vater-Ansicht 4 ohne Aufgabenzahl, die Lernrunde des Kindes bringt 4 neue Wörter; von Hand
  scharf gestellt (Tagesplan nennt für 134 „0 neue“) zeigt sie `dailyDoseInForce 0`, `taskNewWordsToday 0`, und die Runde hat 17 fällige
  Karten und **0** neue; Position 133 zeigt die 8 ihrer Aufgabe. **abgenommen** (`f897af50`); Protokoll `docs/pm-sitzung-2026-11-28-q.md`,
  Runde 3.
