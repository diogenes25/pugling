---
tags: [typ/story, status/gegrillt, bereich/training, rolle/student]
aliases: []
status: gegrillt
prio: P2
art: Frage
groesse: ""
wo: frontend
migration: ""
vertragsbruch: ""
quelle: docs/pm-sitzung-2026-12-10.md
grund: ""
ersetzt_durch: []
wartet_auf: ""
---

# B-1637 · „Überfällig“ klappt mit freiwilligen Karten auf und schiebt die Pflicht unter den Rand

**Beobachtet** am 2026-12-10 an der DB-Kopie, Friedrich, 375 × 812: Unter „Was steht an?“ ist „Überfällig“ aufgeklappt
und zeigt drei Einträge, alle mit **FREIWILLIG** markiert (Unité 5 Arcachon, 20 Karten; Unité 5 Atelier A, 20 Karten;
Unité 4 Atelier B, 8 Karten). Die erste Pflicht des Tages (Mathe, „noch 10 Std. · sonst −2 Münzen“) beginnt bei
y = 1255 px, also anderthalb Bildschirme tiefer. Die Mathe-Klassenarbeit (in 6 Tagen) steht bei y = 821, knapp unter dem
ersten Bildschirm.

Das ist das Verhalten, das entschieden wurde: Karten gelten als überfällig, sobald eine Karte der Position vor heute fällig
war, auch bei Kür-Positionen (B-220, Entscheidung 3), und „Überfällig“ ist aufgeklappt, sobald es dort etwas gibt
(B-1418, Entscheidung 1). Zusammen ergibt das an echten Daten: Das Wort „überfällig“ steht auf etwas, das nichts kostet,
und schiebt das, was kostet, nach unten. Mit echten Zeilen gemessen (die Regel aus B-220) wurde das nicht.

Fragen an den Vater:

1. Gehören Karten einer freiwilligen Position unter „Überfällig“, oder unter eine eigene Gruppe („Wenn du Lust hast“)?
2. Klappt „Überfällig“ auch dann auf, wenn dort nur Freiwilliges steht?

## Entscheidungen

1. **Freiwillige Karten stehen nicht unter „Überfällig“, sondern in einer eigenen Gruppe „Wenn du Lust hast“.** Begründung: das Wort
   „überfällig“ steht sonst auf etwas, das nichts kostet, und schiebt die Pflicht nach unten (gemessen: erste Pflicht bei y = 1255 px
   auf 375 × 812). Die Regel B-220 Entscheidung 3 (Karten zählen als überfällig, auch bei Kür) bleibt für die Zählung, nicht für die Gruppe.
2. **„Überfällig“ klappt nur auf, wenn dort Pflichtkarten stehen.** Begründung: B-1418 Entscheidung 1 will „aufgeklappt, sobald es
   dort etwas gibt“ – gemeint war etwas, das kostet. Kosten: ein Gruppenschnitt mehr im Sohn-Frontend; Frontend-Revier, nicht diese Spur.

## Akzeptanzkriterien

1. Eine freiwillige Position mit überfälligen Karten steht in „Wenn du Lust hast“, nicht in „Überfällig“.
2. „Überfällig“ ist zugeklappt, wenn es nur freiwillige Karten gäbe (dann gibt es die Gruppe nicht).
3. Die erste Pflicht des Tages steht bei Friedrichs Kopie-Stand oberhalb von 1 Bildschirm (375 × 812).

## Verlauf

- **2026-12-10** — angelegt (PM-Sitzung 2026-12-10, Rollengang Sohn an der DB-Kopie). Verhalten bewusst nicht geändert:
  sichtbar für den Sohn und durch zwei Entscheidungen gedeckt, darum `art: Frage`.
- **2026-12-14** — Fragen 1–2 entschieden und gegrillt; Bau im Sohn-Frontend (andere Spur). Freigabe des Nutzers (Autonomer Modus) 2026-12-14, Entscheidung nach Empfehlung des Agenten (Nachtlauf b, [Protokoll](../pm-sitzung-2026-12-14-b.md)).
