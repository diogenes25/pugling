---
tags: [typ/protokoll, bereich/pm]
---

# PM-Sitzung 2026-12-14, Nachtlauf D (Creator-Ebene)

Branch `claude/nl-1214-d-creator-05bcef`, Modell Sonnet 5.5. Der Branch war am Start hinter `main` und wurde per Fast-Forward auf `b63b7a1d` gezogen.

## Sprint D1 – Ziel: Ein Creator kann Vorstufen und Lückentexte mit Ablenkern je Lücke vom KI-Creator bekommen, ohne dass etwas ungeprüft beim Kind landet

| Story | Ergebnis |
| --- | --- |
| B-703 | gebaut (`build`-Verb, `BuildPlanner`), `in-arbeit`: Review ohne Blocker, Rollengang ausstehend (kein Browser/keine Oberfläche, reine Konsole) |
| B-601 | ausformuliert, entschieden, gebaut, `in-arbeit` |
| B-1546 | nachgeprüft, nicht gebaut (`wo: beides`, Datenschutzregel B-623/7 betroffen) |

Alle übrigen Stories der Spur (B-1552, B-1433, B-1760–1762, B-641, B-642, B-587, B-590, B-617, B-600, B-1565, B-1566) blieben unberührt: Zeit- und Umfangsgrenze dieser Sitzung. B-1565/B-1566 warten laut Datei auf B-1561 (`in-arbeit`), B-1433 auf den Merge, B-1760–1762 sind Wünsche mit Migration und eigenem Frontend.

## Entscheidungen nach Empfehlung des Agenten (Freigabe des Nutzers, Autonomer Modus, 2026-12-14)

B-703 Entscheidungen 5–7 (Typ-Rangfolge, nur freie Stufen, Cloze im Modell-Modus), B-601 Entscheidungen 1–2 (freiwillig `gapDistractors`, C# bereinigt).

## Rote Proben

- B-703: Link im Payload entfernt → erwartet 1 rot, gemessen 1; freie Stufen aus allen statt aus unbelegten → erwartet 2, gemessen 2.
- B-601: Filter „Form der Lücke selbst“ entfernt → erwartet 1, gemessen 1.
- Ungemessen: Unit-Begrenzung des Pools, Round-Trip-Test von B-703, Grenze 4 je Lücke.

## Fünfer-Zähler Sprint D1

1 (Round-Trip-Test aus Review-🟡, ändert Tests). Die Lesefenster-Anhebung 200→500 war 🟢, ohne Zählung.

## Migrationen

Keine.

## Retro (nur Vorschlag)

- Ein Pool-Auswahlverfahren, das fremde Daten per PUT zurückschreibt (`LinkAsync`), braucht von Anfang an einen Round-Trip-Test über alle Metadatenfelder; ein positionaler Payload-Aufruf lässt ein neues Feld still auf `null` fallen. Vorschlag: `ExercisePayload` im Test reflexiv gegen `LinkAsync` abgleichen.
- Der Fast-Forward des Branches auf `main` zu Beginn gehört in den Lauf-Start (Stories B-1760 ff. fehlten am alten Stand).
