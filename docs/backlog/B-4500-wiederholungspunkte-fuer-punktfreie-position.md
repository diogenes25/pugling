---
tags: [typ/story, status/abgenommen, bereich/backend, bereich/belohnung]
aliases: [Punktfreie Position, Lehrer-Auftrag ohne Punkte]
status: abgenommen
prio: P3
art: Defekt
groesse: ""
wo: ""
migration: ""
vertragsbruch: ""
quelle: B-1761
unverifiziert: false
grund: ""
ersetzt_durch: []
---

# B-4500 · Eine Lehrer-Auftrags-Position bucht trotz Nullen noch Wiederholungspunkte

Fund aus dem Bau von [B-1761](B-1761-lehrer-auftrag-frist-erledigung.md) (AK 2: „buchen keine Punkte"). Die Position steht auf
`PointsGoalMet = 0`, `NewContentPoints = 0`, Combo/Speed 0, `PenaltyCoins = 0` – aber `ScoringService.BasePoints` bucht für eine
Wiederholung `max(2, 8 − Box)` unabhängig von der Position. **Ungeprüft am laufenden Spiel**, nur am Code gelesen. Lösung zu
entscheiden: ein Schalter an der Position (Spalte, Migration) oder die Prüfung über die Join-Tabelle `AssignmentPosition` im
`ScoringService`.

## Verlauf

- **2026-12-15** — angelegt in Nachtlauf Runde 4, Spur C.
- **2026-12-15** — behoben und abgenommen mit [B-1761](B-1761-lehrer-auftrag-frist-erledigung.md): Prüfung über die Join-Tabelle (zweite der beiden Lösungen), im Spiel statt nur am Code gemessen (gewöhnliche Position zahlt 7, Auftragsposition 0).
