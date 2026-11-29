---
tags: [typ/story, status/idee, bereich/lehrplan, rolle/supervisor]
aliases: [Positions-Malus Preis vergangener Tag]
status: idee
prio: P3
art: Defekt
wo: backend
quelle: B-1041
unverifiziert: true
grund: ""
ersetzt_durch: []
entgangen_bei: []
---

# B-1101 · Ein abgerechneter Positions-Tag zeigt den heutigen Malus der Position, nicht den gebuchten

Gefunden vom `pugling-reviewer` im Review von [B-1041](B-1041-restpunkte-review-b-1037.md) (Lauf Q, 2026-11-28), außerhalb ihres Umfangs:
B-1041 zeigt an einer **Tagesaufgabe** den gebuchten Betrag (`DailyTaskPenalty.Points`). Für die alte Abrechnung **je Position** gilt das
nicht: `PositionProgressService.ComputeDayAsync` zeigt an einem Tag ohne Aufgabe `pos.PenaltyCoins` von jetzt, auch wenn für die Periode schon
`PositionGoalPenalty.Points` mit einem anderen Betrag gebucht ist.

Unverifiziert: ob eine Oberfläche den Preis eines **vergangenen** Tages überhaupt zeigt. Am 2026-11-28 fand Lauf Q keine – die Kind-Sicht
liest nur heute, Verlauf und Zeitachse tragen keinen Preis. Ohne Leser ist das kein sichtbarer Fehler; dann `verworfen` mit diesem Grund.

## Verlauf

- **2026-11-28** — angelegt aus dem Review von B-1041 (Lauf Q).
