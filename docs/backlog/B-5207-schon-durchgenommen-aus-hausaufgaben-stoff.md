---
tags: [typ/story, status/idee, bereich/training, rolle/supervisor]
aliases: []
status: idee
prio: P3
art: Wunsch
groesse: S
wo: beides
migration: nein
vertragsbruch: nein
quelle: "B-590 Teil 2 (Spur g, Nachtlauf 2026-12-15)"
unverifiziert: false
grund: ""
ersetzt_durch: []
wartet_auf: ""
---

# B-5207 · Vater-Plan: Positionen im aktuellen Schulstoff markieren (aus bestätigten Hausaufgaben-Stoffen)

Zweite Hälfte von [B-590](B-590-lehrwerk-bezug-im-vater-plan.md): „schon durchgenommen“. Die Vorläuferin scheiterte an der falschen Quelle (`CurrentUnitId` sagt, wo das Kind **steht**). Seit [B-3100](B-3100-hausaufgabe-zeigt-auf-stoffbereich.md) gibt es die belegte Quelle: eine bestätigte Hausaufgabe trägt ihre Unit (`StoffSeriesUnitId`). Entscheidungen (nach Empfehlung, nicht gebaut):

1. **Eine Position gilt als „im Schulstoff“, wenn die Unit ihrer Übung die Unit einer bestätigten Hausaufgabe des Kindes der letzten 28 Tage ist.** Reihenfolgen-Annahmen über Units gibt es nicht. Kosten: ohne Hausaufgaben-Import bleibt die Marke leer.
2. **Nur Anzeige** im Vater-Plan (Marke neben dem Lehrwerk-Bezug), keine Wirkung auf Pflicht oder Münzen.
3. Berechnet beim Lesen der Positionsliste (eine Abfrage je Plan), nicht gespeichert.

## Verlauf

- **2026-12-15** — angelegt in Spur g aus B-590; Freigabe des Nutzers (Autonomer Modus) 2026-12-15, Entscheidung nach Empfehlung des Agenten.
