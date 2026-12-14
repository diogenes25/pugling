---
tags: [typ/protokoll, bereich/pm]
---

# Nachtlauf E 2026-12-14 – Spur Sohn-Üben

Branch `claude/nl-1214-e-ueben-91b23f`. Freigabe: Autonomer Modus, Entscheidungen nach Empfehlung des Agenten (Auftrag des Nutzers vom 2026-12-14).

## Sprint 1 – Tipp und Platzhalter

Sprint-Ziel (Sohn): Eine Aufgabe, deren Sinn in der Bedeutung steckt, zeigt sie offen; was als bezahlter Tipp gilt, kommt nur über den Server mit Stempel.

| Story | Ergebnis |
|---|---|
| B-1540 | abgenommen: Bedeutung auf „Übersetzung + …“-Stufen als Material (`HintIsMaterial`) |
| B-1520 | abgenommen: Mischrunde und Bonus tragen keinen Tipp |
| B-991 | abgenommen: „sb.'s“, „sth.'s“, „jds.“ sind Platzhalter |
| B-1490, B-1491, B-1492 | verworfen mit Entscheidung (so lassen / B-596) |
| B-1493 | geschätzt (M, Migration), nicht gebaut |
| B-1561 | unverändert in-arbeit; wartet auf Handy-Probe und Datenläufe |

Nicht gefunden: B-1565, B-1566, B-1740 (keine Datei in diesem Stand). Nicht angefasst, Zeitbudget: B-784, B-821, B-664, B-970, B-980, B-992, B-1151, B-1152, B-1155, B-1300, B-1560, B-600.

Rote Proben: B-1520 Mutant `f.Hint` zurück: 2 von 2 neuen Tests rot (erste Fassung beider Tests vakuös, 0 von 2, umgeschrieben). B-1540 Mutant `HintIsMaterial => false`: 1 von 6 rot. B-991 Mutant ohne Genitiv: 2 von 84 rot.

Fünfer-Zähler Sprint 1: 3 (Bestandstest TippKostet, zwei vakuöse Tests umgeschrieben; Test-Fehlannahme „grab“ in B-991 zählt als vierter, selbst gefunden: 4). Reviewer-Funde siehe unten.

Migrationen: keine.

## Retro (nur Vorschlag)

Nachschau: Behauptung „Hint auf der Schreibstufe nie im Mischrundenkind“ an `CardForStage` nachgerechnet – bestätigt, deshalb liefen die ersten Tests ins Leere. Vorschlag: bei Tests für einen Anti-Cheat-Schnitt zuerst die Mutante, dann den Test.
