---
tags: [typ/story, status/abgenommen, bereich/hausaufgaben, rolle/student]
aliases: [Vorab-Übung in der Tagesvorschau]
status: abgenommen
prio: P1
art: Wunsch
groesse: S
wo: backend
migration: nein
vertragsbruch: nein
quelle: docs/backlog/B-1448-hausaufgaben-check-vor-schulbeginn.md (Teilung Nachtlauf C 2026-12-14)
grund: ""
ersetzt_durch: []
wartet_auf: ""
---

# B-2300 · Vorab-Übung zur offenen Hausaufgabe in der Tagesvorschau

Teil 1 von [B-1448](B-1448-hausaufgaben-check-vor-schulbeginn.md): `student/children/{childId}/day-preview` nennt je Stunde von morgen
eine Vorab-Übung (`prep`), solange das Fach eine offene Hausaufgabe hat.

## Ist-Stand am Code

Geprüft am 2026-12-14 auf `claude/nl-1214-c-schule-2a93a3`: `DayPreviewService.TomorrowAsync` kennt Fach, Thema und aktuelle Unit
(B-1447), aber keine Hausaufgabe und keine Übung der Unit.

## Akzeptanzkriterien

1. Hat das Fach eine Hausaufgabe, die offen (Open/Rework) und nicht überfällig ist, trägt die Stunde `prep` = erste Übung (nach
   `OrderIndex`) der aktuellen Unit des Buchs.
2. Abgegeben, angenommen, erledigt, überfällig, ohne Unit oder ohne Übung → kein `prep`.
3. Es wird nichts gebucht (B-1448 Entscheidung 1).

## Entscheidungen

1. **Geteilt aus B-1448:** das Ermitteln der Vorab-Übung ist eine Lesesicht in Spur Schule; der Einbau als Tagesplaner-Aufgabe
   (Entscheidung 4 von B-1448) berührt den Planer-Kern und steht in [B-2301](B-2301-vorab-uebung-als-planer-aufgabe.md).
   Kosten: AK 1 von B-1448 ist erst mit B-2301 voll erfüllt.

## Verlauf

- **2026-12-14** — Nachtlauf C: Freigabe des Nutzers (Autonomer Modus) 2026-12-14, Entscheidung nach Empfehlung des Agenten. Gebaut (`DayPreviewPrepResponse`, `DayPreviewService`), Test
  `Offene_Hausaufgabe_Bringt_Eine_Vorab_Uebung_Aus_Der_Aktuellen_Unit` (vier Fächer: offen / abgegeben / überfällig / Mathe ohne
  Hausaufgabe). Rote Probe: Fristbedingung entfernt → 1 von 6 Tests fällt (erwartet ≥1, gemessen 1). **abgenommen**.
