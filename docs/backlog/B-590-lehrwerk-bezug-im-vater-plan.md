---
tags: [typ/story, status/abgenommen, bereich/training, rolle/supervisor]
aliases: [schon durchgenommen, Lehrwerk-Bezug im Lernstand]
status: abgenommen
prio: P3
art: Wunsch
groesse: ""
wo: ""
migration: ""
vertragsbruch: ""
quelle: B-588 (Verfeinerung im Backlog-Lauf 2026-11-16)
unverifiziert: true
grund: ""
ersetzt_durch: []
---

# B-590 · Lehrwerk-Bezug und „schon durchgenommen" in Vater-Plan und Lernstand

[B-588](B-588-uebung-zeigt-ihren-lehrwerk-bezug.md) zeigt dem Sohn „Reihe · Unit · S. x" am Positions-Blatt.
Bewusst zurückgestellt wurden dort: das Merkmal „schon durchgenommen" (abgeleitet aus `CurrentUnitId` des
Kindes) und dieselbe Angabe im Vater-Plan und im Lernstand, damit der Vater sieht, welche Positionen zum
aktuellen Stoff der Schule gehören.

## Verlauf

- **2026-11-16** — angelegt als Folge aus der Verfeinerung von B-588 (dort Stakeholder-Entscheidungen 7–8).
- **2026-12-14** — Nachtlauf 2/D (Sonnet): nachgeprüft, nicht gebaut. Der Lehrwerk-Bezug im Vater-Plan ist Frontend der Vater-Ebene (nicht Creator); „schon durchgenommen“ braucht eine Produktentscheidung zum Stand des Kindes (`CurrentUnitId`).
- **2026-12-14** — Nachtlauf 3/B: nachgeprüft, bleibt `idee`: „schon durchgenommen“ meint `Textbook.CurrentUnitId` – das sagt, wo das Kind **steht**, nicht, was die Schule **schon behandelt hat** (die Reihenfolge der Einheiten ist je Buch eine Annahme). Erst wenn die bestätigten Hausaufgaben-Stoffe (B-3100) vorliegen, gibt es eine belegte Grundlage dafür.

## Entscheidungen (Spur g, 2026-12-15)

1. **Teilen.** Der Lehrwerk-Bezug im Vater-Plan ist klar und billig, „schon durchgenommen“ hängt an einer anderen Quelle als `CurrentUnitId` → [B-5207](B-5207-schon-durchgenommen-aus-hausaufgaben-stoff.md). Diese Story ist damit mit dem Bezug erfüllt.
2. **`PositionResponse` um `SeriesName`, `SeriesUnitLabel`, `BookPages`** (additiv, Default null), aus der Zielübung der Position (nicht der gestuften Vorstufe). Die Zeile zeigt auch „Reihe · Unit“ ohne Seite. Der Lernstand zeigt die Angabe nicht (Kosten: dort weiter ohne Bezug).

## Verlauf (Spur g, 2026-12-15)

- Freigabe des Nutzers (Autonomer Modus) 2026-12-15, Entscheidung nach Empfehlung des Agenten. Am Code geprüft: `PositionResponse` kannte die Felder nicht, das Kind-DTO schon (B-588). Gebaut 3ec27508/566dff18. Tests: `PositionLehrwerkBezugTests` 1/1, Vitest `lehrwerkBezug` 4/4, `PlanPositionsLehrwerk` 2/2; Positions-/Vertragsläufe 254/254. Rote Proben: Include entfernt → Erwartet „Reihe 2“, gemessen null (1 von 1); Anzeigezeile entfernt → 1 von 2 fällt. Reviewer: Frontend 🟡 (Doppelung zur Kindseite, als Kommentar begründet) + 🟢 Trim-Fall nachgezogen; Backend ohne Fund. Rollengang-Ersatz: Integrationstest (Server) + Render-Test (Zeile); kein Browser-Gang. **Abgenommen** für den Bezug.
