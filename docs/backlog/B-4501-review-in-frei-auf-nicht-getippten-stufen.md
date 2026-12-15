---
tags: [typ/story, status/idee, bereich/backend, bereich/anti-cheat, rolle/student]
aliases: [Review in Frei ohne Lösung]
status: idee
prio: P3
art: Defekt
groesse: ""
wo: ""
migration: ""
vertragsbruch: ""
quelle: B-3601
unverifiziert: true
grund: ""
ersetzt_durch: []
---

# B-4501 · Im freien Üben liefert `Review` auf nicht getippten Stufen 204 ohne die versprochene Lösung

Offener Punkt aus dem Review zu B-821, übernommen aus [B-3601](B-3601-frei-modus-testluecken.md): auf einer nicht getippten Stufe
beantwortet `PositionPracticeController.Review` in `PlayMode.Frei` mit 204 und ohne Ergebnis, obwohl Frei die Lösung zeigen soll
(`FreelyShowable` prüfen). **Ungeprüft am laufenden Spiel**, nur aus dem Review-Text übernommen – vor dem Bauen am Code
reproduzieren.

## Verlauf

- **2026-12-15** — angelegt in Nachtlauf Runde 4, Spur C, beim Abnehmen von B-3601 (der Punkt gehört nicht zu den Testlücken).
