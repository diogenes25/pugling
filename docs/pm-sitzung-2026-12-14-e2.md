---
tags: [typ/protokoll, bereich/pm]
---

# Nachtlauf 2/E 2026-12-14 – Spur Sohn-Üben (Runde 2)

Branch `claude/nl-1214b-e-ueben-b7566a`. Freigabe: Autonomer Modus, Entscheidungen nach Empfehlung des Agenten (Auftrag des Nutzers vom 2026-12-14).

## Sprint 1

| Story | Ergebnis |
|---|---|
| B-1493 | abgenommen: `PartlyRight`, Migration `PartlyRight`, Wissensgrad ×¾ |
| B-980 | abgenommen: „kommt am Klausurtag“ |
| B-992 | abgenommen: Eintrag mit Platzhalter fällt vom Salat auf die Kästchen |

Rote Proben: B-1493 3 von 3; B-980 2 von 2 Mutanten. B-992: Probe steht aus.

Migration: `PartlyRight` (an `ItemReviewEvent`, additiv, nicht an einer DB-Kopie geprobt).

Fünfer-Zähler Sprint 1: 1 (Reviewer 🟡: fehlender Test, Code/Tests geändert); Test-Fehlannahme `status` im B-980-Test: 2.

## Retro (nur Vorschlag)

Nachschau: Reviewer-Behauptung „kein Test pinnt `AnswerOf`“ gegen `KnowledgeCalculator.cs:136` nachgerechnet – stimmte.
