---
tags: [typ/story, status/abgenommen, bereich/lehrplan, bereich/training, rolle/student, rolle/supervisor]
aliases: [Aufgabe mit 0 neuen Wörtern an leerer Position, leerer Test unter scharfer Aufgabe]
status: abgenommen
prio: P1
art: Frage
wo: backend
quelle: B-1038
unverifiziert: false
grund: ""
ersetzt_durch: []
nachgeschaut: 2026-11-29
---

# B-1102 · Was gilt, wenn der Tagesplan einer Position ohne bekannte Wörter „0 neue Wörter“ gibt?

Gefunden vom `pugling-reviewer` im Review von [B-1038](B-1038-dosis-aus-der-tagesaufgabe.md) (Lauf Q, 2026-11-28). Das Verhalten ist für Sohn
und Vater sichtbar und widerspricht einem Akzeptanzkriterium, darum eine Frage und keine Reparatur. Heute nicht erreichbar: den scharfen Modus
setzt die API erst mit [B-737](B-737-reset-zum-stichtag.md). Gehört **vor** B-737.

## Ist-Stand (gebaut mit B-1038, Lauf Q)

- B-1038 AK 1: eine scharfe Aufgabe mit `NewWords = 0` bringt keine neuen Wörter – Runde, Antwortprüfung und Test.
- Der Planer vergibt 0, wenn das Budget verbraucht ist und eine Position trotzdem in den Plan kommt: als Gescheitertes oder Verpasstes vom
  letzten Lerntag (`MissedYesterday`, `Failed`) oder als Füllung bis zum Boden (`DailyPlanRules.Compose`, `filled`).
- Hat das Kind an dieser Position **noch kein Wort** eingeführt, ist die Runde leer, und der Test startet mit 0 Fragen
  (`PositionTestsController`, `DailyTestPortion` hat nichts Bekanntes für die Rückfallregel): der Versuch zählt, scheitert, die Aufgabe ist
  nie erfüllbar – und kostet am nächsten Morgen den Aufgaben-Malus aus [B-1037](B-1037-malus-je-tagesaufgabe-und-rueckstand.md).

## Die Frage an den Vater

Soll

1. der Planer einer Position ohne eingeführte Wörter nie 0 neue Wörter geben (mindestens eins, oder er wählt sie dann gar nicht),
2. der Test ohne prüfbaren Inhalt abgewiesen werden, ohne einen Versuch zu verbrauchen, und die Aufgabe dann als erfüllt gelten, oder
3. die Aufgabe ohne prüfbaren Inhalt einfach keine Pflicht sein (kein Malus, keine Serie)?

## Entscheidung (Vater, 2026-11-29)

Option 1, zweite Hälfte: **der Planer wählt eine solche Position dann gar nicht.** Eine Vokabel-Position ohne eingeführtes Wort, die
0 neue Wörter bekäme, wird keine Aufgabe; der Plan nennt sie in einer Warnung. Gebaut im Merge-Review von Lauf Q+R
(`58d70753`, `DailyPlanRules.Compose`, `PlannerCandidate.Cold`; Test `Kalte_Position_ohne_neue_Woerter_bekommt_keine_Aufgabe`).

## Verlauf

- **2026-11-28** — angelegt aus dem Review von B-1038 (Lauf Q, Sprint Q2); Frage an den Vater, nicht entschieden. Der Lauf hat das Verhalten
  so gelassen, wie B-1038 AK 1 es verlangt.
- **2026-11-29** — Vater bestätigt die im Merge-Review gebaute Lösung (keine Aufgabe, Warnung); abgenommen mit `58d70753`.
- **2026-11-29** — **Nachschau** (Nachtlauf A, Sprint A1): `58d70753` (`DailyPlanRules.Compose`, `Cold`) gegen den Stand nach dem Stichtag gelesen. Nach dem Reset ist jede Position kalt. Sie wird nur dann keine Aufgabe, wenn sie 0 neue Wörter bekäme. `StichtagTests.Nach_dem_Stichtag_plant_der_Planer_scharf_am_Boden` zeigt eine kalte Position mit dem Boden von 2 neuen Wörtern als Aufgabe. Kein Befund.
