---
tags: [typ/protokoll, bereich/pm]
---

# Nachtlauf 2/E 2026-12-14 – Spur Sohn-Üben (Runde 2)

Branch `claude/nl-1214b-e-ueben-b7566a`. Freigabe: Autonomer Modus, Entscheidungen nach Empfehlung des Agenten (Auftrag des Nutzers vom 2026-12-14).

## Sprint 1

| Story | Ergebnis |
|---|---|
| B-1493 | abgenommen: `PartlyRight`, Migration `PartlyRight`, Wissensgrad ×¾ |
| B-980 | abgenommen: „kommt am Klausurtag“ (nur Frontend) |
| B-992 | abgenommen: Eintrag mit Platzhalter fällt vom Salat auf die Kästchen (auch Turmspiel) |
| B-1152 | abgenommen: Platzhalter-Art `qc`/`qn`/`jd*`/`etw` ist kein Schreibfehler |
| B-664 | abgenommen als erledigt: Testfall `insertFromDictation`, Rest bewusst nicht gebaut |
| B-784 | verworfen mit Entscheidung: B-422 gilt für Theodor, Karte zeigt „Falsch geschrieben“ schon |
| B-970 | abgenommen: Server lehnt „berechtigt“ an richtig gewerteter Testantwort ab (409), Vater-Web bot es schon nicht an |
| B-1560 | abgenommen: Abtippen eines Rechenwegs am Einführungstag zahlt nichts |

Nicht angefasst (Zeitbudget): B-821, B-1151, B-1155, B-1300, B-1740, B-1565/B-1566 (warten auf B-1561). B-1561: alle Restpunkte brauchen
Handy oder Datenläufe – unverändert `in-arbeit`.

Rote Proben: B-1493 3 von 3; B-980 2 von 2 Mutanten; B-1152 2 von 3 neuen Zeilen (die Zeile `jdm`→`etw` ist vakuös, als Absichtserklärung
beschriftet); B-970 1 von 1; B-1560 1 von 1. B-992: Test grün, Mutante nicht gemessen.

Bestandstests mit der geänderten Hülle: keiner kippte (Feedback/Urteil/Meldung 45, Rechenweg/Aufgeben/Hilfe 98, Wissensgrad/Eingabefeld/Mischrunde 283,
AnswerGrader/Kürzel 146, LetterScramble/Tower 152; Debug). Frontend: `tsc -b` sauber, vitest 2190/2190. Die volle Backend-Suite lief nicht (Auftrag).

Migration: `PartlyRight` (`ItemReviewEvent.PartlyRight`, additiv, an keiner DB-Kopie geprobt). Keine Vertragsänderung.

Fünfer-Zähler Sprint 1: 3 (Reviewer 🟡 fehlender `AnswerOf`-Test; Test-Fehlannahme `status` im B-980-Test; Test-Fehlannahme Testdaten „hello/goodbye“ in B-970).

## Retro (nur Vorschlag)

Nachschau: Reviewer-Behauptung „kein Test pinnt `AnswerOf`“ gegen `KnowledgeCalculator.cs:136` nachgerechnet – stimmte. Vorschlag: ein Test, der
die Antwort-Eingabedaten eines Fixtures (hier „hello“/„goodbye“, nicht die deutsche Seite) erst liest, bevor er „richtig gewertet“ behauptet.
