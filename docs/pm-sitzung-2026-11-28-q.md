# PM-Sitzung: Nachtlauf Q – Tagesplaner, Pflicht und Malus

**Datum:** 2026-11-28  ·  **Moderation:** PM (autonomer Nachtlauf, Revier Tagesplaner/Pflicht/Malus)
**Teilnehmer:** Creator · Vater (Supervisor) · Sohn (~11, Student) · Entwickler
**Ziel:** Die Abrechnung je Tagesaufgabe (B-1037) abnehmen, ihre Restpunkte (B-1041) und den doppelt zählenden Termin-Druck (B-1040)
beheben, danach die Dosis aus der Tagesaufgabe (B-1038).

Parallel läuft Lauf R über den übrigen Backlog; neue Ids dieses Laufs kommen aus B-1100..B-1149.

## Runde 1 — Findung

Kein neuer Befund unter `docs/anmerkungen/`. Ausgangslage aus Nachtlauf P (`docs/pm-sitzung-2026-11-27-p.md`): B-1037 gebaut, aber ohne
Rollengang und mit sechs Review-Funden über dem Zähler; zwei davon (🟡) und fünf 🟢 liegen ungebaut in B-1041. B-1040 kam aus dem
Rollengang an echten Daten (Friedrichs Plan 16: Tages- und Wochenposition auf derselben Übung). B-1038 ist geschätzt; B-1039 ist eine
Vater-Frage und bleibt liegen.

- **Vater (Top-3):** „Was in der Tagesansicht als Malus steht, muss das sein, was abgebucht wurde.“ · „Die Klassenarbeits-Meldung darf
  nicht 99 neue Wörter pro Tag verlangen, wenn Friedrich die Hälfte kennt.“ · „Steht in der Aufgabe 0 neue Wörter, will ich auch keine
  neuen sehen.“
- **Sohn:** Kein Kind ist scharf geschaltet (die API setzt den Modus erst mit B-737); er ist in diesem Lauf Regressionszeuge.
- **Creator:** kein Pfad im Revier.

## Sprint Q1 — Ziel & Umfang

**Sprint-Ziel (Vatersicht):** Der Malus, den ich an einem Tag sehe, ist der, der gebucht wurde, und der Termin-Druck einer Klassenarbeit
zählt jedes Wort einer Übung einmal. Widerlegt, wenn ein abgerechneter Tag nach einer Betragsänderung eine andere Zahl zeigt als das
Kassenbuch, ein Tag ohne Plan doch Positions-Malus kostet, oder Friedrichs Plan an der Kopie für die Arbeit am 04.12. Wörter der
Wochenposition mitzählt.
**Umfang:** B-1041, B-1040; dazu der ausstehende Rollengang von B-1037.
**Entwickler-Brief:** *Quelle der Wahrheit* für den Preis ist die gebuchte Zeile `DailyTaskPenalty.Points` (geladen in `DutyCalendar`, der
einen Senke aller Pflicht-Leser); für den Termin-Druck die Fortschrittszeilen aller Positionen des Kindes auf der gespielten Übung.
*Guards* `DailyPlanRules` bleibt eine reine Funktion (neues Feld mit `null` = wie bisher). *Migration* keine. *Testweg*
`TagespflichtScharfTests`, `MeldungBuchtNachTests`, `TagesplanerTests`, Mutanten, Trockenlauf an der Kopie.

## Iteration Q1 — umgesetzt

Siehe `## Verlauf` in [B-1041](backlog/B-1041-restpunkte-review-b-1037.md) und [B-1040](backlog/B-1040-termin-druck-zaehlt-woerter-doppelt.md):
gebuchter Preis je Aufgabe aus `DutyCalendar`, Erstattungstext aus dem Schnappschuss, Reconcile im Zeitgeber; Termin-Druck je Übung einmal
(`DailyPlanner.CountExamWordsOncePerExerciseAsync`). Suite Release **2771/2771**, Mutanten Q1–Q4 und P1–P7 rot, P8 erwartet grün. Commit
`94ba6d09`.

## Runde 2 — Re-Review / Abnahme (Sprint Q1)

Kopie der echten DB (`kopie-server.sh`, :5221; Lernzeit-Zone Asia/Bangkok und Sonntag als Lerntag, damit um Mitternacht ein Plan entsteht),
nach der letzten Code-Änderung neu gestartet, Vater-Sitz:

- **Vater — abgenommen.** „Schatten für Friedrich eingeschaltet: der Plan nennt 133, 134 und 202 und meldet für die Arbeit am 04.12. 54 neue
  Wörter pro Lerntag – das sind die Karten der Tagespositionen und der Unité 5; die Wochenpositionen 218/219 zählen nicht mehr mit (vorher kämen
  60 dazu). Von Hand scharf gestellt, Samstag als scharfer Plan nachgelegt: zwei Logins meines Sohns, genau zwei Malus-Zeilen zu 3 für die
  zwei offenen Aufgaben, die bestandene Aufgabe kostet nichts. Ich ändere den Betrag auf 5: die offene Aufgabe von heute zeigt 5.“
  **Benannt offen:** die 54 sind Karten, nicht Wörter → [B-1100](backlog/B-1100-planer-zaehlt-karten-nicht-woerter.md) (Frage); den Preis
  eines vergangenen Tages zeigt keine Oberfläche (Beleg dafür nur der Integrationstest) → [B-1101](backlog/B-1101-positions-malus-preis-gebuchter-tag.md).
- **Sohn — Regressionszeuge.** Kein Kind ist in der echten DB scharf; die Sohn-Sicht liest `penaltyCoins` unverändert aus einer Quelle. Suite
  grün; keine E2E gefahren (kein Frontend-Pfad im Diff).
- **Creator — Regressionszeuge.** Kein Creator-Pfad im Diff; Suite grün.

Abgenommen: B-1037, B-1040, B-1041.

## Retrospektive (Sprint Q1)

**Nachschau:** Vorsprint (Sprint 199, Nachtlauf P) hat nichts abgenommen; B-1036 (Sprint 198) ist seit 2026-11-27 nachgeschaut. Index:
596 von 645 nachgeschaut. B-1037 wird in der Nachschau von Sprint Q2 gelesen.

**Was die eigenen Tore durchließen und wer es fand (Zähler 3 von 5):**

- **Mutantenprobe:** die Bedingung „nur eine Position mit Neuem trägt“ hatte keinen Fall (P6/P7 grün) → Lückentext-Fall; der Träger-Fall
  unterschied „meiste Einführungen“ nicht von der Planreihenfolge (P2 grün) → Fall gedreht.
- **Review:** verschieden große Pools derselben Übung drückten den Bedarf auf 0 – meine Fälle setzten nur gleiche Pools.

**Vorschlag (Freigabe 3: nur vorgeschlagen):** Die Schatten-Trockenläufe an der Kopie brauchen derzeit zwei Kunstgriffe (Zeitzone und
Sonntag), weil der Planer erst ab 6 Uhr plant. Ein Schalter im Kopie-Skript (`--plan-jetzt`), der beides setzt, machte den Trockenlauf aus
pm-loop Step 4 zu einem Befehl – derselbe Vorschlag wie in Nachtlauf P (`planer-trockenlauf`), jetzt mit dem gemessenen Hindernis. Kein Tor.

**Bewusst ungedeckt:** `IsTaskMetAsync` in der Erstattung ohne eigenen Fall (B-1041, Entscheidung 4); Reconcile-Aufruf im Zeitgeber ohne Fall.

**Neues Tor:** keines. **Defekt im Increment:** der 🟡 wurde im Sprint behoben (Zähler 3) – kein Halt.

## Sprint Q2 — Ziel & Umfang

**Sprint-Ziel (Vatersicht):** Steht im scharfen Tagesplan „0 neue Wörter“, bekommt mein Kind an dieser Position keine neuen Wörter – in
Runde, Antwort und Test –, steht dort 3, genau 3; und meine Positionsansicht sagt dasselbe. Widerlegt, wenn eine Aufgabe mit 0 Wörter
einführt, eine mit 3 eine andere Zahl bringt, ein Schattenplan die Dosis ändert oder die Ansicht eine andere Zahl zeigt als das Spiel.
**Umfang:** B-1038.
**Entwickler-Brief:** *Quelle der Wahrheit* eine Regel `PositionPlayService.DoseInForce` (Aufgabe des scharfen Plans, sonst gespeicherte
Dosis, `null` = keine) – jeder Leser fragt sie, auch die Vater-Maske. *Leserliste vor dem Bau* (Vorschlag aus Retro 199): Runde, Antwortprüfung,
Testanteil samt Kalteinführung, Vater-Maske; die alte Abrechnung (Einführungstag) bleibt bei der gespeicherten Dosis, weil sie scharfe Tage
nicht rechnet. *Guards* „0“ ist eine Dosis, kein „alles“. *Migration* keine; Vertrag additiv (`TaskNewWordsToday`). *Testweg*
`TagesdosisScharfTests`, `TagesportionTests`, `PlanPositions.test.ts`, Mutanten.

## Iteration Q2 — umgesetzt

Siehe `## Verlauf` in [B-1038](backlog/B-1038-dosis-aus-der-tagesaufgabe.md): eine Dosisregel (`PositionPlayService.DoseInForce`) mit der
Aufgabe des scharfen Plans als Quelle, vier Leser darauf, Vertragsfeld `TaskNewWordsToday`, Zeile im Vater-Web. Suite Release **2780/2780**,
Vitest `src/vater` 636/636, `tsc -b` grün, Mutanten D1–D8 und F1–F3 rot. Commit `f897af50`.

## Runde 3 — Re-Review / Abnahme (Sprint Q2)

Frische Kopie (:5221, nach der letzten Änderung gestartet), Friedrich, Position 134 (gespeicherte Dosis 4):

- **Vater — abgenommen.** „Im Schattenmodus steht an 134 weiter ‚4 neue je Tag‘, und mein Sohn bekommt 4 neue Wörter. Scharf gestellt sagt der
  Tagesplan für 134 ‚0 neue‘ – meine Ansicht sagt dasselbe (‚heute keine neuen laut Tagesplan‘), und die Runde hat nur seine 17 fälligen Karten.
  133 zeigt die 8 aus dem Plan.“ Die Vater-Zeile ist über Vitest belegt, nicht im Browser geklickt.
- **Sohn — abgenommen (Maschinengang).** „Meine Runde an 134 hat 17 Karten, alle bekannt – heute kommt nichts Neues dazu, so wie der Plan es
  sagt.“ Über die echte Sohn-API gefahren (Session-Start, Karten), nicht in der Arcade. **Benannt offen:** an einer Position ohne bekanntes
  Wort wäre die Runde leer und der Test nie bestehbar → [B-1102](backlog/B-1102-aufgabe-ohne-neue-woerter-an-leerer-position.md) (Frage, vor B-737).
- **Creator — Regressionszeuge.** Kein Creator-Pfad im Diff; Suite grün.

Abgenommen: B-1038.

## Retrospektive (Sprint Q2)

**Nachschau:** Sprint Q1 (B-1037, B-1040, B-1041, `94ba6d09`) nachgesehen – je Story mit benanntem Prüfpunkt im `## Verlauf`; kein Defekt.
Der Fund B-1102 berührt die Abrechnung von B-1037, entsteht aber erst mit der Dosisregel von B-1038 – kein Durchrutscher. `nachgeschaut:
2026-11-28` an allen drei.

**Was die eigenen Tore durchließen und wer es fand (Zähler 2 von 5):**

- **Review (Frontend):** eine Zusicherung mit gleichen Zahlen für zwei Felder; der Parametertyp als Handkopie des Vertrags.
- **Review (Backend):** der Zielkonflikt „0 neue Wörter“ gegen „Pflicht erfüllbar“ an einer leeren Position – meine Schätz-Annahme 2 deckte
  nur Positionen mit bekannten Wörtern. Als Frage abgelegt, nicht gezählt.

**Vorschlag (Freigabe 3: nur vorgeschlagen):** Eine Schätz-Annahme, die eine Rückfallregel für „0“ einführt, prüft im Brief beide Ränder: mit
und ohne bekannten Inhalt. Das ist die Fehlerklasse „Regel getestet, Grenzfall offen“ aus dem Testplan; Prosa in pm-loop Step 4, kein Tor.

**Neues Tor:** keines. **Defekt im Increment:** keiner offen (B-1102 ist eine Frage).

## Halt des Laufs

Das Revier ist leer: [B-737](backlog/B-737-reset-zum-stichtag.md) (scharfer Modus über die API) wartet auf die Vater-Fragen
[B-1039](backlog/B-1039-umschalten-scharf-umschalttag-und-wochenziel.md) und [B-1102](backlog/B-1102-aufgabe-ohne-neue-woerter-an-leerer-position.md),
[B-738](backlog/B-738-eingriffe-bonus-und-sohn-begruendung.md) auf B-737. Offen als Frage außerdem
[B-1100](backlog/B-1100-planer-zaehlt-karten-nicht-woerter.md); [B-1101](backlog/B-1101-positions-malus-preis-gebuchter-tag.md) ist ein
unverifizierter P3-Defekt ohne sichtbaren Leser.

## Offene Roadmap

Siehe `docs/backlog/`. Reihenfolge: B-1039 und B-1102 beantworten → B-737 → B-738. B-1100 klärt die Beschriftung des Planers.
